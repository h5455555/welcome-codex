[CmdletBinding()]
param(
    [ValidateSet('Install','Update','Uninstall')]
    [string]$Action = 'Install',
    [switch]$Sandbox
)

$ErrorActionPreference = 'Stop'
$build = Join-Path $PSScriptRoot 'build'
$dest = Join-Path $env:LOCALAPPDATA 'WelcomeCodex'
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Welcome Codex.lnk'
$priorHome = $env:CODEX_HOME
if ($Sandbox) {
    $dest = Join-Path $build 'test-instance'
    $env:CODEX_HOME = Join-Path $build 'test-home'
    New-Item -ItemType Directory -Path $env:CODEX_HOME -Force | Out-Null
}
$market = Join-Path $dest 'market'
$hostExe = Join-Path $dest 'WelcomeHost.exe'
$stamp = Join-Path $dest 'installed.txt'
$plugin = 'welcome-codex@welcome-codex-local'
# Keep this order synchronized with RestoreWelcome.cs.
$files = 'WelcomePanel.xaml','WelcomePlayer.exe','WelcomePanel.exe','WelcomeHost.exe','sky0.png','sky1.png','sky2.png'
$payload = $files + 'RestoreWelcome.exe'
$marketFiles = '.agents/plugins/marketplace.json','plugins/welcome-codex/.codex-plugin/plugin.json',
    'plugins/welcome-codex/skills/welcome-settings/SKILL.md','plugins/welcome-codex/assets/icon.png',
    'plugins/welcome-codex/assets/welcome.png'

function Invoke-WelcomeCli {
    & codex plugin @args
    if ($LASTEXITCODE) { throw "codex plugin $args failed. Check your Codex CLI version." }
}

function Stop-WelcomeHelper {
    if ($Sandbox) { return }
    foreach ($process in Get-Process -Name WelcomePlayer,WelcomePanel,WelcomeHost -ErrorAction SilentlyContinue) {
        if ($process.Path -eq $hostExe) {
            $signal = [Threading.EventWaitHandle]::OpenExisting('Local\WelcomeCodexRollbackSignal')
            try { [void]$signal.Set() } finally { $signal.Dispose() }
            if (!$process.WaitForExit(5000)) { throw 'WelcomeHost is still running.' }
        }
        elseif ($process.Path -in @((Join-Path $dest 'WelcomePanel.exe'), (Join-Path $dest 'WelcomePlayer.exe'))) {
            throw 'Close the settings panel and wait for the animation to finish.'
        }
    }
}

try {
    Get-Command codex -ErrorAction Stop | Out-Null
    $installed = (Test-Path -LiteralPath $stamp) -and ((Get-Content -LiteralPath $stamp -Raw).Trim() -eq $plugin)
    if ($Action -ne 'Install' -and !$installed) { throw "No installation identified at $dest" }
    if ($Action -eq 'Install' -and $installed) { throw 'Already installed. Use -Action Update.' }
    if (!$installed -and (Test-Path -LiteralPath $hostExe)) { throw 'Unknown existing helper. Check the installation folder.' }
    if (!$Sandbox) {
        $shell = New-Object -ComObject WScript.Shell
        $link = $shell.CreateShortcut($startup)
        if ((Test-Path -LiteralPath $startup) -and $link.TargetPath -ne $hostExe) {
            throw 'An unrelated Windows startup entry has the same name.'
        }
    }
    if ($Action -eq 'Uninstall') {
        Stop-WelcomeHelper
        Invoke-WelcomeCli remove $plugin
        Invoke-WelcomeCli marketplace remove welcome-codex-local
        if (!$Sandbox -and (Test-Path -LiteralPath $startup)) { Remove-Item -LiteralPath $startup }
        foreach ($name in $payload + $marketFiles.ForEach({ "market/$_" }) + 'installed.txt') {
            $file = Join-Path $dest $name
            if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file }
        }
        Write-Host "Uninstalled. Local settings, logs and backups are retained in $dest."
        return
    }

    & (Join-Path $PSScriptRoot 'Build.ps1')
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    if ($installed) {
        Stop-WelcomeHelper
        $backup = Join-Path $dest 'previous'
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        $hashes = foreach ($file in $files) {
            $original = Join-Path $dest $file
            Copy-Item -LiteralPath $original -Destination $backup -Force
            (Get-FileHash -LiteralPath $original -Algorithm SHA256).Hash
        }
        Set-Content -LiteralPath (Join-Path $backup 'sha256.txt') -Value $hashes -Encoding Ascii
    }
    foreach ($file in $marketFiles) {
        $to = Join-Path $market $file
        New-Item -ItemType Directory -Path (Split-Path -Parent $to) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "market/$file") -Destination $to -Force
    }
    Invoke-WelcomeCli marketplace add $market
    Invoke-WelcomeCli add $plugin
    foreach ($file in $payload) { Copy-Item -LiteralPath (Join-Path $build $file) -Destination $dest -Force }
    Set-Content -LiteralPath $stamp -Value $plugin -Encoding Ascii
    if (!$Sandbox) {
        $link.TargetPath = $hostExe
        $link.Arguments = '/login'
        $link.WorkingDirectory = $dest
        $link.Save()
        Start-Process -FilePath $hostExe -ArgumentList '/login' -WindowStyle Hidden
    }
    Write-Host "Ready in $dest"
} finally {
    if ($Sandbox) { $env:CODEX_HOME = $priorHome }
}
