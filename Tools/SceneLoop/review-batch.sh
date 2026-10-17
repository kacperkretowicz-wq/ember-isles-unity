#!/bin/bash
# The memory/process check and Unity run share one flock. No live Editor interaction.
set -euo pipefail
review_log=${1:?log}; shift
review_root=$(cd "$(dirname "$0")/../.." && pwd)
review_unity=${UNITY_BIN:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Unity}
while true; do
  set +e
  HOME=/home/box DISPLAY=:3 flock -E 74 -w 20 /workspace/koordynacja/unity-batch.lock bash -c '
    free -g
    review_available=$(free -g | awk "NR==2{print \$7}")
    if [ "$review_available" -le 4 ] || ps -eo comm= | awk '\''$1=="Unity" {found=1} END {exit !found}'\''; then
      echo "RAM<=4 GB available or Unity already active; waiting" >&2
      exit 73
    fi
    review_bin=$1; review_project=$2; review_log_path=$3; shift 3
    exec "$review_bin" -batchmode -force-glcore -projectPath "$review_project" -logFile "$review_log_path" "$@"
  ' review-batch "$review_unity" "$review_root" "$review_log" "$@"
  review_rc=$?
  set -e
  if [ "$review_rc" -ne 73 ] && [ "$review_rc" -ne 74 ]; then exit "$review_rc"; fi
  sleep 240
done
