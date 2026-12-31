#!/bin/sh
# Builds the mod and makes the release zips in dist/ (see package.py).
# Usage: package.sh <BepInEx core folder> [game folder]
set -e
cd "$(dirname "$0")"
./build.sh "$@"
python3 package.py
