# Prehistoric Survival: a test launch of a built game exe through run_hidden.ps1 (hidden desktop, Below Normal, PID recorded,
# audio metered). Windowed at the given size; Unity's own registry key for the game (window size / mode) is backed up first
# and put back after, so a test never changes what Dan's own launches remember.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\run_exe.ps1 -Exe <game.exe> -GameArgs "<args>" -Log <Player.log>
#        [-Width 1920 -Height 1080] [-TimeoutSec 1800] [-RegKey "HKCU\Software\<Company>\<Product>"]
# The game must mute itself from its first frame for test runs (-mute in Prehistoric Survival from Round 1); the printed
# AUDIO PEAK is the proof and must be 0.
param([Parameter(Mandatory = $true)][string]$Exe, [string]$GameArgs = "", [Parameter(Mandatory = $true)][string]$Log,
      [int]$Width = 1920, [int]$Height = 1080, [int]$TimeoutSec = 1800, [string]$RegKey = "HKCU\Software\Primal Legacy\Primal Legacy")
# One fixed backup file: if it is still there, the last test was cut off before it could put the settings back, so that file holds Dan's own.
$tmp = Join-Path (Split-Path $PSScriptRoot) "local\window-settings-before-test.reg"
if (Test-Path $tmp) { $hadKey = $true; "SETTINGS taken from the backup of an interrupted test" }
else { cmd /c "reg query `"$RegKey`" >nul 2>&1"; $hadKey = ($LASTEXITCODE -eq 0); if ($hadKey) { cmd /c "reg export `"$RegKey`" `"$tmp`" /y >nul 2>&1" } }
try {
    & (Join-Path $PSScriptRoot "run_hidden.ps1") -Exe $Exe -ArgList "$GameArgs -screen-fullscreen 0 -screen-width $Width -screen-height $Height -logFile `"$Log`"" -TimeoutSec $TimeoutSec
    $code = $LASTEXITCODE
}
finally {
    cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"
    if ($hadKey) { cmd /c "reg import `"$tmp`" >nul 2>&1"; Remove-Item $tmp -ErrorAction SilentlyContinue }
}
exit $code
