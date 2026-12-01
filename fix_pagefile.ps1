# fix_pagefile.ps1 —— 扩大虚拟内存（页面文件），解决 Unity/IL2CPP 构建时内存不足
# 用法：右键本文件 → 使用 PowerShell 运行（自动请求管理员权限）
# 效果：C 盘页面文件 8GB（保留系统转储能力）+ D 盘页面文件 32~64GB → 提交上限从 ~55GB 提升到 ~100GB
# 注意：修改后需要【重启电脑】才生效。

$ErrorActionPreference = 'Stop'

# 1) 自动提权
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "请求管理员权限..."
    Start-Process pwsh -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

Write-Host "=== 当前页面文件配置 ==="
Get-CimInstance Win32_PageFileSetting | Select-Object Name, InitialSize, MaximumSize | Format-Table -AutoSize

Write-Host "=== 应用新配置 ==="

# 2) C 盘：固定 8GB（最小=最大，保留完整转储）
$cSetting = Get-CimInstance -ClassName Win32_PageFileSetting -Filter "Name='C:\\pagefile.sys'"
if ($cSetting) {
    Set-CimInstance -InputObject $cSetting -Property @{ InitialSize = 8192; MaximumSize = 8192 }
} else {
    New-CimInstance -ClassName Win32_PageFileSetting -Property @{ Name = 'C:\pagefile.sys'; InitialSize = 8192; MaximumSize = 8192 }
}
Write-Host "C:\pagefile.sys  → 8GB / 8GB"

# 3) D 盘：32~64GB（D 盘剩余空间充足时；如 D 盘空间不足会自动降为 16~32GB）
$dFreeGB = (Get-PSDrive D -ErrorAction SilentlyContinue).Free / 1GB
$dInit = 32768; $dMax = 65536
if ($dFreeGB -and $dFreeGB -lt 80) { $dInit = 16384; $dMax = 32768 }
$dSetting = Get-CimInstance -ClassName Win32_PageFileSetting -Filter "Name='D:\\pagefile.sys'"
if ($dSetting) {
    Set-CimInstance -InputObject $dSetting -Property @{ InitialSize = $dInit; MaximumSize = $dMax }
} else {
    New-CimInstance -ClassName Win32_PageFileSetting -Property @{ Name = 'D:\pagefile.sys'; InitialSize = $dInit; MaximumSize = $dMax }
}
Write-Host "D:\pagefile.sys → ${dInit}MB / ${dMax}MB"

Write-Host ""
Write-Host "=== 完成。请【重启电脑】后生效 ==="
Write-Host "重启后提交内存上限约：物理 32GB + 页面文件 40~72GB ≈ 72~104GB，IL2CPP 构建不会再爆内存。"
Read-Host "按回车退出"
