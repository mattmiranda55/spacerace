#!/bin/bash
# Draws the cabin's displays into PNG files with Chrome, without opening a window. Name some to draw only those.
# The ones that end in -back only have what never changes. Those, and the map of the land, are for the working screens in the game.
set -eo pipefail
cd "$(dirname "$0")"
profiles=$(mktemp -d)
trap 'rm -rf "$profiles"' EXIT
draw() {
  show=$1; [[ $1 == *-back ]] && show=${1%%-*}
  "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$profiles/$1" --no-first-run --allow-file-access-from-files --virtual-time-budget=8000 --dump-dom "file://$PWD/displays.html?show=$show&w=$2&h=$3&live=$4" 2> /dev/null | grep -o 'data-png="data:image/png;base64,[^"]*' | sed 's/.*base64,//' | base64 -d > "$profiles/$1.png"
  mv "$profiles/$1.png" "$1.png"
}
jobs=()
for one in attitude:1800:1084 orbit:1800:1084 cabin:1800:1084 tablet:680:980 timeline:680:980 earth:2048:2048 deck:3600:255 standby:420:420 arm:1800:1084 arm-hand:1200:723 arm-elbow:1200:723 \
    attitude-back:1800:1084:1 orbit-back:1800:1084:1 cabin-back:1800:1084:1 cabin-seated-back:1800:1084:2 arm-back:1800:1084:1 land:2048:1024; do
  IFS=: read -r name wide tall live <<< "$one"
  if [[ $# -eq 0 || " $* " == *" $name "* ]]; then draw "$name" "$wide" "$tall" "$live" & jobs+=($!); fi
done
for job in "${jobs[@]}"; do wait "$job"; done
