#!/usr/bin/env bash
# Draws the app icon and cuts it for Unity (game/Assets/Settings/Icons) and the website (site/img), then the link card.
#   build.sh [picture.png]   a new 2:1 capture for the card, see card.py. Needs rsvg-convert and uv.
set -euo pipefail
export PYTHONDONTWRITEBYTECODE=1; view="${1:+$(realpath "$1")}"; cd "$(dirname "$0")"
run() { uv run -q --no-project --with numpy --with pillow --with fonttools python "$@"; }
run icon.py
run card.py ${view:+"$view"}
