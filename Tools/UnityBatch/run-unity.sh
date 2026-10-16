#!/bin/bash
# Cienka nakładka: ./Tools/UnityBatch/run-unity.sh editmode --assembly-names X
exec python3 "$(dirname "$(readlink -f "$0")")/unity_batch.py" "$@"
