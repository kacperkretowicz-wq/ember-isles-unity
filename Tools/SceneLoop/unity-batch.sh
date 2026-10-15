#!/bin/bash
# Jeden proces Unity naraz: czeka na brak innego batchmode i free>4G, potem flock (ZASADA batchmode 15.10 21:05).
# Użycie: unity-batch.sh <logfile> <argumenty Unity...>
LOG="$1"; shift
U="${UNITY_BIN:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
LOCK=/workspace/koordynacja/unity-batch.lock
while pgrep -f '^/home/box/Unity/Hub/Editor/[^ ]*/Editor/Unity -batchmode' >/dev/null || [ "$(free -g | awk 'NR==2{print $7}')" -le 4 ]; do
  echo "$(date +%H:%M:%S) czekam: inny Unity albo free<=4G ($(free -g | awk 'NR==2{print $7}')G)" >&2; sleep 20
done
echo "$(date +%H:%M:%S) start Unity (free $(free -g | awk 'NR==2{print $7}')G)" >&2
DISPLAY="${DISPLAY_UNITY:-:3}" flock "$LOCK" "$U" -batchmode -force-glcore -projectPath "$ROOT" -logFile "$LOG" "$@"
rc=$?
echo "$(date +%H:%M:%S) koniec Unity rc=$rc" >&2
exit $rc
