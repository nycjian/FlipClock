#Requires -Version 5.1
<#
  构建发布翻翻时钟（FlipClock.scr）并打包为 dist\翻翻时钟-v1.1.0.zip
#>
$ErrorActionPreference = 'Stop'
$Root = $PSScriptRoot
$Ver = '1.1.0'
$PubDir = Join-Path $Root 'src\FlipClock\bin\Release\net8.0-windows\win-x64\publish'
$StageDir = Join-Path $Root "dist\翻翻时钟-v$Ver"
$ZipPath = Join-Path $Root "dist\翻翻时钟-v$Ver.zip"

Write-Host '[1/3] 发布单文件 FlipClock.scr……' -ForegroundColor Cyan
dotnet publish (Join-Path $Root 'src\FlipClock\FlipClock.csproj') -c Release -nologo
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish 失败' }

$scr = Join-Path $PubDir 'FlipClock.scr'
if (-not (Test-Path $scr)) { throw "未生成 $scr" }

Write-Host '[2/3] 组装发布目录……' -ForegroundColor Cyan
if (Test-Path $StageDir) { Remove-Item $StageDir -Recurse -Force }
New-Item -ItemType Directory -Force $StageDir | Out-Null

Copy-Item $scr $StageDir
Copy-Item (Join-Path $Root 'scripts\安装.cmd') $StageDir
Copy-Item (Join-Path $Root 'scripts\卸载.cmd') $StageDir
Copy-Item (Join-Path $Root 'scripts\install.ps1') $StageDir
Copy-Item (Join-Path $Root 'scripts\uninstall.ps1') $StageDir
Copy-Item (Join-Path $Root '说明.md') $StageDir

Write-Host '[3/3] 生成压缩包……' -ForegroundColor Cyan
if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
Compress-Archive -Path "$StageDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal

$sizeKB = [Math]::Round((Get-Item $scr).Length / 1KB, 1)
$zipKB = [Math]::Round((Get-Item $ZipPath).Length / 1KB, 1)
Write-Host ''
Write-Host "完成！" -ForegroundColor Green
Write-Host "  FlipClock.scr : $scr ($sizeKB KB)"
Write-Host "  发布目录       : $StageDir"
Write-Host "  压缩包         : $ZipPath ($zipKB KB)"
