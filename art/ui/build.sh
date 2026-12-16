#!/usr/bin/env bash
# Draws all interface art into game/Assets/Resources/Ui (needs rsvg-convert and uv).
#   art/ui/build.sh            everything          art/ui/build.sh icon_ card_     only these, into Captures/ui-art for a look
set -euo pipefail
cd "$(dirname "$0")"
PYTHONDONTWRITEBYTECODE=1 uv run -q --no-project --with numpy --with pillow --with fonttools python draw.py "$@"
