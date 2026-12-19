#Requires -Version 5.1
<#
  翻翻时钟 安装脚本
  1. 检查 .NET 8 桌面运行时
  2. 以管理员权限复制 FlipClock.scr 到 System32
  3. 设为当前屏保并打开「屏幕保护程序设置」
#>
param([switch]$CopyOnly)

$ErrorActionPreference = 'Stop'
$ScrName = 'FlipClock.scr'
$Src = Join-Path $PSScriptRoot $ScrName
$SysDir = if ([Environment]::Is64BitOperatingSystem -and -not [Environment]::Is64BitProcess) {
    Join-Path $env:SystemRoot 'Sysnative'
} else {
    Join-Path $env:SystemRoot 'System32'
}
$Dest = Join-Path $SysDir $ScrName
$FinalPath = Join-Path (Join-Path $env:SystemRoot 'System32') $ScrName

function Test-DesktopRuntime8 {
    $roots = @("$env:ProgramFiles\dotnet")
    if ($env:DOTNET_ROOT) { $roots += $env:DOTNET_ROOT }
    foreach ($r in $roots) {
        $dir = Join-Path $r 'shared\Microsoft.WindowsDesktop.App'
        if (Test-Path $dir) {
            if (Get-ChildItem $dir -Directory | Where-Object { $_.Name -like '8.*' }) { return $true }
        }
    }
    return $false
}

# ---------- 提权后的复制阶段 ----------
if ($CopyOnly) {
    try {
        Unblock-File -Path $Src -ErrorAction SilentlyContinue
        Copy-Item -Path $Src -Destination $Dest -Force
        Unblock-File -Path $Dest -ErrorAction SilentlyContinue
        exit 0
    } catch {
        Write-Host "复制失败：$($_.Exception.Message)" -ForegroundColor Red
        Start-Sleep -Seconds 5
        exit 1
    }
}

# ---------- 普通权限阶段 ----------
Write-Host ''
Write-Host '  翻翻时钟 安装程序' -ForegroundColor Cyan
Write-Host '  ------------------'

if (-not (Test-Path $Src)) {
    Write-Host "  未找到 $ScrName，请确认它与本脚本位于同一文件夹。" -ForegroundColor Red
    Read-Host '  按回车键退出'; exit 1
}

Write-Host '  [1/3] 检查 .NET 8 桌面运行时……' -NoNewline
if (Test-DesktopRuntime8) {
    Write-Host ' 已安装' -ForegroundColor Green
} else {
    Write-Host ' 未安装' -ForegroundColor Yellow
    Write-Host ''
    Write-Host '  翻翻时钟需要「.NET 8 桌面运行时 (x64)」才能运行。' -ForegroundColor Yellow
    Write-Host '  即将打开微软官方下载页，请下载「.NET 桌面运行时 8.x  Windows x64」并安装，'
    Write-Host '  然后重新运行本安装脚本。'
    Start-Process 'https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0'
    Read-Host '  按回车键退出'; exit 1
}

Write-Host '  [2/3] 复制到系统目录（需要管理员权限）……' -NoNewline
$p = Start-Process -FilePath 'powershell.exe' -Verb RunAs -Wait -PassThru -WindowStyle Hidden -ArgumentList @(
    '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-CopyOnly')
if ($p.ExitCode -ne 0 -or -not (Test-Path $Dest)) {
    Write-Host ' 失败' -ForegroundColor Red
    Read-Host '  按回车键退出'; exit 1
}
Write-Host ' 完成' -ForegroundColor Green

Write-Host '  [3/3] 设为当前屏保并打开设置……' -NoNewline
Start-Process -FilePath 'rundll32.exe' -ArgumentList "desk.cpl,InstallScreenSaver $FinalPath"
Write-Host ' 完成' -ForegroundColor Green
Write-Host ''
Write-Host '  安装成功！在弹出的窗口中可设置等待时间，点「设置」调整时钟外观。' -ForegroundColor Green
Start-Sleep -Seconds 3
