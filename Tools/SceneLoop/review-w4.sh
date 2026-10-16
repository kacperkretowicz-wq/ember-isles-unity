#!/bin/bash
# Finish the W4 acceptance in an environment with a working licensed Unity/X server.
# Every Unity invocation stays inside review-batch.sh and its shared flock/RAM guard.
set -euo pipefail
review_root=$(cd "$(dirname "$0")/../.." && pwd)
review_out=${1:-/workspace/koordynacja/review/w4-assets/w1/odbior}
cd "$review_root"
if [ -e "$review_out" ]; then
  echo "Katalog dowodów już istnieje; podaj nowy katalog, aby zachować poprzednie wyniki." >&2
  exit 2
fi
mkdir -p "$review_out"
review_out=$(cd "$review_out" && pwd)
Tools/SceneLint/build.sh Tools/SceneLoop/Composition/w1-r6.plan.json Tools/SceneLoop/Composition/w1-r6.registry.json --json="$review_out/PlanLogicValidator.json" > "$review_out/plan-logic.log"
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/lint-w1-r4.py "$review_out" --plan Tools/SceneLoop/Composition/w1-r6.plan.json --registry Tools/SceneLoop/Composition/w1-r6.registry.json --roadside > "$review_out/scene-logic-lint.log"
UPM_CACHE_ROOT=${UPM_CACHE_ROOT:-/tmp/w1-r4-upm} LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box Tools/SceneLoop/review-batch.sh "$review_out/editmode.log" -job-worker-count 1 -runTests -testPlatform EditMode -testResults "$review_out/editmode.xml"
UPM_CACHE_ROOT=${UPM_CACHE_ROOT:-/tmp/w1-r4-upm} LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box Tools/SceneLoop/review-batch.sh "$review_out/render.log" -job-worker-count 1 -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Out "$review_out/final"
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/raport.py "$review_out/final" --makieta Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png
python3 - "$review_out" <<'PY'
import json,sys,xml.etree.ElementTree as ET
from pathlib import Path
out=Path(sys.argv[1])
tests=ET.parse(out/'editmode.xml').getroot()
assert tests.attrib.get('result')=='Passed',tests.attrib
assert int(tests.attrib.get('failed','0'))==0,tests.attrib
render=json.loads((out/'final/renderchek.json').read_text())
assert render['pass'] and render['fail']==0,render['fail']
visibility=json.loads((out/'final/stragan-widocznosc.json').read_text())
assert visibility['inFrame'] and visibility['obscuredPixels']==0 and visibility['opaquePixels']>10000,visibility
print('W4: EditMode i render 0 FAIL; cały stragan widoczny. Otwórz PNG do odbioru wizualnego.')
PY
