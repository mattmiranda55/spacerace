#!/bin/bash
# Draws the cabin's displays into PNG files with Chrome, without opening a window.
set -eo pipefail
cd "$(dirname "$0")"
profile=$(mktemp -d)
trap 'rm -rf "$profile"' EXIT
for one in attitude:1800:1084 orbit:1800:1084 cabin:1800:1084 tablet:680:980 timeline:680:980 earth:2048:2048 deck:3600:255 standby:420:420; do
  IFS=: read -r name wide tall <<< "$one"
  "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$profile" --no-first-run --allow-file-access-from-files --virtual-time-budget=8000 --dump-dom "file://$PWD/displays.html?show=$name&w=$wide&h=$tall" 2> /dev/null | grep -o 'data-png="data:image/png;base64,[^"]*' | sed 's/.*base64,//' | base64 -d > "$name.png"
done
