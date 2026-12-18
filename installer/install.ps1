$ErrorActionPreference = "Stop"

$InstallDir = Join-Path $env:LOCALAPPDATA "nbrs\nbrs.Launcher"
$PublishDir = Join-Path $PSScriptRoot "..\publish"
$ExeSource  = Join-Path $PublishDir "nbrs.Launcher.exe"
$ManifestSource = Join-Path $PublishDir "app.manifest.json"

if (-not (Test-Path $ExeSource)) {
    Write-Error "لم يتم العثور على ملف النشر في: $ExeSource. قم بتشغيل dotnet publish أولاً."
    exit 1
}

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Copy-Item -Force $ExeSource (Join-Path $InstallDir "nbrs.Launcher.exe")
if (Test-Path $ManifestSource) {
    Copy-Item -Force $ManifestSource (Join-Path $InstallDir "app.manifest.json")
}

# Create Start Menu & Desktop Shortcuts
$WshShell = New-Object -ComObject WScript.Shell
$TargetExe = Join-Path $InstallDir "nbrs.Launcher.exe"

$StartMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$StartShortcut = $WshShell.CreateShortcut((Join-Path $StartMenuDir "nbrs Launcher.lnk"))
$StartShortcut.TargetPath = $TargetExe
$StartShortcut.WorkingDirectory = $InstallDir
$StartShortcut.Save()

$DesktopDir = [Environment]::GetFolderPath("Desktop")
$DesktopShortcut = $WshShell.CreateShortcut((Join-Path $DesktopDir "nbrs Launcher.lnk"))
$DesktopShortcut.TargetPath = $TargetExe
$DesktopShortcut.WorkingDirectory = $InstallDir
$DesktopShortcut.Save()

Write-Output "تم التثبيت بنجاح في: $InstallDir"
