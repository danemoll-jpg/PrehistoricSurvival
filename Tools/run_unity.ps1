# Prehistoric Survival: Unity in batch mode through run_hidden.ps1 (hidden desktop, no console, Below Normal, PID recorded,
# audio metered). Never start Unity.exe straight from a shell: its console window takes the focus.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\run_unity.ps1 -UnityArgs "-quit -executeMethod X -logFile <log>" [-Project <path>] [-Graphics] [-TimeoutSec 3600]
#   -Project: defaults to this repo (the Prehistoric Survival Unity project). Round 0 also points it at the scratch audit copy.
#   -Graphics: leaves out -nographics (builds and off-screen rendering need the GPU; still batch mode, still no window).
param([string]$UnityArgs = "", [string]$Project = "", [int]$TimeoutSec = 3600, [switch]$Graphics)
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.1f1\Editor\Unity.exe"
if (-not $Project) { $Project = Split-Path -Parent $PSScriptRoot }
$ng = if ($Graphics) { "" } else { "-nographics " }
& (Join-Path $PSScriptRoot "run_hidden.ps1") -Exe $unity -ArgList "-batchmode $ng-projectPath `"$Project`" $UnityArgs" -Console -TimeoutSec $TimeoutSec
exit $LASTEXITCODE
