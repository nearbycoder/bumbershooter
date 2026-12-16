#!/usr/bin/env bash
# The digit atlas for the Stand's flap counter: 6 x 2 cells, 0-9, comma, blank. White on black, Londrina Solid Black (OFL, see the licence beside the UI fonts).
#   art/flaps.sh path/to/LondrinaSolid-Black.ttf
set -euo pipefail
cd "$(dirname "$0")/.."; FONT="${1:-game/Assets/Resources/Ui/Fonts/LondrinaSolid-Black.ttf}"; OUT=game/Assets/Resources/Textures/flaps.png; T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
n=0; for c in 0 1 2 3 4 5 6 7 8 9 , ""; do
  t=(); [ -n "$c" ] && t=(-fill white -font "$FONT" -pointsize 560 -gravity center -annotate "+0$([ "$c" = , ] && echo -44 || echo +4)" "$c")
  magick -size 340x512 xc:black "${t[@]}" "$T/$(printf %02d $n).png"; n=$((n+1))
done
magick \( "$T"/0[0-5].png +append \) \( "$T"/0[6-9].png "$T"/1?.png +append \) -append -colorspace Gray -resize '1024x512!' "PNG24:$OUT"
