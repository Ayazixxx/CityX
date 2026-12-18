#!/bin/sh
# The Beast, start to finish (Git Bash, a minute or two):
#   sh build.sh <work folder>
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK"
step ../SpeciesTools/our_body.py
step ../SpeciesTools/plain.py
step ../SpeciesTools/raster.py       # where on the body every texel of its paint is
step fur.py                          # the locks of its coat (coat.py: where the coat is)
step skin.py "$HERE/../../Assets/CityX/Character/Resources/Species"        # the fleece under the paint, a human's lines on the bare belly
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
