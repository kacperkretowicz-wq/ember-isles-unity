#!/bin/bash
# Jeden Unity naraz; warunki sprawdzane po zdobyciu wspólnej blokady (bez wyścigu między worktree).
# Użycie: unity-batch.sh <logfile> <argumenty Unity...>
set -euo pipefail
LOG="${1:?ścieżka logu Unity}"; shift
U="${UNITY_BIN:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
LOCK=/workspace/koordynacja/unity-batch.lock
exec 9>"$LOCK"
trap 'flock -u 9' EXIT
while true; do
  if ! flock -w 20 9; then
    echo "$(date +%H:%M:%S) czekam na wspólną blokadę Unity" >&2
    continue
  fi
  available=$(free -g | awk 'NR==2{print $7}')
  if ! ps -eo comm= | awk '$1=="Unity" {found=1} END {exit !found}' && [ "$available" -gt 4 ]; then
    break
  fi
  flock -u 9
  echo "$(date +%H:%M:%S) czekam: inny Unity albo free<=4G (${available}G)" >&2
  sleep 20
done
echo "$(date +%H:%M:%S) start Unity (free ${available}G)" >&2
set +e
DISPLAY="${DISPLAY_UNITY:-:3}" "$U" -batchmode -force-glcore -projectPath "$ROOT" -logFile "$LOG" "$@" 9>&-
rc=$?
echo "$(date +%H:%M:%S) koniec Unity rc=$rc" >&2
exit "$rc"
