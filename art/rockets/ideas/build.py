"""Rough shapes for the large rocket, to choose a direction from. Set ROOT first. The mid-size rocket stands beside them for scale, so build it before this."""
import bpy
SCENE, KIND, PICTURES = 'Large ideas', 'Idea ', 'out/rockets/ideas/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/ideas/'
R, GROUND = 4.60, 0.
DAYLIGHT = (-.72, -.55, .43)  # Where the sun is in pictures on the ground.
for needed in ('Mid cargo rocket', 'Mid stand'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the mid-size rocket first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', ALL + 'large/steel', ALL + 'shapes', ALL + 'large/engines', HERE + 'shapes', ALL + 'ground', HERE + 'look', ALL + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
