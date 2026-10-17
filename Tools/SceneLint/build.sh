#!/bin/bash
# Kompiluje walidator planu (ten sam kod C# co w Unity) do /tmp i uruchamia go bez Unity.
# Użycie: Tools/SceneLint/build.sh [argumenty dla scenelint]
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
U="${UNITY_DATA:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data}"
OUT="${SCENELINT_OUT:-/tmp/ember-scenelint}"
mkdir -p "$OUT"
SRC=("$ROOT/Assets/Editor/SceneBuild/PlanCore.cs" "$ROOT/Assets/Editor/SceneBuild/AssetRegistry.cs" "$ROOT/Assets/Editor/SceneBuild/PlanSceneRules.cs" "$ROOT/Tools/SceneLint/Program.cs")
[ -f "$ROOT/Assets/Editor/SceneBuild/PlanLogicValidator.cs" ] && SRC+=("$ROOT/Assets/Editor/SceneBuild/PlanLogicValidator.cs")
"$U/MonoBleedingEdge/bin/mono" "$U/MonoBleedingEdge/lib/mono/4.5/csc.exe" -nologo -langversion:9 -nowarn:1701,1702 \
  -r:"$U/Managed/Newtonsoft.Json.dll" -r:"$U/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll" -r:System.Core.dll \
  -out:"$OUT/scenelint.exe" "${SRC[@]}" >&2
cp -f "$U/Managed/Newtonsoft.Json.dll" "$OUT/"
cd "$ROOT" && exec "$U/MonoBleedingEdge/bin/mono" "$OUT/scenelint.exe" "$@"
