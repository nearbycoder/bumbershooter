#!/usr/bin/env bash
# Runs the Unity 7 editor headless on this project.
#   tools/unity.sh run <Class.Method> [extra args]   run a static editor method
#   tools/unity.sh compile                           import and compile only
#   tools/unity.sh build <linux|windows|mac|web|android|ios|ios-simulator>
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="${BS_PROJECT:-$ROOT/game}"
UNITY="${UNITY:-$HOME/Unity/Hub/Editor/7000.0.0b1/Editor/Unity}"
# Arch ships libxml2.so.16; Unity wants .so.2
[ -d "$HOME/.local/share/ptt-unity-libs" ] && export LD_LIBRARY_PATH="$HOME/.local/share/ptt-unity-libs${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export PATH="$ROOT/tools/shims:$PATH"
mkdir -p "$ROOT/logs"
cmd="${1:-compile}"; shift || true
target=()
case "$cmd" in
  compile) method=BumbershooterEditor.Builder.CompileOnly; log="$ROOT/logs/compile.log" ;;
  run) method="$1"; shift; log="$ROOT/logs/run-${method##*.}.log" ;;
  build)
    plat="$1"; shift; log="$ROOT/logs/build-$plat.log"
    case "$plat" in
      linux) method=BumbershooterEditor.Builder.Linux; target=(-buildTarget Linux64) ;;
      windows) method=BumbershooterEditor.Builder.Windows; target=(-buildTarget Win64) ;;
      mac) method=BumbershooterEditor.Builder.Mac; target=(-buildTarget OSXUniversal) ;;
      web) method=BumbershooterEditor.Builder.Web; target=(-buildTarget WebGL) ;;
      android) method=BumbershooterEditor.Builder.Android; target=(-buildTarget Android) ;;
      ios-simulator) method=BumbershooterEditor.Builder.IosSimulator; target=(-buildTarget iOS) ;;
      ios) method=BumbershooterEditor.Builder.Ios; target=(-buildTarget iOS) ;;
      *) echo "unknown platform $plat"; exit 2 ;;
    esac ;;
  *) echo "unknown command $cmd"; exit 2 ;;
esac
[ -n "${BS_LOG:-}" ] && log="$BS_LOG"
"$UNITY" -batchmode -quit -projectPath "$PROJECT" "${target[@]}" -executeMethod "$method" -logFile "$log" "$@"
code=$?
grep -aE "error CS[0-9]+|Shader error|BuildFailedException|error: |Aborting batchmode|\[Builder\]" "$log" | sort -u | head -40
echo "exit $code  ($log)"
exit $code
