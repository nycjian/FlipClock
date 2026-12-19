#Requires -Version 5.1
<#
  翻翻时钟（FlipClock）一键发布到 GitHub 交互式脚本
  功能：
    1. 检查 git、仓库状态与 v1.1.0 发布压缩包
    2. 配置本地 Git 署名并确保存在初始提交与 v1.1.0 标签
    3. 以掩码方式读取 GitHub Token（仅在当次内存中使用，不落盘进仓库）
    4. 自动校验 Token、创建公开仓库 FlipClock（已存在则复用）并设置 Topics
    5. 安全推送 main 分支与 v1.1.0 标签（通过临时 GIT_ASKPASS，不写入 .git/config）
    6. 创建 v1.1.0 Release 并上传 翻翻时钟-v1.1.0.zip
#>

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$Root = Split-Path -Parent $PSScriptRoot
$RepoName = 'FlipClock'
$TagName = 'v1.1.0'
$ZipPath = Join-Path $Root "dist\翻翻时钟-$TagName.zip"
$RepoDesc = '仿 Fliqlo 的 Windows 11 原生翻页时钟屏保（.NET 8 + WPF），支持多屏高 DPI、自定义字体与纯白高对比显示。'
$Topics = @('windows', 'windows-11', 'screensaver', 'flip-clock', 'fliqlo', 'wpf', 'dotnet')

function Read-CleanPlainText([Security.SecureString]$sec) {
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    try {
        $raw = [Runtime.InteropServices.Marshal]::PtrToStringUni($bstr)
        if ($null -eq $raw) { return '' }
        return $raw.Trim().Trim('"').Trim("'")
    } finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
}

function Get-GitValue([string[]]$GitArgs) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = & git @GitArgs 2>$null
        if ($LASTEXITCODE -ne 0) { return $null }
        return ($out | Select-Object -First 1)
    } finally {
        $ErrorActionPreference = $prev
    }
}

function Test-GitRef([string]$Ref) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & git rev-parse --verify $Ref 2>$null | Out-Null
        return ($LASTEXITCODE -eq 0)
    } finally {
        $ErrorActionPreference = $prev
    }
}

function Invoke-GitHubApi {
    param(
        [Parameter(Mandatory)][string]$Method,
        [Parameter(Mandatory)][string]$Uri,
        [Parameter(Mandatory)][hashtable]$Headers,
        [object]$Body = $null
    )
    $params = @{
        Method      = $Method
        Uri         = $Uri
        Headers     = $Headers
        ErrorAction = 'Stop'
    }
    if ($null -ne $Body) {
        $json = $Body | ConvertTo-Json -Depth 6
        $params['Body'] = [Text.Encoding]::UTF8.GetBytes($json)
        $params['ContentType'] = 'application/json; charset=utf-8'
    }
    return Invoke-RestMethod @params
}

Push-Location $Root
$askPassFile = $null
try {
    Write-Host ''
    Write-Host '  =========================================' -ForegroundColor Cyan
    Write-Host "    翻翻时钟 ($RepoName) GitHub 一键发布" -ForegroundColor Cyan
    Write-Host '  =========================================' -ForegroundColor Cyan
    Write-Host ''

    # 1. 环境检查
    Write-Host '[1/6] 检查本地环境与发布包……' -ForegroundColor Cyan
    if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
        throw '未检测到 git，请先安装 Git for Windows：https://git-scm.com/download/win'
    }
    if (-not (Test-Path (Join-Path $Root '.git'))) {
        git init -b main | Out-Null
    }
    if (-not (Test-Path $ZipPath)) {
        Write-Host "  未找到 $ZipPath，正在调用 build.ps1 构建发布包……" -ForegroundColor Yellow
        & (Join-Path $Root 'build.ps1')
        if (-not (Test-Path $ZipPath)) { throw "构建后仍未找到 $ZipPath" }
    }
    Write-Host "  发布包已就绪：$ZipPath" -ForegroundColor Green

    # 2. 本地 Git 署名与提交检查
    Write-Host ''
    Write-Host '[2/6] 检查 Git 署名与本地提交……' -ForegroundColor Cyan
    $curName = Get-GitValue @('config', '--local', '--get', 'user.name')
    if (-not $curName) { $curName = Get-GitValue @('config', '--global', '--get', 'user.name') }
    $curEmail = Get-GitValue @('config', '--local', '--get', 'user.email')
    if (-not $curEmail) { $curEmail = Get-GitValue @('config', '--global', '--get', 'user.email') }

    $inputName = Read-Host "  Git 提交用户名（回车使用: $(if ($curName) { $curName } else { 'jian' })）"
    $gitName = if ([string]::IsNullOrWhiteSpace($inputName)) { if ($curName) { $curName } else { 'jian' } } else { $inputName.Trim().Trim('"').Trim("'") }

    if ($curEmail) {
        $inputEmail = Read-Host "  Git 提交邮箱（回车使用: $curEmail）"
        $gitEmail = if ([string]::IsNullOrWhiteSpace($inputEmail)) { $curEmail } else { $inputEmail.Trim().Trim('"').Trim("'") }
    } else {
        Write-Host '  提示：可填你的 GitHub 邮箱，或隐私邮箱（GitHub Settings -> Emails 中查看）。' -ForegroundColor DarkGray
        $gitEmail = (Read-Host '  请输入 Git 提交邮箱').Trim().Trim('"').Trim("'")
        if ([string]::IsNullOrWhiteSpace($gitEmail)) { throw 'Git 提交邮箱不能为空。' }
    }

    git config --local user.name $gitName
    git config --local user.email $gitEmail
    git branch -M main

    $hasCommit = Test-GitRef 'HEAD'

    $status = git status --porcelain
    if (-not $hasCommit -or -not [string]::IsNullOrWhiteSpace($status)) {
        git add -A
        $msg = if (-not $hasCommit) { "feat: 发布翻翻时钟 $TagName" } else { 'chore: 更新发布文件' }
        git commit -m $msg | Out-Null
        Write-Host "  已提交：$msg" -ForegroundColor Green
    } else {
        Write-Host '  工作区干净，沿用现有提交。' -ForegroundColor Green
    }

    if (-not (Test-GitRef "refs/tags/$TagName")) {
        git tag -a $TagName -m "翻翻时钟 $TagName"
        Write-Host "  已创建标签：$TagName" -ForegroundColor Green
    }

    # 3. 安全输入 GitHub Token 并校验
    Write-Host ''
    Write-Host '[3/6] 验证 GitHub 账号与 Token……' -ForegroundColor Cyan
    Write-Host '  提示：Token 创建地址 https://github.com/settings/tokens' -ForegroundColor DarkGray
    Write-Host '  （Classic Token 勾选 repo；Fine-grained Token 勾选 Administration + Contents 读写）' -ForegroundColor DarkGray
    $secToken = Read-Host '  请粘贴 GitHub Personal Access Token（输入时隐藏）' -AsSecureString
    $token = Read-CleanPlainText $secToken
    if ([string]::IsNullOrWhiteSpace($token)) { throw '未输入 Token，已取消。' }

    $headers = @{
        Authorization          = "Bearer $token"
        Accept                 = 'application/vnd.github+json'
        'X-GitHub-Api-Version' = '2022-11-28'
        'User-Agent'           = 'FlipClock-Publisher'
    }

    $me = Invoke-GitHubApi -Method GET -Uri 'https://api.github.com/user' -Headers $headers
    $owner = $me.login
    Write-Host "  登录校验成功：$owner" -ForegroundColor Green

    # 4. 创建或复用仓库
    Write-Host ''
    Write-Host "[4/6] 创建或检查 GitHub 公开仓库 $owner/$RepoName……" -ForegroundColor Cyan
    $repo = $null
    try {
        $repo = Invoke-GitHubApi -Method GET -Uri "https://api.github.com/repos/$owner/$RepoName" -Headers $headers
        Write-Host "  仓库已存在，直接复用：$($repo.html_url)" -ForegroundColor Yellow
    } catch {
        $code = $null
        if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        if ($code -ne 404) { throw "检查仓库失败：$($_.Exception.Message)" }
        $repo = Invoke-GitHubApi -Method POST -Uri 'https://api.github.com/user/repos' -Headers $headers -Body @{
            name        = $RepoName
            description = $RepoDesc
            private     = $false
            auto_init   = $false
        }
        Write-Host "  已创建公开仓库：$($repo.html_url)" -ForegroundColor Green
    }

    try {
        Invoke-GitHubApi -Method PUT -Uri "https://api.github.com/repos/$owner/$RepoName/topics" -Headers $headers -Body @{ names = $Topics } | Out-Null
    } catch {
        Write-Host '  （设置 Topics 失败，已跳过）' -ForegroundColor DarkGray
    }

    # 5. 安全推送代码与标签（使用临时 GIT_ASKPASS，避免 Token 写入 .git/config）
    Write-Host ''
    Write-Host "[5/6] 推送 main 分支与 $TagName 标签……" -ForegroundColor Cyan
    $cleanUrl = "https://github.com/$owner/$RepoName.git"
    $existingOrigin = Get-GitValue @('remote', 'get-url', 'origin')
    if ($existingOrigin) { git remote set-url origin $cleanUrl }
    else { git remote add origin $cleanUrl }

    $askPassFile = Join-Path ([IO.Path]::GetTempPath()) ("flipclock_askpass_" + [Guid]::NewGuid().ToString('N') + '.cmd')
    Set-Content -Path $askPassFile -Encoding ASCII -Value @"
@echo off
echo %1 | findstr /I "Username" >nul && (echo $owner & exit /b 0)
echo %FLIPCLOCK_GH_TOKEN%
"@
    $env:FLIPCLOCK_GH_TOKEN = $token
    $env:GIT_ASKPASS = $askPassFile
    $env:GIT_TERMINAL_PROMPT = '0'

    git push -u origin main
    if ($LASTEXITCODE -ne 0) { throw '推送 main 分支失败，请确认 Token 具备 repo / Contents 写权限。' }
    git push origin $TagName --force
    if ($LASTEXITCODE -ne 0) { throw "推送标签 $TagName 失败。" }
    Write-Host '  代码与标签推送完成。' -ForegroundColor Green

    # 6. 创建或更新 Release 并上传 zip
    Write-Host ''
    Write-Host "[6/6] 发布 Release $TagName 并上传安装包……" -ForegroundColor Cyan
    $releaseNotes = @"
## 翻翻时钟（FlipClock）$TagName

仿 Fliqlo 的 Windows 11 原生翻页时钟屏保，基于 .NET 8 + WPF 开发。

### 本版亮点
- **自定义时钟字体**：读取 Windows 已安装字体，支持关键词检索与下拉项 ``12:34`` 实时预览，统一粗体渲染并内置防裁切缩放
- **纯白高对比数字**：数字与 AM/PM 默认纯白 ``#FFFFFF``，夜间仍可通过亮度滑块调暗
- **多屏高 DPI 自适应**：Per-Monitor V2 感知，混合缩放不模糊、不拉伸
- **开发者署名**：设置窗口左下角与文件属性均已写入开发者 ``jian``

### 安装方法
1. 下载下方 ``翻翻时钟-$TagName.zip`` 并完整解压
2. 双击 ``安装.cmd``（需已安装 [.NET 8 桌面运行时 x64](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)）
"@

    $release = $null
    try {
        $release = Invoke-GitHubApi -Method GET -Uri "https://api.github.com/repos/$owner/$RepoName/releases/tags/$TagName" -Headers $headers
        $release = Invoke-GitHubApi -Method PATCH -Uri "https://api.github.com/repos/$owner/$RepoName/releases/$($release.id)" -Headers $headers -Body @{
            name = "翻翻时钟 $TagName"
            body = $releaseNotes
        }
    } catch {
        $code = $null
        if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        if ($code -ne 404) { throw "检查 Release 失败：$($_.Exception.Message)" }
        $release = Invoke-GitHubApi -Method POST -Uri "https://api.github.com/repos/$owner/$RepoName/releases" -Headers $headers -Body @{
            tag_name   = $TagName
            name       = "翻翻时钟 $TagName"
            body       = $releaseNotes
            draft      = $false
            prerelease = $false
        }
    }

    $assetName = [IO.Path]::GetFileName($ZipPath)
    if ($release.assets) {
        foreach ($a in $release.assets) {
            if ($a.name -eq $assetName) {
                Invoke-GitHubApi -Method DELETE -Uri "https://api.github.com/repos/$owner/$RepoName/releases/assets/$($a.id)" -Headers $headers | Out-Null
            }
        }
    }

    $uploadBase = ($release.upload_url -replace '\{\?name,label\}$', '')
    $encodedName = [Uri]::EscapeDataString($assetName)
    $uploadUri = "${uploadBase}?name=$encodedName"
    $zipBytes = [IO.File]::ReadAllBytes($ZipPath)
    $uploadHeaders = @{
        Authorization          = "Bearer $token"
        Accept                 = 'application/vnd.github+json'
        'X-GitHub-Api-Version' = '2022-11-28'
        'User-Agent'           = 'FlipClock-Publisher'
    }
    Invoke-RestMethod -Method POST -Uri $uploadUri -Headers $uploadHeaders -Body $zipBytes -ContentType 'application/zip' | Out-Null

    Write-Host ''
    Write-Host '  发布成功！' -ForegroundColor Green
    Write-Host "  仓库主页 ：$($repo.html_url)" -ForegroundColor Cyan
    Write-Host "  下载页面 ：$($release.html_url)" -ForegroundColor Cyan
    Write-Host ''
}
finally {
    Remove-Item Env:FLIPCLOCK_GH_TOKEN -ErrorAction SilentlyContinue
    Remove-Item Env:GIT_ASKPASS -ErrorAction SilentlyContinue
    Remove-Item Env:GIT_TERMINAL_PROMPT -ErrorAction SilentlyContinue
    if ($askPassFile -and (Test-Path $askPassFile)) {
        Remove-Item $askPassFile -Force -ErrorAction SilentlyContinue
    }
    $token = $null
    Pop-Location
}
