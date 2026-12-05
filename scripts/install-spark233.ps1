param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs/spark233'),
    [switch]$Autostart
)
. "$PSScriptRoot/release-common.ps1"

$root = Resolve-PaneRoot $InstallDir
$app = Join-Path $root 'app'
$exe = Join-Path $app 'spark233.exe'
$payload = Join-Path $PSScriptRoot 'payload'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\spark233'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$programs = [Environment]::GetFolderPath('Programs')
$shortcutPath = Join-Path $programs 'spark233/spark233.lnk'
Assert-PanePath $shortcutPath $programs
$shell = New-Object -ComObject WScript.Shell
$existing = Get-ItemProperty -LiteralPath $uninstallKey -Name InstallLocation -ErrorAction SilentlyContinue
if ($existing -and $existing.InstallLocation -ne $root) {
    throw "spark233 is already installed at $($existing.InstallLocation)"
}
if (!$existing -and (Test-Path -LiteralPath $app)) {
    throw "The application directory already exists and is not registered: $app"
}
if ((Test-Path -LiteralPath $shortcutPath) -and $shell.CreateShortcut($shortcutPath).TargetPath -ne $exe) {
    throw "The existing shortcut points outside this installation: $shortcutPath"
}
if ($Autostart) {
    $startup = Get-ItemProperty -LiteralPath $runKey -Name 'PaneRust' -ErrorAction SilentlyContinue
    if ($startup -and !(Test-PaneStartupCommand $startup.PaneRust $exe)) {
        throw 'The existing spark233 startup entry points outside this installation.'
    }
}
if (Get-Process spark233 -ErrorAction SilentlyContinue | Where-Object Path -eq $exe) {
    throw 'Quit the installed spark233 from its tray menu before installing.'
}
Get-Item -LiteralPath (Join-Path $payload 'spark233.exe') | Out-Null
Assert-PanePath $app $root
New-Item -ItemType Directory -Force -Path $app | Out-Null
Get-ChildItem -LiteralPath $payload | Copy-Item -Destination $app -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/uninstall-spark233.ps1","$PSScriptRoot/release-common.ps1" -Destination $root -Force

New-Item -ItemType Directory -Force -Path (Split-Path $shortcutPath -Parent) | Out-Null
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $app
$shortcut.Save()
if ($Autostart) {
    Set-ItemProperty -LiteralPath $runKey -Name 'PaneRust' -Value ('"{0}" --autostart' -f $exe)
}

$engine = Join-Path $env:SystemRoot 'System32/WindowsPowerShell/v1.0/powershell.exe'
$command = '"{0}" -NoProfile -ExecutionPolicy Bypass -File "{1}"' -f $engine,(Join-Path $root 'uninstall-spark233.ps1')
New-Item -Path $uninstallKey -Force | Out-Null
$registration = @{
    DisplayName = 'spark233'
    Publisher = 'spark233'
    DisplayIcon = $exe
    InstallLocation = $root
    UninstallString = $command
    NoModify = 1
    NoRepair = 1
}
foreach ($entry in $registration.GetEnumerator()) {
    Set-ItemProperty -LiteralPath $uninstallKey -Name $entry.Key -Value $entry.Value
}
Write-Host "Installed spark233 to $root"
