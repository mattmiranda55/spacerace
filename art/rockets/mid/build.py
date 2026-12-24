"""Builds the 4.6 m mid-size rocket in Blender, in a scene of its own. Set ROOT first. The capsule and the satellites it carries are copies of the ones in the other two scenes, so build those before this."""
import bpy
SCENE, KIND, PICTURES = 'Mid rocket', 'Mid ', 'out/rockets/mid/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/mid/'
R, BOOSTER, TANKS, UPPER = 2.30, 43.5, 37.5, 9.5  # Heights. TANKS is where the booster's black interstage starts.
DAYLIGHT = (-.52, -.74, .43)  # Where the sun is in pictures on the ground.
CLOCK, GROUND = (-90, 0, 90, 180), -6.4  # Where the legs and the grid fins sit, and how far down the ground is.
for needed in ('Cabin outside', 'Cabin trunk', 'Cabin docking', 'Satellite slab packed'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the crew cabin and the satellites first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'engines', HERE + 'legs', HERE + 'booster', HERE + 'upper', HERE + 'jaws', ALL + 'ground', HERE + 'stand', HERE + 'look', ALL + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
