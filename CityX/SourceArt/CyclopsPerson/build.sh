#!/bin/sh
# The cyclops, start to finish (Git Bash, about three minutes):
#   sh build.sh <work folder>
# Pictures of it afterwards: shots.py <work folder> <views> (its last lines say which there are).
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK/shots"
step ../SpeciesTools/our_body.py
step ../SpeciesTools/plain.py
step ../SpeciesTools/raster.py       # where on the body every texel of its paint is
step ../SpeciesTools/hands.py        # an unwrap of their own for the hands
step ../SpeciesTools/raster.py rest
step ../SpeciesTools/raster.py hand
step flesh.py                        # which muscle every point and every texel is on (muscles.py: the muscles themselves)
step flesh.py hand
step meat.py                         # the skin where they put it, their colours, the slime
step eye.py                          # the veins that hold the eyeball, and its iris
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
