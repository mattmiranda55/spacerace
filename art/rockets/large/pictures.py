"""Pictures of the heavy lifter by itself, without building the smaller rockets. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/rockets/large/pictures.py. ONLY names some of the VIEWS."""
import bpy, os
SCENE, KIND, PICTURES = 'Large rocket', 'Large ', 'out/rockets/large/'
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND, DAYLIGHT = 5.0, -13.0, (-.72, -.55, .43)
def run(*steps):
    for step in steps: exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
run(CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter')
lifter = library('lifter'); copy(lift_down, UP); lifter_ship_at(T((0, 0, LIFT_TOP)))
piece('whole'); copy(lifter, UP)
piece('ship alone'); lifter_ship_at(UP)
piece('letting go'); copy(lift_down, T((0, 0, -LIFT_TOP))); lifter_ship_at(T((0, 0, 5)))
piece('booster alone'); copy(lift_down, UP)
VIEWS = {
    'whole': (camera('whole', (-70, -230, 30), (0, 0, 47.5), 62), 'whole', (1400, 1800), 'studio'),
    'ship': (camera('ship', (-32, -92, 30), (0, 0, 19), 50), 'ship alone', (1920, 1500), 'studio'),
    'from the top': (camera('from the top', (0, -.01, 1600), (0, 0, 0), 1750), 'whole', (1400, 1400), 'studio'),
    'hot ring': (camera('hot ring', (-13, -27, 58.5), (0, 0, 56.6), 48), 'whole', (1920, 1080), 'studio'),
    'letting go': (camera('letting go', (-17, -31, 9), (0, 0, 1.6), 38), 'letting go', (1920, 1300), 'studio'),
    'engines': (camera('engines', (9, -19, -21), (0, 0, 1.2), 34), 'booster alone', (1920, 1080), (8, (.35, -.15, .92))),
    'engines from below': (camera('engines from below', (0, -2, -40), (0, 0, 0), 70), 'booster alone', (1400, 1400), 'studio'),
    'thrusters': (camera('thrusters', (13, -11, 34), (3.6, -2.4, 32.2), 50), 'ship alone', (1920, 1080), 'studio'),
}
for v in VIEWS.values(): v[0].data.clip_end = 100000
run(ALL + 'studio'); os.makedirs(ROOT + PICTURES, exist_ok=True)
for name in globals().get('ONLY') or VIEWS: shoot(name, 'lifter-' + name.replace(' ', '-'), 40, 70)
