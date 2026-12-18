#!/bin/sh
# The Phantom, start to finish (Git Bash, a few seconds):
#   sh build.sh <work folder>
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK"
step ../SpeciesTools/our_body.py
step tail.py                         # the tail and its wisps, and what of our body goes
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
