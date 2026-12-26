# Prehistoric Survival (Round 0, Dan's testing rules): runs one program the way every test must run.
#   - on the separate, never-shown desktop "PrehistoricTests" (no window on Dan's desktop, can never take his focus);
#   - at Below Normal priority from creation;
#   - its PID recorded in <PidFile> (only processes this project started are ever stopped, by that PID);
#   - its audio measured all the way through (Windows audio-session peak meter): prints "AUDIO PEAK <0..1>".
# A muted run must print AUDIO PEAK 0.000000. Prints FOCUS TAKEN <n> (must be 0) and EXIT <code>.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\run_hidden.ps1 -Exe <program> -ArgList "<args>" [-Console] [-TimeoutSec 3600] [-PidFile <file>]
#   -Console: a console program (Unity in batch mode): CREATE_NO_WINDOW as well.
param([Parameter(Mandatory = $true)][string]$Exe, [string]$ArgList = "", [switch]$Console, [int]$TimeoutSec = 3600,
      [string]$PidFile = "")
$ErrorActionPreference = "Stop"
Add-Type -Path (Join-Path $PSScriptRoot "HeRun.cs") -ErrorAction SilentlyContinue
if (-not $PidFile) { $PidFile = Join-Path $env:TEMP "prehistoric_pids.txt" }
$procId = 0
$code = -1
try {
    # Windows remembers a muted program by its path: only ever the test build, never the installed game or the Unity editor
    [HeRun]::MuteSessions = ($Exe -replace "/", "\") -like "*\Builds\Next\PrimalLegacy.exe"
    $h = [HeRun]::Start((Resolve-Path $Exe).Path, $ArgList, [bool]$Console, [ref]$procId)
    Add-Content -Path $PidFile -Value "$(Get-Date -Format s) $procId $Exe"
    Write-Output "started PID $procId on WinSta0\$([HeRun]::TestDesktop), Below Normal priority"
    [HeRun]::StartFocusWatch($procId)
    [HeRun]::StartAudioMeter($procId)
    $code = [HeRun]::Wait($h, [uint32]($TimeoutSec * 1000))
    if ($code -eq -1) { Write-Output "TIMEOUT after $TimeoutSec s (stopped PID $procId)"; $code = 124 }
}
finally {
    [HeRun]::StopAudioMeter()
    [HeRun]::StopFocusWatch()
    if ($procId -ne 0) {
        # Children this run started (Unity's crash handler, its asset import workers, shader compilers): by parent PID only.
        Get-CimInstance Win32_Process -Filter "ParentProcessId = $procId" -ErrorAction SilentlyContinue |
            ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
        Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
    }
    [HeRun]::CloseTestDesktop()
}
$err = if ([HeRun]::AudioError) { " error: $([HeRun]::AudioError)" } else { "" }
Write-Output ("AUDIO PEAK {0:0.000000} (audio sessions {1}, meter readings {2}){3}" -f [HeRun]::AudioPeak, [HeRun]::AudioSessions, [HeRun]::AudioReadings, $err)
if ([HeRun]::AudioLoud) { Write-Output "AUDIO LOUD $([HeRun]::AudioLoud)" }
Write-Output "FOCUS TAKEN $([HeRun]::FocusTaken)"
Write-Output "EXIT $code"
exit $code
