#!/bin/sh
# The robot, start to finish (Git Bash, under a minute):
#   sh build.sh <work folder>
# Pictures of it afterwards: shots.py <work folder> <poses> <views> (its first lines say which there are).
set -e
HERE="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; WORK="$1"
BLENDER="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.2/blender.exe}"
step() { script="$1"; shift; echo "== $script $*"; "$BLENDER" --background --factory-startup --python-exit-code 1 --python "$HERE/$script" -- "$WORK" "$@" | grep -vE "^Blender|^$|TBB|^Fra:|^Saved|Time:|^Read|Info:"  || true; }
mkdir -p "$WORK/shots"
step ../SpeciesTools/our_body.py
step build.py               # the shells and joints, and our skin drawn in to the core inside them
step game_data.py "$HERE/../../Assets/CityX/Character/Resources/Species"   # as the game reads it
