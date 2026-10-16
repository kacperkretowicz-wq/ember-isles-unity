#!/bin/bash
set -u
OUT=/tmp/codex-tempo-unity
free -g > "$OUT/memory-before.txt"
AVAIL=$(awk '/^Mem:/{print $7}' "$OUT/memory-before.txt")
if [ "$AVAIL" -le 4 ]; then
  echo "POMINIĘTO Unity: available=${AVAIL}G (wymagane >4)" > "$OUT/launch.log"
  echo 76 > "$OUT/exit-code.txt"
  exit 76
fi
flock -n /workspace/koordynacja/unity-batch.lock env HOME=/home/box DISPLAY=:3 OGRODEK_SIM_OUT="$OUT/sim" \
  /home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -force-glcore -batchmode \
  -projectPath /workspace/wt-claude-rdzen -runTests -testPlatform EditMode \
  -testResults "$OUT/editmode-final.xml" -logFile "$OUT/editmode-final.log" > "$OUT/launch.log" 2>&1
RESULT=$?
echo "$RESULT" > "$OUT/exit-code.txt"
exit "$RESULT"
