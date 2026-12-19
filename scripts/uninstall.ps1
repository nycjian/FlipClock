#Requires -Version 5.1
<#
  翻翻时钟 卸载脚本
#>
param([switch]$DeleteOnly)

$ErrorActionPreference = 'Stop'
$ScrName = 'FlipClock.scr'
$SysDir = if ([Environment]::Is64BitOperatingSystem -and -not [Environment]::Is64BitProcess) {
    Join-Path $env:SystemRoot 'Sysnative'
} else {
    Join-Path $env:SystemRoot 'System32'
}
$Target = Join-Path $SysDir $ScrName

if ($DeleteOnly) {
    try {
        Get-Process -Name 'FlipClock' -ErrorAction SilentlyContinue | Stop-Process -Force
        if (Test-Path $Target) { Remove-Item $Target -Force }
        exit 0
    } catch {
        Write-Host "删除失败：$($_.Exception.Message)" -ForegroundColor Red
        Start-Sleep -Seconds 5
        exit 1
    }
}

Write-Host ''
Write-Host '  翻翻时钟 卸载程序' -ForegroundColor Cyan
Write-Host '  ------------------'

# 1. 如果当前屏保是翻翻时钟，改为「无」
$desk = 'HKCU:\Control Panel\Desktop'
$cur = (Get-ItemProperty -Path $desk -Name 'SCRNSAVE.EXE' -ErrorAction SilentlyContinue).'SCRNSAVE.EXE'
if ($cur -and $cur -match 'FlipClock\.scr$') {
    Remove-ItemProperty -Path $desk -Name 'SCRNSAVE.EXE'
    Write-Host '  [1/3] 已将当前屏保改为「无」' -ForegroundColor Green
} else {
    Write-Host '  [1/3] 当前屏保不是翻翻时钟，跳过'
}

# 2. 删除系统目录中的文件（需要管理员权限）
if (Test-Path $Target) {
    Write-Host '  [2/3] 删除系统目录文件（需要管理员权限）……' -NoNewline
    $p = Start-Process -FilePath 'powershell.exe' -Verb RunAs -Wait -PassThru -WindowStyle Hidden -ArgumentList @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-DeleteOnly')
    if ($p.ExitCode -eq 0 -and -not (Test-Path $Target)) { Write-Host ' 完成' -ForegroundColor Green }
    else { Write-Host ' 失败' -ForegroundColor Red }
} else {
    Write-Host '  [2/3] 系统目录中未找到 FlipClock.scr，跳过'
}

# 3. 用户设置
$cfg = Join-Path $env:APPDATA 'FlipClock'
if (Test-Path $cfg) {
    $ans = Read-Host '  [3/3] 是否同时删除个人设置？(y/N)'
    if ($ans -match '^[yY]') { Remove-Item $cfg -Recurse -Force; Write-Host '        已删除' -ForegroundColor Green }
    else { Write-Host "        已保留：$cfg" }
} else {
    Write-Host '  [3/3] 无个人设置文件'
}

Write-Host ''
Write-Host '  卸载完成。' -ForegroundColor Green
Start-Sleep -Seconds 3
