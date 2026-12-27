"""Builds the astronaut in Blender, in a scene of its own. Set ROOT first. FINE is the size of the suit's mesh in meters."""
SCENE, KIND = 'Astronaut', 'Astronaut '
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/astronaut/'
for step_ in globals().get('STEPS') or (CABIN + 'kit', HERE + 'figure', HERE + 'rig', HERE + 'suit', HERE + 'sew', HERE + 'head', HERE + 'helmet', HERE + 'gloves', HERE + 'boots', HERE + 'patches', HERE + 'trim', HERE + 'pose', HERE + 'studio'):
    exec(compile(open(step_ + '.py').read(), step_ + '.py', 'exec'), globals()); print(step_.split('/')[-1], 'built', flush=True)
