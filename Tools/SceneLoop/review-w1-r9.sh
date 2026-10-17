#!/bin/bash
# Full acceptance, without interacting with a live Editor or reading credentials.
set -euo pipefail
review_root=$(cd "$(dirname "$0")/../.." && pwd)
review_offline=false
if [ "${1:-}" = "--offline" ]; then review_offline=true; shift; fi
review_out=${1:-/workspace/koordynacja/review/w1-r7/odbior/r9}
cd "$review_root"
if [ -e "$review_out" ]; then
  echo "Katalog dowodów istnieje. Podaj nowy katalog, aby zachować poprzedni odbiór." >&2
  exit 2
fi
mkdir -p "$review_out"
review_out=$(cd "$review_out" && pwd)
review_plan=Tools/SceneLoop/Composition/w1-r9.plan.json
review_registry=Tools/SceneLoop/Composition/w1-r9.registry.json
Tools/SceneLint/build.sh "$review_plan" "$review_registry" --json="$review_out/PlanLogicValidator.json" > "$review_out/plan-logic.log"
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/lint-w1-r4.py "$review_out" --plan "$review_plan" --registry "$review_registry" --roadside > "$review_out/scene-logic-lint.log"
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/grounding-r8.py --out "$review_out" --plan "$review_plan" --registry "$review_registry" > "$review_out/grounding.log"
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s Tools/SceneLoop -p 'test*.py' -v > "$review_out/placement-tests.log" 2>&1
if [ "$review_offline" = true ]; then
  PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/verify-r8-managed.py --meadow --out "$review_out/compile" > "$review_out/managed.log"
  echo "W1-r9: offline checks only; Unity/EditMode/render not started."
  exit 0
fi
export UPM_CACHE_ROOT=${UPM_CACHE_ROOT:-/tmp/w1-r4-upm}
export LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2
Tools/SceneLoop/review-batch.sh "$review_out/editmode.log" -job-worker-count 1 -runTests -testPlatform EditMode -testResults "$review_out/editmode.xml"
Tools/SceneLoop/review-batch.sh "$review_out/render.log" -job-worker-count 1 -executeMethod Ember.SceneBuild.W1LoopRunner.Run -w1Plan "$review_plan" -w1Registry "$review_registry" -w1Out "$review_out/final"
PYTHONDONTWRITEBYTECODE=1 python3 Tools/SceneLoop/raport.py "$review_out/final" --makieta Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png
python3 - "$review_out" <<'PY'
import json,sys,xml.etree.ElementTree as ET
from pathlib import Path
out=Path(sys.argv[1])
tests=ET.parse(out/'editmode.xml').getroot()
assert tests.attrib.get('result','').split(':')[0] in ('Passed','Skipped') and int(tests.attrib.get('passed','0'))>0,tests.attrib  # pominięte/Ignored nie łamią odbioru; Failed nadal tak
assert int(tests.attrib.get('failed','0'))==0,tests.attrib
report=json.loads((out/'final/renderchek.json').read_text())
assert report['pass'] and report['fail']==0,report['fail']
visible=json.loads((out/'final/stragan-widocznosc.json').read_text())
assert visible['inFrame'] and visible['obscuredPixels']==0 and visible['opaquePixels']>10000,visible
beds=[c for c in report['kontrole'] if c['rule']=='kadr' and c['id'] in ['A01','A02','A03','A04','A05','A06']]
assert len(beds)==6 and all(c['pass'] for c in beds),beds
print('W1-r9: plan, 10 etapów lint, EditMode i renderchek 0 FAIL. Otwórz PNG i wykonaj odbiór wizualny.')
PY
