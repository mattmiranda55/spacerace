# Working on Space Race

## Blender work and game builds run on the Mac mini

The MacBook Air has no fan and heats up. The mini (`ssh mini`) has one, so every render and bake goes there, small test pictures too. Many small ones in a row heat the laptop as much as one big one.

- **Bakes and exports:** `art/on-mini.sh art/<model>/build.py art/<model>/export.py`. It copies the art over, runs the scripts in one Blender, and brings back what they made.
- **Pictures:** `SET="SHOW = 'hall,room'; WIDE = 1000; SAMPLES = 24" art/on-mini.sh art/<model>/build.py art/shoot.py`, for models whose `look.py` has `VIEWS` and `shoot(view, wide, samples)`.
- **Game builds:** Unity's art and app builds run on the mini too, in its own clone of the repo, and the finished files come back. Never start a batch Unity on the laptop.
- **Still on the laptop:** Matt's own Unity editor, game tests and speed runs, the unit tests, and building a model without rendering, which takes seconds. Matt's own open Blender stays in solid shading.
- **If the mini can't be reached or is short on memory,** tell Matt and wait. Don't move the renders or builds to the laptop without asking.
- The mini also runs Matt's assistant on the `anton` account. Leave that account alone.
