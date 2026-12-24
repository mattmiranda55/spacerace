"""Rough catch towers and pads for the large rocket, to choose a direction from. Set ROOT first. The rocket is a copy from its own scene, so build it before this."""
import bpy
SCENE, KIND, PICTURES = 'Tower ideas', 'Tower idea ', 'out/tower/ideas/'
CABIN, ROCKETS, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/tower/ideas/'
R, GROUND = 5.0, -16.0
DAYLIGHT = (-.72, -.55, .43)  # Where the sun is in pictures on the ground.
for needed in ('Large lifter', 'Large lifter booster braking'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the large rocket first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ROCKETS + 'common', ROCKETS + 'large/steel', ROCKETS + 'shapes', ROCKETS + 'ground', ROOT + 'art/tower/steelwork', HERE + 'towers', HERE + 'look', ROCKETS + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
