#!/usr/bin/env bash
# Packs finished players (tools/unity.sh build ...) into the files of a release.
#   tools/package.sh [BUILDS] [OUT]
# Linux, Windows, Android and Web come out ready. The Mac app and the iOS Xcode projects come out as raw-*.tar.gz:
# .github/workflows/release.yml finishes those on a Mac (signing, .dmg, .ipa, simulator app) and makes the AppImage.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; IN="${1:-$ROOT/Builds}"; OUT="${2:-$ROOT/dist}"; N=Bumbershooter
mkdir -p "$OUT"; W="$(mktemp -d)"; trap 'rm -rf "${W:?}"' EXIT
mkdir -p "$W"/{linux,windows,web}
skip=(--exclude '*BackUpThisFolder*' --exclude '*DoNotShip*' --exclude '*_BurstDebugInformation*' --exclude '*.pdb')

# Deterministic zip with file modes; this box has no zip binary.
zip_dir() { python3 - "$1" "$2" <<'PY'
import os, sys, zipfile
src, out = sys.argv[1:]; base = os.path.dirname(os.path.abspath(src))
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for d, dirs, files in os.walk(src):
        dirs.sort()
        for f in sorted(files): z.write(os.path.join(d, f), os.path.relpath(os.path.join(d, f), base))
PY
}

if [ -d "$IN/Linux" ]; then
  rsync -a "${skip[@]}" "$IN/Linux/" "$W/linux/$N/"; chmod +x "$W/linux/$N/$N.x86_64"; cp "$ROOT/tools/linux-readme.txt" "$W/linux/$N/README.txt"
  tar --owner=0 --group=0 --numeric-owner -C "$W/linux" -czf "$OUT/$N-Linux.tar.gz" "$N"
fi
if [ -d "$IN/Windows" ]; then rsync -a "${skip[@]}" "$IN/Windows/" "$W/windows/$N/"; zip_dir "$W/windows/$N" "$OUT/$N-Windows.zip"; fi
if [ -f "$IN/Android/$N.apk" ]; then
  # Every update has to carry the key of the first release, or phones refuse it. It lives outside the repository: KEYS/android.jks and its password in KEYS/android.pass.
  install -m 644 "$IN/Android/$N.apk" "$OUT/$N-Android.apk"; KEYS="${BS_KEYS:-$HOME/.config/bumbershooter}"; A="$(dirname "${UNITY:-$HOME/Unity/Hub/Editor/7000.0.0b1/Editor/Unity}")/Data/PlaybackEngines/AndroidPlayer"
  if [ -f "$KEYS/android.jks" ]; then
    SIGN="$(ls "$A"/SDK/build-tools/*/apksigner | sort -V | tail -1)"; PATH="$A/OpenJDK/bin:$PATH" "$SIGN" sign --ks "$KEYS/android.jks" --ks-pass "file:$KEYS/android.pass" "$OUT/$N-Android.apk"; rm -f "$OUT/$N-Android.apk.idsig"
  else echo "WARNING: no $KEYS/android.jks, so the APK carries the debug key of this computer"; fi
fi
if [ -d "$IN/Web" ]; then rsync -a "${skip[@]}" "$IN/Web/" "$W/web/$N-Web/"; zip_dir "$W/web/$N-Web" "$OUT/$N-Web.zip"; fi
if [ -d "$IN/Mac/$N.app" ]; then tar "${skip[@]}" -C "$IN/Mac" -czf "$OUT/raw-mac.tar.gz" "$N.app"; fi
if [ -d "$IN/iOS" ]; then tar "${skip[@]}" -C "$IN" -czf "$OUT/raw-ios.tar.gz" iOS; fi
if [ -d "$IN/iOS-Simulator" ]; then tar "${skip[@]}" -C "$IN" -czf "$OUT/raw-ios-simulator.tar.gz" iOS-Simulator; fi
ls -lh "$OUT" | awk 'NR > 1 { print $5, $9 }'
