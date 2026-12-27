#!/bin/bash
# Runs a Blender script on the Mac mini, which has a fan, and brings back the files it made or changed.
# art/on-mini.sh art/astronaut/build.py art/astronaut/light.py
# One Blender runs them in order, with ROOT set. SET="SIZE = 1024" goes first, for scripts with settings.
set -euo pipefail
cd "$(dirname "$0")/.."
WORK=/Volumes/SSD/spacerace-work/repo; BLENDER=/Volumes/SSD/Applications/Blender.app/Contents/MacOS/Blender
[ $# -gt 0 ] || { sed -n 2,4p "$0"; exit 1; }
far() { ssh -o BatchMode=yes -o ConnectTimeout=10 mini "$@"; }

# The mini also runs local AI models, and two big things at once have frozen it before.
free=$(far 'memory_pressure -Q' | sed -n 's/.*percentage: \([0-9]*\)%.*/\1/p') || { echo "Can't reach the mini. After a restart, someone has to log in on it first."; exit 1; }
[ "${free:-0}" -ge 45 ] || { echo "The mini has only ${free:-?}% of its memory free. Try again later."; exit 1; }
here=$(/Applications/Blender.app/Contents/MacOS/Blender --version | head -1); there=$(far "$BLENDER --version" | head -1)
[ "$here" = "$there" ] || { echo "This Mac has $here and the mini has $there. Match them first."; exit 1; }

far "mkdir -p $WORK/art $WORK/data $WORK/out $WORK/game/Assets/Art $WORK/game/Assets/Menus/Fonts"
for part in art data game/Assets/Art game/Assets/Menus/Fonts; do rsync -a --delete "$part/" "mini:$WORK/$part/"; done

run="ROOT = '$WORK/'; ${SET:-}"
for script in "$@"; do run="$run
exec(compile(open(ROOT + '$script').read(), '$script', 'exec'), globals())"; done
printf '%s\n' "$run" | far "cat > $WORK/run.py; touch $WORK/started"
far "cd $WORK && nice -n 5 $BLENDER -b --factory-startup --python-exit-code 1 -P run.py"

far "cd $WORK && find out game/Assets/Art -type f -newer started" | rsync -a --files-from=- "mini:$WORK/" ./
echo "Brought back:"; far "cd $WORK && find out game/Assets/Art -type f -newer started"
