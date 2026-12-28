# Working on Space Race

## Blender work runs on the Mac mini

The MacBook Air has no fan and heats up. The mini (`ssh mini`) has one, so every render and bake goes there, small test pictures too. Many small ones in a row heat the laptop as much as one big one.

- **Bakes and exports:** `art/on-mini.sh art/<model>/build.py art/<model>/export.py`. It copies the art over, runs the scripts in one Blender, and brings back what they made.
- **Pictures:** `SET="SHOW = 'hall,room'; WIDE = 1000; SAMPLES = 24" art/on-mini.sh art/<model>/build.py art/shoot.py`, for models whose `look.py` has `VIEWS` and `shoot(view, wide, samples)`.
- **Still on the laptop:** the Unity editor, game builds and timing runs, the tests, and building a model without rendering, which takes seconds. Matt's own open Blender stays in solid shading.
- **If the mini can't be reached or is short on memory,** tell Matt and wait. Don't move the renders to the laptop without asking.
- The mini also runs Matt's assistant on the `anton` account. Leave that account alone.
