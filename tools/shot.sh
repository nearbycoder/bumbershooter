#!/usr/bin/env bash
# Photographs or films staged moments on the real GPU with no window. Build first: tools/unity.sh build linux
#   tools/shot.sh OUTDIR "place=0;wait=5;shot=marsh"      commands: see game/Assets/Scripts/Dev/Capture.cs
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; OUT="$(mkdir -p "$1" && cd "$1" && pwd)"; SCRIPT="$2"; shift 2
BIN="${BS_BUILDS:-$ROOT/Builds}/Linux/Bumbershooter.x86_64"
CFG="$(mktemp -d)"; trap 'rm -rf "$CFG"' EXIT
env -u DISPLAY -u WAYLAND_DISPLAY XDG_CONFIG_HOME="$CFG" SDL_VIDEODRIVER=offscreen SDL_AUDIODRIVER=dummy timeout "${BS_TIMEOUT:-900}" \
  "$BIN" -batchmode -force-vulkan -screen-width 1920 -screen-height 1080 -logFile "$OUT/log.txt" -bs-shots "$OUT" -bs-script "$SCRIPT" "$@" >/dev/null 2>&1
grep -aE "\[Capture\]|Exception|Shader .* not|error" "$OUT/log.txt" | sort | uniq -c | sort -rn | head -30
