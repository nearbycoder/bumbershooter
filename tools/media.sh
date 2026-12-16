#!/usr/bin/env bash
# Every picture and film of the website and the README, from a Linux build (tools/unity.sh build linux). About ten minutes.
#   tools/media.sh                  takes the photographs, then makes site/img, site/media and the README's picture
#   BS_KEEP=1 tools/media.sh        only makes the files again, from the photographs of the last time (Captures/media)
# What is photographed is written in tools/media.shots, what becomes of it in tools/media.py. The trailer has its own script, tools/trailer.sh.
# Needs ffmpeg, rsvg-convert and the project's .venv (numpy, scipy, pillow).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; RAW="$ROOT/Captures/media"
cutouts() {                                                  # Booth:file,what,index,pitch,yaw,roll,half,up,... (Dev/TrailerDev.cs)
  echo 'new;place=0;wait=.5;ui=0'
  big() { if [ "$1" = 8 ]; then echo "$3"; else echo "$2"; fi; }          # the jellyfish has legs
  booth() { echo "do=Dev.TrailerDev.Booth:$1"; }
  for k in {0..13}; do booth "kind-$k,brolly,$k,-14,24,-13,$(big $k 1.3 1.6),$(big $k -.26 -.5),0"; done
  for k in {0..12}; do for f in 0 .4 .75 1; do booth "toy-$k-$f,brolly,$k,-16,24,0,$(big $k 1.3 1.6),$(big $k -.1 -.35),$f"; done; done
  for k in {0..11}; do booth "frog-$k,frog,$k,0,155,0,.5,.36,0,1,0,0,0,0"; done
  booth sit,frog,0,0,125,0,1,.4,0,1,0,0,0,0;         booth crouch,frog,0,6,118,0,1,.4,0,.72,0,0,0,0;       booth smile,frog,0,-4,150,0,1,.4,0,1.04,0,.25,1,0
  booth leap,frog,0,38,100,0,1,.4,1,1.12,-1,.2,0,0;   booth fall,frog,0,78,100,0,1,.4,.8,1.05,-1,.5,0,0;    booth gulp,frog,0,-12,105,0,1,.4,0,1.06,0,1,0,0
  for k in {0..5}; do booth "boot-$k,boot,$k,0,100,0,.25,0"; done
  booth wellington,wellington,0,0,90,0,.62,0;          booth stand,stand,0,0,180,0,1.45,1.3;                  booth lilypad,lilypad,0,-14,30,0,.7,0
  for k in {0..3}; do booth "button-$k,button_$k,$k,-70,0,0,.16,0"; done
}
if [ -z "${BS_KEEP:-}" ]; then
  rm -rf "${ROOT:?}/Captures/media"; mkdir -p "$RAW"; { cat "$ROOT/tools/media.shots"; cutouts; } > "$RAW/shots.txt"
  for _ in 1 2 3; do                                         # the offscreen player falls over now and then
    BS_TIMEOUT=3000 "$ROOT/tools/shot.sh" "$RAW" "@$RAW/shots.txt" | grep -vE ' film | sound | shot ' || true
    if grep -q '\[Capture\] done' "$RAW/log.txt"; then break; fi; echo "once more"
  done
  grep -q '\[Capture\] done' "$RAW/log.txt"
fi
"$ROOT/.venv/bin/python" "$ROOT/tools/media.py" "$RAW"
