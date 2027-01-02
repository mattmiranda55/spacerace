#!/bin/bash
# Draws the app's icon from the two SVG files with Chrome, without opening a window. The small one is for 48 pixels and less.
set -eo pipefail
cd "$(dirname "$0")"; to=../../game/Assets/Art/Icon; work=$(mktemp -d); trap 'rm -rf "$work"' EXIT
for one in icon:1024 icon:512 icon:256 icon:128 icon-small:48 icon-small:32 icon-small:16; do
  name=${one%:*}; wide=${one#*:}
  [ -f "$work/$name.png" ] || "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" --headless=new --user-data-dir="$work/$name" --no-first-run --hide-scrollbars --default-background-color=00000000 --force-device-scale-factor=2 --window-size=1024,1024 --screenshot="$work/$name.png" "file://$PWD/$name.svg" 2> /dev/null
  sips --resampleWidth "$wide" "$work/$name.png" --out "$to/Icon $wide.png" > /dev/null
done
