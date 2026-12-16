#!/usr/bin/env bash
# Plays the economy headless and prints the pacing. Needs no Unity project, only the SDK that ships with the editor.
cd "$(dirname "$0")/econsim"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
DOTNET="${DOTNET:-$HOME/Unity/Hub/Editor/7000.0.0b1/Editor/Data/DotNetSdk/dotnet}"
OUT="${TMPDIR:-/tmp}/bumbershooter-econsim"
"$DOTNET" build -v q -c Release -o "$OUT" econsim.csproj 2>&1 | grep -E "error|Warn.*error" ; "$DOTNET" "$OUT/econsim.dll" "$@"
