"""Builds the two large rockets in Blender, in a scene of their own. Set ROOT first. Their satellites, and the smaller rockets beside them, are copies from the other scenes, so build those before this."""
import bpy
SCENE, KIND, PICTURES = 'Large rockets', 'Large ', 'out/rockets/large/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND = 5.0, -13.0  # R only sizes the slices that bend letters and the mark, so each part sets its own.
DAYLIGHT = (-.72, -.55, .43)  # Where the sun is in pictures on the ground.
for needed in ('Satellite plate packed', 'Mid cargo rocket', 'Mid stand', 'Small rocket', 'Small stand'):
    if needed not in bpy.data.collections: raise RuntimeError(f'{needed} is missing. Build the satellites, the mid-size rocket and the small rocket first.')
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter', HERE + 'cluster', ALL + 'ground', HERE + 'look', ALL + 'studio'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
