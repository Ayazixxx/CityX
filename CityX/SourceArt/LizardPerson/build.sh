#!/bin/sh
# The lizard person, start to finish (Git Bash, about five minutes):
#   sh build.sh <work folder> <the Meshy fbx>
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"; SOURCE="$2"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK"
step read_models.py "$SOURCE"
step tips.py                # the fingertips drawn out to points
step ../SpeciesTools/raster.py              # where on the body every texel of its paint is
step ../SpeciesTools/hands.py               # an unwrap of their own for the hands
step ../SpeciesTools/raster.py rest
step ../SpeciesTools/raster.py hand
step cells.py               # the Meshy figure's scales, one by one
step scales.py              # the missing ones grown between them; the body's textures
step scales.py hand
step build.py measure       # how long and how thick the tail comes out
step tail_texture.py
step build.py               # the body, the tail, its spikes, the bones
step export.py "$HERE"
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
