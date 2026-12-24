"""Builds the catch tower and raised pad for the large rocket in Blender, in a scene of their own. Set ROOT first. The rocket is a copy from its own scene, so build it before this."""
import bpy
SCENE, KIND, PICTURES = 'Catch tower', 'Tower ', 'out/tower/'
CABIN, ROCKETS, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/tower/'
R, GROUND = 5.0, -16.0  # z = 0 is the booster's base when it stands on the pad.
DAYLIGHT = (-.72, -.55, .43)  # Where the sun is in pictures on the ground.
for needed in ('Large lifter', 'Large lifter booster', 'Large lifter booster braking'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the large rocket first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ROCKETS + 'common', ROCKETS + 'large/steel', ROCKETS + 'shapes', ROCKETS + 'ground', HERE + 'steelwork', HERE + 'gantry', HERE + 'grip', HERE + 'pad', HERE + 'look', ROCKETS + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
