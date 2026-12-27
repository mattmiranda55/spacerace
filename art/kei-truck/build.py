"""Builds the kei truck in Blender, in a scene of its own. Set ROOT first. x is forward from the front axle, y is left, and z is up from the ground, in meters."""
import bpy
SCENE, KIND, PICTURES = 'Kei truck', 'Kei ', 'out/kei-truck/'
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/kei-truck/'
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', HERE + 'paint', HERE + 'shape', HERE + 'cab', HERE + 'face', HERE + 'bed', HERE + 'under', HERE + 'wheels', HERE + 'inside', HERE + 'look'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
