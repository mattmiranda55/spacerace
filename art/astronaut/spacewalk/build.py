"""Builds the astronaut in the spacewalk suit, in a scene of its own, on the same skeleton as the launch suit. Set ROOT first."""
SCENE, KIND = 'Spacewalk', 'Spacewalk '; VISOR_ON = 'Chest'  # The helmet is fixed to the suit, and the head turns inside it.
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/astronaut/'; OUT = HERE + 'spacewalk/'
for step_ in globals().get('STEPS') or (CABIN + 'kit', HERE + 'figure', HERE + 'rig', OUT + 'suit', HERE + 'sew', HERE + 'head', OUT + 'helmet', OUT + 'gloves', OUT + 'boots', HERE + 'patches', OUT + 'pack', OUT + 'controls', HERE + 'pose', OUT + 'poses', HERE + 'studio'):
    exec(compile(open(step_ + '.py').read(), step_ + '.py', 'exec'), globals()); print(step_.split('/')[-1], 'built', flush=True)
