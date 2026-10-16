#!/bin/bash
# Przegląd kandydatów straganu na 6 seedach (Docs/Tests/SYMULACJA_STRAGAN.md §6), bez Unity.
# Kopiuje Assets/Scripts, Assets/Tests i Tools/Tempo do katalogu tymczasowego, dokłada Tools/Tempo/sweep/*.cs
# i uruchamia run-offline.sh z filtrem. Repozytorium zostaje bez zmian. Wynik: linia na kandydata na standardowym wyjściu.
set -euo pipefail
SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
R=$(cd -- "$SCRIPT_DIR/../.." && pwd)
T=$(mktemp -d)
mkdir -p "$T/Assets" "$T/Tools"
cp -r "$R/Assets/Scripts" "$R/Assets/Tests" "$R/Assets/Data" "$T/Assets/"
cp -r "$R/Tools/Tempo" "$T/Tools/"
cp "$R"/Tools/Tempo/sweep/*.cs "$T/Assets/Tests/EditMode/Core/"
ln -s "$R/Library" "$T/Library"
TEMPO_OFFLINE_OUT="$T/out" OGRODEK_SIM_OUT="$T/sim" bash "$T/Tools/Tempo/run-offline.sh" StallSeedSweepTests
rm -rf -- "$T"
