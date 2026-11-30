[CmdletBinding()]
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\GoT-Player'
$startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
$shortcutPath = Join-Path $startMenu 'GoT-Player.lnk'

if ($Uninstall) {
    Remove-Item $shortcutPath -Force -ErrorAction SilentlyContinue
    Remove-Item $installRoot -Recurse -Force -ErrorAction SilentlyContinue
    Write-Output 'GoT-Player was removed from this Windows user account.'
    exit 0
}

$sourceRoot = Join-Path $PSScriptRoot 'artifacts\SimpleDvdPlayer-win-x64'
$sourceExecutable = Join-Path $sourceRoot 'SimpleDvdPlayer.exe'
if (!(Test-Path $sourceExecutable)) {
    throw 'The self-contained Windows package is missing. Run .\run.ps1 -Mode Publish first.'
}

New-Item -ItemType Directory -Path $installRoot -Force | Out-Null
Copy-Item -Path (Join-Path $sourceRoot '*') -Destination $installRoot -Recurse -Force
New-Item -ItemType Directory -Path $startMenu -Force | Out-Null
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = Join-Path $installRoot 'SimpleDvdPlayer.exe'
$shortcut.WorkingDirectory = $installRoot
$shortcut.Description = 'GoT-Player für Ruth und Philipp'
$shortcut.Save()
Write-Output "Installed for the current user at $installRoot"