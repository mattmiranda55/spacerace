"""Renders each choice of windows from inside. Run it after build.py. SIZE is how wide the pictures are."""
import shutil
for CHOICE in CHOICES:
    run_all([SHIP_DIR + n for n in ('room', 'deck', 'below', 'gear', 'look')])
    for v in ('windows', 'seats'): shoot(v, 1100, 20); os.replace(ROOT + f'out/ship-cabin/{v}.png', ROOT + f'out/ship-cabin/{v} {CHOICE}.png')
