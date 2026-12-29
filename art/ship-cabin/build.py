"""Builds the large ship's crew section in Blender: a round main floor, and a half-moon deck above it with the four seats. Set ROOT first.
z = 0 is the main floor, half a meter above the bottom of crew_deck_96. The windows are at -y, on the ship's back, and its heat shield is at +y. The nose is up."""
import bpy, math, time
CABIN, SHIP_DIR = ROOT + 'art/crew-cabin/', ROOT + 'art/ship-cabin/'
def run_all(steps):
    for step in steps: began = time.time(); exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', round(time.time() - began, 1), flush=True)
SCENE, KIND, STEPS = 'Crew cabin', 'Cabin ', ['kit', 'shell', 'niche', 'seats', 'crew', 'place_seats', 'cargo', 'screens']; run_all([CABIN + 'build'])  # The people in the seats and the flight panel come from the small capsule.
PANEL_AT = MID.copy()
SMALL = [Matrix.Translation((x, y, .74)) @ Matrix.Rotation(math.radians(-t), 4, 'Z') for x, y, t, _ in SEATS]
SCENE, KIND = 'Ship cabin', 'Ship '
if 'PARTS' not in globals(): PARTS = ['people', 'room', 'seat', 'deck', 'below', 'ceiling', 'gear', 'look']
run_all([CABIN + 'kit', CABIN + 'space'] + [SHIP_DIR + p for p in PARTS])
