#!/usr/bin/env bash
# Films and cuts the trailer from a Linux build (tools/unity.sh build linux), about 60 s at 1920x1080, 60 frames a second, with sound.
#   tools/trailer.sh [OUT.mp4]            default dist/Bumbershooter-Trailer.mp4, the name the release and the website expect
#   BS_DRAFT=1 tools/trailer.sh ...       half size, half the frames, a few minutes quicker
# The takes are written in tools/trailer.shots, the edit (cuts on the bars of the game's own music, words, logo) in tools/trailer.py.
# Needs ffmpeg, rsvg-convert and the project's .venv (numpy, scipy, pillow).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; OUT="${1:-$ROOT/dist/Bumbershooter-Trailer.mp4}"; TAKES="$ROOT/Captures/trailer"
rm -rf "${ROOT:?}/Captures/trailer"; mkdir -p "$TAKES"; cp "$ROOT/tools/trailer.shots" "$TAKES/takes.txt"
if [ -n "${BS_DRAFT:-}" ]; then sed -i 's/,60;do=Dev.TrailerDev.Cut/,30;do=Dev.TrailerDev.Cut/; s/^quality=2$/quality=2;res=960x540/' "$TAKES/takes.txt"; fi
films() { find "$TAKES" -name '*.mp4' | wc -l; }; want="$(grep -vc '^#' <(grep 'film=' "$TAKES/takes.txt"))"
for _ in 1 2 3; do                                           # the offscreen player falls over now and then
  BS_TIMEOUT=3000 "$ROOT/tools/shot.sh" "$TAKES" "@$TAKES/takes.txt" | grep -vE ' film | sound ' || true
  if grep -q '\[Capture\] done' "$TAKES/log.txt" && [ "$(films)" -eq "$want" ]; then break; fi; echo "take it again: $(films) of $want"
done
[ "$(films)" -eq "$want" ]
"$ROOT/.venv/bin/python" "$ROOT/tools/trailer.py" "$TAKES" "$OUT"; ls -lh "$OUT"
