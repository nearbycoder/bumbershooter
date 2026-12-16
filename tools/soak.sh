#!/usr/bin/env bash
# Tries to break the built player and says how it went. Build first: tools/unity.sh build linux
#   tools/soak.sh OUTDIR [-bs-only quit,cat] [-bs-hours 2]      what there is to try: game/Assets/Scripts/Dev/SoakDev.cs
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; OUT="$(mkdir -p "$1/save" && cd "$1" && pwd)"; shift
BIN="${BS_BUILDS:-$ROOT/Builds}/Linux/Bumbershooter.x86_64"; CFG="$(mktemp -d)"; trap 'rm -rf "$CFG"' EXIT
play() { env -u DISPLAY -u WAYLAND_DISPLAY XDG_CONFIG_HOME="$CFG" SDL_VIDEODRIVER=offscreen SDL_AUDIODRIVER=dummy timeout "${BS_TIMEOUT:-5400}" "$BIN" -batchmode -force-vulkan -screen-width 960 -screen-height 540 -logFile "$1" -bs-soak "$OUT/save" "${@:2}" >/dev/null 2>&1; }
play "$OUT/log.txt" "$@"; play "$OUT/back.txt" -bs-back
grep -ahE "^\[Soak\]" "$OUT/log.txt" "$OUT/back.txt"; grep -ahE "Shader error|Shader .* not supported" "$OUT/log.txt" | sort | uniq -c
! grep -aqE "\[Soak\] (BAD|FAIL)" "$OUT/log.txt" "$OUT/back.txt" && grep -aq "\[Soak\] done" "$OUT/log.txt"
