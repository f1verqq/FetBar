# Installs StayBar for the current user (no admin rights needed).
#
#   Right-click install.ps1 > Run with PowerShell, or in PowerShell:
#   powershell -ExecutionPolicy Bypass -File .\install.ps1
#
# What it does:
#   - quits a running StayBar cleanly (that brings the Windows taskbar back) so the files can be replaced
#   - copies StayBar.exe, restore-taskbar.bat and uninstall.ps1 to %LOCALAPPDATA%\Programs\StayBar
#   - adds StayBar to the Start menu
#   - if "Start StayBar with Windows" was on, points it at the new copy
#   - starts StayBar (skip with -NoLaunch)
# Your settings stay in %LOCALAPPDATA%\StayBar and are not touched.

param(
    [string]$Destination = (Join-Path $env:LOCALAPPDATA 'Programs\StayBar'),
    [switch]$NoStartMenu,
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$exe = Join-Path $source 'StayBar.exe'
if (-not (Test-Path $exe)) { throw "StayBar.exe was not found next to install.ps1 ($source)." }

# 1. A running StayBar quits cleanly first (it gives the Windows taskbar back).
$running = @(Get-Process -Name StayBar -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
    Write-Host 'Closing the running StayBar...'
    $path = ($running | Where-Object { $_.Path } | Select-Object -First 1).Path
    if ($path) { & $path --quit }
    $running | Wait-Process -Timeout 15 -ErrorAction SilentlyContinue
}

# 2. The files.
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
foreach ($name in 'StayBar.exe', 'restore-taskbar.bat', 'uninstall.ps1', 'README.md', 'LICENSE') {
    $f = Join-Path $source $name
    if (Test-Path $f) { Copy-Item $f -Destination $Destination -Force }
}
$installed = Join-Path $Destination 'StayBar.exe'
Write-Host "Installed to $Destination"

# 3. The Start menu.
if (-not $NoStartMenu) {
    $programs = [Environment]::GetFolderPath('Programs')
    $shell = New-Object -ComObject WScript.Shell
    $lnk = $shell.CreateShortcut((Join-Path $programs 'StayBar.lnk'))
    $lnk.TargetPath = $installed
    $lnk.WorkingDirectory = $Destination
    $lnk.Description = 'StayBar: a customizable bar for Windows'
    $lnk.Save()
    $stop = $shell.CreateShortcut((Join-Path $programs 'StayBar - bring back the Windows taskbar.lnk'))
    $stop.TargetPath = Join-Path $Destination 'restore-taskbar.bat'
    $stop.WorkingDirectory = $Destination
    $stop.Save()
    Write-Host 'Added to the Start menu.'
}

# 4. "Start StayBar with Windows" (set in StayBar's Settings): keep it, pointed at this copy.
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ((Get-ItemProperty -Path $run -Name StayBar -ErrorAction SilentlyContinue) -ne $null) {
    Set-ItemProperty -Path $run -Name StayBar -Value ('"' + $installed + '"')
    Write-Host 'StayBar still starts with Windows, from the new copy.'
}

# 5. Start it.
if (-not $NoLaunch) { Start-Process -FilePath $installed -WorkingDirectory $Destination }
Write-Host 'Done. To remove StayBar later, run uninstall.ps1 from the install folder.'
