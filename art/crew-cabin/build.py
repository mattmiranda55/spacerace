"""Builds the crew cabin in Blender. Set ROOT first, and STEPS to rebuild only some pieces."""
HERE = ROOT + 'art/crew-cabin/'
for step in STEPS: exec(compile(open(HERE + step + '.py').read(), step + '.py', 'exec'), globals()); print(step, 'built')
