#!/usr/bin/env bash
# Lets the Pilot play whole games without a window and says how long each place took, how long it waited and what for. Build first: tools/unity.sh build linux
#   tools/pilot.sh OUTDIR ".4 .6 .95" [-bs-speed 8] [-bs-quality 0] [-bs-from 3] [-bs-lazy 3]      more: game/Assets/Scripts/Dev/Pilot.cs
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; OUT="$(mkdir -p "$1" && cd "$1" && pwd)"; SKILLS="${2:-.6}"; shift; shift || true
BIN="${BS_BUILDS:-$ROOT/Builds}/Linux/Bumbershooter.x86_64"; CFG="$(mktemp -d)"; trap 'rm -rf "$CFG"' EXIT
for s in $SKILLS; do
  rm -rf "${CFG:?}"/*; env -u DISPLAY -u WAYLAND_DISPLAY XDG_CONFIG_HOME="$CFG" SDL_VIDEODRIVER=offscreen SDL_AUDIODRIVER=dummy timeout "${BS_TIMEOUT:-1800}" "$BIN" -batchmode -force-vulkan -screen-width 960 -screen-height 540 \
    -logFile "$OUT/$s.txt" -bs-pilot "$s" "$@" -bs-speed 60 -bs-quality 1 -bs-blind >/dev/null 2>&1
  echo "== skill $s"; grep -aE "\[Pilot\].*(----|first purchase|waited|done)" "$OUT/$s.txt"; grep -aE "Shader error|Exception" "$OUT/$s.txt" | sort | uniq -c
done
