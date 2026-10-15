#!/bin/bash
# Testy walidatora logiki planu bez Unity (te same pliki co EditMode): ok. 1 s.
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
U="${UNITY_DATA:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data}"
NUNIT="$U/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll"
OUT="${SCENELINT_OUT:-/tmp/ember-scenelint}/tests"; mkdir -p "$OUT"
"$U/MonoBleedingEdge/bin/mono" "$U/MonoBleedingEdge/lib/mono/4.5/csc.exe" -nologo -langversion:9 -nowarn:1701,1702 \
  -r:"$U/Managed/Newtonsoft.Json.dll" -r:"$U/MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll" -r:System.Core.dll -r:"$NUNIT" \
  -out:"$OUT/scenelint-tests.exe" "$ROOT"/Assets/Editor/SceneBuild/{PlanCore,AssetRegistry,PlanSceneRules,PlanLogicValidator,PlanJsonEdit}.cs \
  "$ROOT/Assets/Tests/EditMode/SceneBuild/PlanLogicValidatorTests.cs" "$ROOT/Tools/SceneLint/TestRunner.cs" >&2
cp -f "$U/Managed/Newtonsoft.Json.dll" "$NUNIT" "$OUT/"
cd "$ROOT" && exec "$U/MonoBleedingEdge/bin/mono" "$OUT/scenelint-tests.exe"
