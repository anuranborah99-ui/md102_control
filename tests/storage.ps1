# Runs the real exe and checks that it leaves nothing next to itself.
# It writes to %APPDATA%\MD102Control and clears it first, so it is for the build machine only.
param([string]$Exe = 'dist\MD102Control.exe')
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw 'This clears %APPDATA%\MD102Control. Run it on the build machine.' }

$data = "$env:APPDATA\MD102Control"
$work = "$env:RUNNER_TEMP\md102-storage"
$app = "$work\MD102Control.exe"
$failed = 0
function Check($what, $ok) { if ($ok) { "ok    $what" } else { "FAIL  $what"; $script:failed++ } }
function Fresh { foreach ($d in $data, $work) { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }; New-Item -ItemType Directory $work | Out-Null }
function Names { (Get-ChildItem $work -Force | Sort-Object Name | ForEach-Object Name) -join ', ' }
function Start-App {
    $script:p = Start-Process $app '--tray' -PassThru
    $e = $null
    for ($i = 0; $i -lt 60 -and -not [Threading.EventWaitHandle]::TryOpenExisting('MD102Control_ShowWindow_v1', [ref]$e); $i++) { Start-Sleep -Milliseconds 250 }
    if ($e) { $e.Dispose() }
    Start-Sleep 3       # loading, first save, clean-up
    if ($p.HasExited) { throw 'The app closed by itself.' }
}
# The same way Shelf closes an app.
function Stop-App {
    $e = $null
    if (-not [Threading.EventWaitHandle]::TryOpenExisting('Local\MD102Control.Exit', [ref]$e)) { return $false }
    [void]$e.Set(); $e.Dispose()
    return $p.WaitForExit(12000)
}
function Speed($file) { ([xml](Get-Content $file -Raw)).MD102Control.DoubleClickTime }

$version = [regex]::Match((Get-Content src\TrayApp.cs -Raw), 'Version *= *"([0-9.]+)"').Groups[1].Value
Check "exe file version is $version" ((Get-Item $Exe).VersionInfo.FileVersion -eq "$version.0")

'-- First start'
Fresh; Copy-Item $Exe $app
Start-App
Check 'closes on the signal Shelf sends' (Stop-App)
Check "only the exe is in its folder ($(Names))" ((Names) -eq 'MD102Control.exe')
Check 'settings and stats are in AppData' ((Test-Path "$data\MD102Control.settings.xml") -and (Test-Path "$data\MD102Control.stats.xml"))

'-- Update from 2.3.0, as Shelf does it'
Fresh
Invoke-WebRequest 'https://github.com/anuranborah99-ui/md102_control/releases/download/v2.3.0/MD102Control.exe' -OutFile $app -UseBasicParsing
Start-App
Start-Process $app '--exit' -Wait; [void]$p.WaitForExit(12000)
Check "2.3.0 did leave files there ($(Names))" ((Names) -like '*settings.xml*stats.xml*')
foreach ($d in $data, $work) {
    $f = "$d\MD102Control.settings.xml"
    (Get-Content $f -Raw) -replace '<DoubleClickTime>\d+<', '<DoubleClickTime>432<' | Set-Content $f -Encoding utf8
}
Remove-Item "$data\MD102Control.stats.xml"      # only the copy next to the exe is left: it must be picked up
$before = (Get-FileHash "$work\MD102Control.stats.xml").Hash
Move-Item $app "$app.shelf-old"; Copy-Item $Exe $app
Start-App
Check 'old exe from the update is gone' (-not (Test-Path "$app.shelf-old"))
Check 'closes again' (Stop-App)
Check "settings were kept (double-click $(Speed "$data\MD102Control.settings.xml") ms, set to 432)" ((Speed "$data\MD102Control.settings.xml") -eq '432')
Check 'stats are in AppData' (Test-Path "$data\MD102Control.stats.xml")
Check 'old files were left alone' ((Get-FileHash "$work\MD102Control.stats.xml").Hash -eq $before)

'-- After the old files are deleted'
Remove-Item "$work\*.xml"
Start-App; [void](Stop-App)
Check "only the exe is in its folder ($(Names))" ((Names) -eq 'MD102Control.exe')
Check "settings were kept (double-click $(Speed "$data\MD102Control.settings.xml") ms, set to 432)" ((Speed "$data\MD102Control.settings.xml") -eq '432')

'-- A settings file that turns up next to the exe later'
(Get-Content "$data\MD102Control.settings.xml" -Raw) -replace '<DoubleClickTime>\d+<', '<DoubleClickTime>999<' | Set-Content "$work\MD102Control.settings.xml" -Encoding utf8
(Get-Item "$work\MD102Control.settings.xml").LastWriteTime = (Get-Date).AddMinutes(5)
Start-App; [void](Stop-App)
Check "it is ignored (double-click $(Speed "$data\MD102Control.settings.xml") ms, not 999)" ((Speed "$data\MD102Control.settings.xml") -eq '432')

if ($failed) { throw "$failed checks failed." }
