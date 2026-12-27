"""Builds the crew cabin in Blender. Set ROOT first, and STEPS to rebuild only some pieces. CREW says which seats have someone in them, counting from 0."""
if 'STEPS' not in globals(): STEPS = ['kit', 'shell', 'niche', 'seats', 'crew', 'place_seats', 'cargo', 'screens', 'outside', 'docking', 'trunk', 'look']
if 'CREW' not in globals(): CREW = (0, 1, 2, 3)
if 'CAP_OPEN' not in globals(): CAP_OPEN = False
HERE = ROOT + 'art/crew-cabin/'
for step in STEPS: exec(compile(open(HERE + step + '.py').read(), step + '.py', 'exec'), globals()); print(step, 'built')
