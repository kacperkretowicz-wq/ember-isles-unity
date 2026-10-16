#!/usr/bin/env bash
set -euo pipefail

onboarding_tool_dir=$(cd -- "$(dirname -- "$0")" && pwd)
onboarding_dotnet=${ONBOARDING_DOTNET:-$(command -v dotnet || true)}
onboarding_editor_data=${UNITY_EDITOR_DATA:-}
if [[ -z "$onboarding_dotnet" ]]; then
    for onboarding_candidate in /home/box/Unity/Hub/Editor/*/Editor/Data/DotNetSdk/dotnet; do
        if [[ -x "$onboarding_candidate" ]]; then
            onboarding_dotnet=$onboarding_candidate
            onboarding_editor_data=$(dirname -- "$(dirname -- "$onboarding_candidate")")
        fi
    done
fi
if [[ -z "$onboarding_dotnet" ]]; then
    echo 'Brak lokalnego SDK .NET 8. Wskaż ONBOARDING_DOTNET; skrypt niczego nie instaluje.' >&2
    exit 2
fi
onboarding_nunit=${ONBOARDING_NUNIT_FRAMEWORK:-${onboarding_editor_data}/Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net472/unity-custom/nunit.framework.dll}
if [[ ! -f "$onboarding_nunit" ]]; then
    echo 'Wskaż lokalny nunit.framework.dll przez ONBOARDING_NUNIT_FRAMEWORK albo UNITY_EDITOR_DATA.' >&2
    exit 2
fi
onboarding_output=${ONBOARDING_RESULTS_DIR:-$onboarding_tool_dir/Results}
mkdir -p "$onboarding_output"
export DOTNET_CLI_HOME=${DOTNET_CLI_HOME:-${TMPDIR:-/tmp}/ember-onboarding-dotnet-home}
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false

"$onboarding_dotnet" test "$onboarding_tool_dir/OnboardingSim.csproj" \
    "-p:NUnitFrameworkPath=$onboarding_nunit" \
    "-p:OnboardingDotnetHost=$onboarding_dotnet" \
    "-p:OnboardingResultsDirectory=$onboarding_output" --verbosity minimal \
    2>&1 | tee "$onboarding_output/dotnet-test.log"
"$onboarding_dotnet" "$onboarding_tool_dir/bin/Debug/net8.0/OnboardingSim.dll" \
    --simulate "$onboarding_output" 2>&1 | tee "$onboarding_output/simulator.log"
