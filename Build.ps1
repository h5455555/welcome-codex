[CmdletBinding()]
param([switch]$Test, [switch]$Assets, [switch]$Preview)

$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Requires Windows x64 with .NET Framework 4.8.' }
$src = Join-Path $PSScriptRoot 'src'
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$common = 'WelcomeOptions','PerfData'
$hostFiles = $common + @('PluginWatch','PluginGate','StablePlacement','Recovery','Compatibility')
$player = $common + @('PluginArt','AdaptiveLoad','Motion','PluginFollow','Reattach','PluginRate',
    'Recovery','FrameCache','Glass','Focus','Alphabet','BrushInk','ScriptTest')
$wpf = 'PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,UIAutomationClient.dll,UIAutomationTypes.dll,System.Drawing.dll'
$forms = 'System.Windows.Forms.dll'

function Build-WelcomeProgram($name, $main, $sources, $refs, $target = 'winexe') {
    [string[]]$paths = foreach ($file in $sources) { Join-Path $src "$file.cs" }
    & $csc /nologo /optimize+ /codepage:65001 "/target:$target" "/main:$main" "/out:$name.exe" "/lib:$fx\WPF" "/r:$refs" @paths
    if ($LASTEXITCODE) { throw "Compilation failed for $name" }
}
function Invoke-WelcomeCheck($name, $option) {
    $proc = Start-Process (Join-Path $out "$name.exe") -WorkingDirectory $out -ArgumentList $option -WindowStyle Hidden -Wait -PassThru
    if ($proc.ExitCode) { throw "$name $option exited with $($proc.ExitCode)" }
    Write-Host "PASS $name $option"
}
Push-Location $out
try {
    Build-WelcomeProgram WelcomeHost Welcome $hostFiles $forms
    Build-WelcomeProgram WelcomePlayer Welcome $player $wpf
    Build-WelcomeProgram WelcomePanel PanelApp ($player + 'Panel') $wpf
    Build-WelcomeProgram RestoreWelcome RestoreWelcome ($common + 'RestoreWelcome') $forms
    Build-WelcomeProgram Sky Sky @('Sky') System.Drawing.dll exe
    Copy-Item -LiteralPath (Join-Path $src 'WelcomePanel.xaml') -Destination $out -Force
    & .\Sky.exe
    if ($LASTEXITCODE) { throw 'Theme generation failed' }
    if ($Test) {
        Build-WelcomeProgram PerfTest PerfTest ($player + 'PerfTest') $wpf exe
        foreach ($flag in '/pace','/corners','/letters','/cache','/render') { Invoke-WelcomeCheck WelcomePlayer $flag }
        Invoke-WelcomeCheck WelcomePanel /check
        if (!(Test-Path panel-test.png)) { throw 'Settings test skipped. Close the settings panel.' }
        Get-Content letters-report.txt
    }
    if ($Assets) {
        Build-WelcomeProgram Assets Assets ($player + 'Assets') $wpf exe
        & .\Assets.exe
        if ($LASTEXITCODE) { throw 'Artwork generation failed' }
        Copy-Item -Path welcome.png,icon.png -Destination (Join-Path $PSScriptRoot 'market\plugins\welcome-codex\assets') -Force
    }
    if ($Preview) {
        Build-WelcomeProgram ExportWelcome ExportSilk ($player + 'ExportWelcome') $wpf exe
        Copy-Item -Path "$src\PreviewHead.txt","$src\PreviewTail.txt" -Destination $out -Force
        & .\ExportWelcome.exe
        if ($LASTEXITCODE) { throw 'Preview export failed' }
    }
    Write-Host "Built in $out"
} finally { Pop-Location }
