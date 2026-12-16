#!/bin/sh
# The Plastivore, start to finish (Git Bash, under a minute):
#   sh build.sh <work folder>
# Pictures of it afterwards: shots.py <work folder> <views> (its last lines say which there are).
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK/shots"
step ../SpeciesTools/our_body.py
step skin.py thin                    # our body thinned
step ../SpeciesTools/raster.py       # where on it every texel of its paint is
step skin.py                         # the skin over the bones (bones.py: the bones themselves)
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
