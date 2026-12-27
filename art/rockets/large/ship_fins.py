"""Three ideas for the ship's fins, to choose from, and pictures of the rest of the rocket. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/rockets/large/ship_fins.py."""
import bpy, os
SCENE, KIND, PICTURES = 'Large rocket', 'Large ', 'out/rockets/large/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND, DAYLIGHT = 5.0, -13.0, (-.72, -.55, .43)
def run(*steps):
    for step in steps: exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
run(CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter')
# The door is at -90, on the ship's back. Its belly is at 90.
small = steer_fin('ship tail fin', f, 9.4, 9.6, 4.6, .5, 1.5)
wing = steer_fin('ship wing', f, 11.4, 17.5, 5.4, .5, 1.9)
nose = steer_fin('ship nose fin', f, 7.4, 35.4, 32.6, 29.4, 1.0)
raised = steer_fin('ship raised wing', f, 11.0, 14.5, 6.6, .5, 1.9)
flap = leaf('ship belly flap', f, 18, .3, 4.6)
IDEAS = [[(small, a) for a in (45, 135, 225, 315)], [(wing, 0), (wing, 180), (nose, 0), (nose, 180)], [(raised, -16), (raised, 196), (flap, 90)]]
def ship(idea, at):
    lifter_ship_at(at)
    for of, a in IDEAS[idea]: copy(of, at @ turned('Z', a))
piece('three rockets')
for k in range(3): copy(lift_down, T((34 * (k - 1), 0, 0))); ship(k, T((34 * (k - 1), 0, LIFT_TOP)))
piece('three ships')
for k in range(3): ship(k, T((27 * (k - 1), 0, 0)) @ turned('Z', 28))
piece('booster alone'); copy(lift_down, UP)
VIEWS = {
    'fins whole': (camera('fins whole', (45, -260, 30), (0, 0, 48), 60), 'three rockets', (1800, 1700), 'studio'),
    'fins close': (camera('fins close', (0, -120, 34), (0, 0, 18.5), 50), 'three ships', (1920, 1080), 'studio'),
    'new engines': (camera('new engines', (9, -19, -21), (0, 0, 1.2), 34), 'booster alone', (1920, 1080), (8, (.35, -.15, .92))),
    'new pins': (camera('new pins', (24, -34, 62), (0, 0, 49), 40), 'booster alone', (1920, 1080), 'studio'),
}
for v in VIEWS.values(): v[0].data.clip_end = 100000
run(ALL + 'studio'); os.makedirs(ROOT + PICTURES, exist_ok=True)
for name in globals().get('ONLY') or VIEWS: shoot(name, name.replace(' ', '-'), 40, 70)
