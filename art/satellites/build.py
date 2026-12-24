"""Builds the satellites in Blender, in a scene of their own. Set ROOT first, and FOLD to how far the wings are open, from 0 packed to 1 open."""
SCENE, KIND = 'Satellites', 'Satellite '
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/satellites/'
for step in (CABIN + 'kit', CABIN + 'space', HERE + 'common', HERE + 'flat', HERE + 'survey', HERE + 'ring', HERE + 'stack', HERE + 'look'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built')
