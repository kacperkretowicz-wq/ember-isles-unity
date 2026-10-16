#!/usr/bin/env bash
set -euo pipefail
w2_tool_dir=$(cd -- "$(dirname -- "$0")" && pwd)
w2_dotnet=${ONBOARDING_DOTNET:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data/DotNetSdk/dotnet}
w2_editor_data=${UNITY_EDITOR_DATA:-/home/box/Unity/Hub/Editor/6000.6.5f1/Editor/Data}
w2_nunit=${ONBOARDING_NUNIT_FRAMEWORK:-$w2_editor_data/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll}
w2_output=${W2_RESULTS_DIR:-$w2_tool_dir/Results}
[[ -x "$w2_dotnet" && -f "$w2_nunit" ]] || { echo 'Brak lokalnego SDK lub NUnit. Niczego nie instalujemy.' >&2; exit 2; }
mkdir -p "$w2_output"
export DOTNET_CLI_HOME=${DOTNET_CLI_HOME:-/tmp/ember-w2-dotnet-home}
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
"$w2_dotnet" test "$w2_tool_dir/W2UnlocksSim.csproj" -m:1 -nodeReuse:false -p:UseSharedCompilation=false "-p:NUnitFrameworkPath=$w2_nunit" \
  "-p:W2DotnetHost=$w2_dotnet" "-p:W2ResultsDirectory=$w2_output" --verbosity minimal 2>&1 | tee "$w2_output/dotnet-test.log"
"$w2_dotnet" "$w2_tool_dir/bin/Debug/net8.0/W2UnlocksSim.dll" --simulate "$w2_output" 2>&1 | tee "$w2_output/simulator.log"
