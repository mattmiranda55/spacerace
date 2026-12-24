"""Builds the 4.6 m rocket in Blender, in a scene of its own. Set ROOT first. The capsule and the satellites it carries are copies of the ones in the other two scenes, so build those before this."""
import bpy
SCENE, KIND = 'Rocket', 'Rocket '
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rocket/'
for needed in ('Cabin outside', 'Cabin trunk', 'Cabin docking', 'Satellite slab packed'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the crew cabin and the satellites first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', HERE + 'common', HERE + 'engines', HERE + 'legs', HERE + 'booster', HERE + 'upper', HERE + 'jaws', HERE + 'ground', HERE + 'look'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
