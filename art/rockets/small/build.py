"""Builds the 1.6 m small rocket in Blender, in a scene of its own. Set ROOT first. Its satellites, and the mid-size rocket beside it, are copies from the other scenes, so build those before this."""
import bpy
SCENE, KIND, PICTURES = 'Small rocket', 'Small ', 'out/rockets/small/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/small/'
R, PACK, FIRST, SECOND, FAIRING, GROUND = .80, 2.15, 14.85, 4.0, 4.5, -2.6  # Heights of the engine section, the first and second stages and the fairing, and how far down the ground is.
DAYLIGHT = (-.86, -.30, .43)  # Where the sun is in pictures on the ground, far enough round that its glare misses the name.
for needed in ('Satellite slab packed', 'Mid cargo rocket', 'Mid stand'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the satellites and the mid-size rocket first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'engines', HERE + 'first', HERE + 'second', HERE + 'fairing', ALL + 'ground', HERE + 'look', ALL + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
