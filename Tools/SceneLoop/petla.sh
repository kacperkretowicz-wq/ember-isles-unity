#!/bin/bash
# Pętla W1: plan → walidator (bez Unity) → PlanSceneBuilder + render 1080×2340 (batchmode) → RenderCheck
# → lista błędów po polsku z miejscem na obrazie → poprawka → maks. 3 obroty.
# Automatycznie poprawia tylko to, co wolno bez zmiany planu (alfa cienia 0,12–0,28, margines kadru).
# Błędy planu/assetu zatrzymują pętlę z listą do poprawki przez model (plan/rejestr), potem uruchom ponownie.
#
# Użycie: Tools/SceneLoop/petla.sh <katalog_wyników> [ostatni_obrót=3] [pierwszy_obrót=1]
set -u
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${1:?katalog wyników}"; MAX="${2:-3}"; FIRST="${3:-1}"
if [[ ! "$MAX" =~ ^[1-3]$ || ! "$FIRST" =~ ^[1-3]$ ]] || [ "$FIRST" -gt "$MAX" ]; then
  echo "Dozwolone obroty: 1–3, pierwszy <= ostatni." >&2
  exit 5
fi
PLAN="${W1_PLAN:-Docs/Plan/PlanSceny/ogrod.plan.json}"; REG="${W1_REJESTR:-Docs/Plan/PlanSceny/assety.json}"
MAKIETA="${W1_MAKIETA:-$ROOT/Docs/Plan/Architektura_mapy_v3/makieta-v3-start.png}"
mkdir -p "$OUT"; cd "$ROOT"
prev=""
if [ "$FIRST" -gt 1 ] && [ -f "$OUT/obrot-$((FIRST-1))/poprawki.json" ]; then
  prev="$OUT/obrot-$((FIRST-1))/poprawki.json"
fi
for i in $(seq "$FIRST" "$MAX"); do
  IT="$OUT/obrot-$i"
  if [ -e "$IT" ]; then
    echo "STOP: $IT już istnieje; zachowuję dowody. Wskaż kolejny numer obrotu." >&2
    exit 5
  fi
  mkdir -p "$IT"
  echo "== obrót $i: walidator planu (bez Unity)"
  if ! Tools/SceneLint/build.sh "$PLAN" "$REG" --json="$IT/walidator.json" > "$IT/walidator.txt" 2>&1; then
    cat "$IT/walidator.txt"; echo "STOP: plan ma FAIL logiki — popraw plan/rejestr i uruchom ponownie (render nie ma sensu)."; exit 1
  fi
  echo "== obrót $i: Unity batchmode (build + render + RenderCheck)"
  FIX=(); [ -n "$prev" ] && FIX=(-w1Fixes "$prev")
  Tools/SceneLoop/unity-batch.sh "$IT/unity.log" -executeMethod Ember.SceneBuild.W1LoopRunner.Run \
    -w1Out "$IT" -w1Plan "$PLAN" -w1Registry "$REG" "${FIX[@]}"
  rc=$?
  if [ $rc -ne 0 ] || [ ! -f "$IT/renderchek.json" ]; then
    echo "STOP: Unity rc=$rc, brak renderchek.json — zobacz $IT/unity.log"; grep -n "error\|Exception" "$IT/unity.log" | head -20; exit 2
  fi
  args=("$IT"); [ -f "$MAKIETA" ] && args+=(--makieta "$MAKIETA"); [ -n "$prev" ] && args+=(--poprzednie "$prev")
  if python3 "$ROOT/Tools/SceneLoop/raport.py" "${args[@]}"; then
    echo "== obrót $i: 0 FAIL — wynik do oceny: $IT"; echo "$IT" > "$OUT/WYNIK"; exit 0
  fi
  if ! python3 -c 'import json,sys; sys.exit(0 if json.load(open(sys.argv[1]))["zastosowane"] else 1)' "$IT/poprawki.json"; then
    echo "STOP po obrocie $i: zostały błędy, których pętla nie poprawia sama (plan/asset) — lista: $IT/bledy.txt"; echo "$IT" > "$OUT/WYNIK"; exit 3
  fi
  prev="$IT/poprawki.json"
done
echo "Wyczerpane $MAX obroty — lista błędów: $IT/bledy.txt"; echo "$IT" > "$OUT/WYNIK"; exit 4
