#!/bin/bash
# Tools/u.sh <Class.Method> [timeout s]: runs an editor method hidden (muted, never takes focus) and prints what matters from its log
cd "$(dirname "$0")/.."; L="$(pwd -W)/local/logs/$1.log"; mkdir -p local/logs
powershell -ExecutionPolicy Bypass -File Tools/run_unity.ps1 -Graphics -TimeoutSec ${2:-900} -UnityArgs "-quit -executeMethod Prehistoric.EditorTools.$1 -logFile $L" | grep -E "FOCUS|EXIT|TIMEOUT|AUDIO"
grep -E "error CS|^\[(World|Setup|Shots|Animals)\]|^\w*Exception|^BUILD|Shader error|^  at Prehistoric|no [m]_" "local/logs/$1.log" | awk '!s[$0]++' | head -${3:-40}
