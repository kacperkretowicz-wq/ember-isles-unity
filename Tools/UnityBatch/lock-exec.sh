#!/bin/bash
# Zamiennik `flock -E 74 -w 20 LOCK cmd...` odporny na zagnieżdżenie (nr 16 LockDoctor):
#   Tools/UnityBatch/lock-exec.sh -w 20 -E 74 -- bash -c '...'
exec python3 "$(dirname "$(readlink -f "$0")")/lock_doctor.py" exec "$@"
