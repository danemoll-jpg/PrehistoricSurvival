#!/bin/bash
# Tools/check.sh <name> [width height] [extra args]: plays the built game through by itself, hidden and silent; pictures and report.txt in local/<name>
cd "$(dirname "$0")/.."; n=${1:?give the check a name}; w=${2:-1920}; h=${3:-1080}; D="$(pwd -W)/local/$n"; rm -rf "local/$n"; mkdir -p "local/$n"
powershell -ExecutionPolicy Bypass -File Tools/run_exe.ps1 -Exe "$(pwd -W)/${PS_BUILD:-Builds/Windows}/PrimalLegacy.exe" -GameArgs "-mute -new -psCheck $D $4" -Log "$D/player.log" -Width $w -Height $h -TimeoutSec ${PS_TIME:-540} | grep -E "FOCUS|EXIT|TIMEOUT|AUDIO"
cat "local/$n/report.txt"; grep -E "Exception|no sound|Shader" "local/$n/player.log" | sort | uniq -c | head
