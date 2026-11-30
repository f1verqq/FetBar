# Removes StayBar for the current user and brings the Windows taskbar back.
#
#   powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\Programs\StayBar\uninstall.ps1"
#
# Your settings, notes and to-dos in %LOCALAPPDATA%\StayBar are kept, unless you add -RemoveSettings.

param(
    [string]$InstallFolder = (Join-Path $env:LOCALAPPDATA 'Programs\StayBar'),
    [switch]$RemoveSettings
)

$ErrorActionPreference = 'Stop'

# 1. Quit StayBar cleanly: it restores the Windows taskbar on the way out.
$running = @(Get-Process -Name StayBar -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
    Write-Host 'Closing StayBar and bringing the Windows taskbar back...'
    $path = ($running | Where-Object { $_.Path } | Select-Object -First 1).Path
    if ($path) { & $path --quit }
    $running | Wait-Process -Timeout 15 -ErrorAction SilentlyContinue
}

# 2. No longer start with Windows.
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name StayBar -ErrorAction SilentlyContinue

# 3. The Start menu entries.
$programs = [Environment]::GetFolderPath('Programs')
foreach ($name in 'StayBar.lnk', 'StayBar - bring back the Windows taskbar.lnk') {
    Remove-Item -Path (Join-Path $programs $name) -Force -ErrorAction SilentlyContinue
}

# 4. The program files (this script lives there too: PowerShell has already read it).
if (Test-Path (Join-Path $InstallFolder 'StayBar.exe')) {
    Remove-Item -Path $InstallFolder -Recurse -Force
    Write-Host "Removed $InstallFolder"
}

# 5. Settings only when asked.
if ($RemoveSettings) {
    $data = Join-Path $env:LOCALAPPDATA 'StayBar'
    if (Test-Path $data) { Remove-Item -Path $data -Recurse -Force; Write-Host "Removed your settings in $data" }
}
else { Write-Host 'Your settings are kept in %LOCALAPPDATA%\StayBar (add -RemoveSettings to delete them).' }
Write-Host 'StayBar is uninstalled.'
