#!/bin/sh
# Compile Builds/Mac/Tycoon.app en passant par la file d'attente commune, puis affiche les erreurs.
cd "$(dirname "$0")/.." || exit 1; mkdir -p Logs
python3 "../../tycoon 3/tools/PORT_UNITY/tour.py" unity -batchmode -nographics -quit -buildTarget OSXUniversal -projectPath "$PWD" -executeMethod Build.Mac -logFile "$PWD/Logs/build.log"; code=$?
grep -E "error CS|warning CS0|Shader error|THOCK compilation|Compilation refusée|\.uss.*(error|warning)" Logs/build.log | sort -u | cut -c1-260 | head -40; echo "code $code"; exit $code
