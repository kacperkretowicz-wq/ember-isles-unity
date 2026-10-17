#!/bin/bash
# Testy czystych reguł bez uruchamiania Unity i bez pobierania pakietów.
# Nie obejmują testów pod #if UNITY_5_3_OR_NEWER (m.in. parity, scena, zapis Unity).
set -euo pipefail
SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
R=$(cd -- "$SCRIPT_DIR/../.." && pwd)
O=${TEMPO_OFFLINE_OUT:-/tmp/ogrodek-tempo-offline}
D=${UNITY_DOTNET_SDK:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data/DotNetSdk}
refs=("$D"/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0)
REF=${refs[${#refs[@]}-1]}
sdks=("$D"/sdk/8.*/Roslyn/bincore/csc.dll)
CSC=${sdks[${#sdks[@]}-1]}
NUNIT=$(rg --files "$R/Library/PackageCache" -g nunit.framework.dll | rg '/net472/unity-custom/nunit.framework.dll$' | head -1 || true)
if [[ ! -x "$D/dotnet" || ! -f "$CSC" || ! -f "$NUNIT" ]]; then
  echo "Brak lokalnego .NET 8 z Unity lub NUnit w Library/PackageCache; nic nie instalowano." >&2
  exit 2
fi
mkdir -p "$O/gen"
S="$R/Assets/Scripts"
{
  echo "using System; using System.Collections.Generic;"
  # klasy danych z plików, które są MonoBehaviour (bez nich nie da się zbudować zapisu)
  rg '^\[Serializable\] public class (PlantRule|RuleCollection|GardenPlantState|UnityGardenSave) ' "$S/NativeGarden.cs"
  rg --no-filename "class GardenStock" "$S/GardenSpeciesCatalog.cs"
  awk '/^\[Serializable\]/{p=1} /^public sealed class GardenStory : MonoBehaviour/{p=0} p' "$S/GardenStory.cs" | sed '/^\/\/\//d'
  awk '/^\[Serializable\]/{p=1} /^\/\/\/ <summary>/{p=0} p' "$S/GardenNeighborOrders.cs"
  awk '/^\[Serializable\]/{p=1} /^\/\/\/ <summary>/{p=0} p' "$S/GardenBouquets.cs"
} > "$O/gen/GameData.cs"
sources=(GardenEconomyModel GardenMapUnlocks GardenDecor GardenDecorLayout GardenNeighborOrderRules GardenProgressionRules GardenProgressionSourceData GardenCultivationRules GardenCultivationClock GardenCropInventory GardenActionCommit GardenStall GardenStallDemand GardenTutorial GardenFirstDay EmberGardenRng GardenBouquetFlowerCatalog)
files=(); for name in "${sources[@]}"; do files+=("$S/$name.cs"); done
references=(); for file in "$REF"/*.dll; do references+=("-r:$file"); done
"$D/dotnet" "$CSC" -nologo -nowarn:CS0649,CS0414,CS0169,CS8632 -langversion:latest -nostdlib -noconfig -debug:portable \
  "${references[@]}" "-r:$NUNIT" "-out:$O/core.dll" -main:Runner \
  "$O/gen/GameData.cs" "${files[@]}" "$R"/Assets/Tests/EditMode/Core/*.cs "$SCRIPT_DIR/Runner.cs"
cp -f -- "$NUNIT" "$O/"
cat > "$O/core.runtimeconfig.json" <<'J'
{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.21"}}}
J
cd -- "$O"
OGRODEK_SIM_OUT=${OGRODEK_SIM_OUT:-$O/sim} OGRODEK_ROOT=$R "$D/dotnet" exec --runtimeconfig core.runtimeconfig.json core.dll "$@"
