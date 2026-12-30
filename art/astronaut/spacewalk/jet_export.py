"""Makes the jet pack and the suit's own small jets light enough for the game, and saves them for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
They stand where they are on a suit at rest with its feet at 0. The gauge's hand turns on its own, and so do the lamps: there's a mirror behind them when they're out."""
import bpy, math, time
STYLES = ('shell',); exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), globals())
for f_ in ('jetpack.py', 'small_jets.py'): exec(compile(open(OUT + f_).read(), f_, 'exec'), globals())
exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
for o in JET + SMALL_JETS:
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']: o.modifiers.remove(m)
    o.parent = None
K = KIND + 'jet '
PAINTS = Paints('Jet', {'white': ({}, K + 'white'), 'plate': ({}, K + 'plate'), 'dark': ({}, K + 'dark', K + 'bore', black.name), 'orange': ({}, K + 'orange'), 'nozzle': ({}, K + 'nozzle'), 'mirror': ({}, K + 'mirror'), 'lamp': (dict(glow=6.), K + 'lamp')})
mine = [(o, Matrix()) for o in JET]; hand_ = pick(mine, 'Jet gauge hand'); HUB = V((0, REAR + .325, 1.490)); ZERO = V((0, 0, 0)); LAMPS_ = ('Jet lamp', 'Jet beacon')
for o, _ in hand_: o.data.transform(moved(*HUB) @ turned('Y', -40) @ moved(*-HUB))  # Straight up means empty here.
PIECES = {'Pack_LOD0': (drop(mine, 'Jet gauge hand', *LAMPS_), ZERO, 0), 'Pack_LOD1': (drop(mine, 'Jet gauge hand'), ZERO, 1), 'Lamps': (pick(mine, *LAMPS_), ZERO, 0), 'Gauge hand': (hand_, HUB, 0), 'Small jets': ([(o, Matrix()) for o in SMALL_JETS], ZERO, 0)}
RATIOS = {'Jet shell': .10, 'Jet spine': .08, 'Jet corner': .3, 'Jet tower': .4, 'Jet cover': .5, 'Jet lamp box': .15, 'Jet nozzle plate': .35, 'Jet nozzle': .35, 'Jet bore': .5, 'Jet lamp body': .4, 'Jet lamp ring': .4, 'Jet lamp mirror': .4, 'Jet lamp': .5, 'Jet lamp bar': .15, 'Jet joint': .15, 'Jet bolt': .5, 'Jet handhold': .35, 'Jet stripe': .2, 'Jet clamp': .15, 'Jet clamp lever': .15, 'Jet elbow': .4, 'Jet elbow plate': .15, 'Jet arm': .5, 'Jet arm slide': .5, 'Jet arm collar': .5, 'Jet arm lock': .15, 'Jet arm stripe': .5, 'Jet control box': .15, 'Jet control face': .15, 'Jet control foot': .15, 'Jet boot': .4, 'Jet grip': .4, 'Jet button': .5, 'Jet switch': .5, 'Jet back': .15, 'Jet fin': .15,
    'Jet gauge': .4, 'Jet gauge face': .5, 'Jet gauge hand': .3, 'Jet latch': .15, 'Jet latch pull': .15, 'Jet lift handle': .3, 'Jet mast': .5, 'Jet beacon': .5, 'Jet mark': 1, 'Small jet block': .15, 'Small jet band': .15, 'Small nozzle': .5, 'Small bore': .6, 'Small jet line': .4}
SMALL = ('Jet bolt', 'Jet fin', 'Jet switch', 'Jet button', 'Jet gauge', 'Jet gauge face', 'Jet lamp bar', 'Jet bore', 'Jet clamp lever', 'Jet arm lock', 'Jet latch pull', 'Jet stripe', 'Jet mark', 'Jet nozzle', 'Jet boot')
light_ = lighten(PIECES, RATIOS, SMALL, .35); shelf = bpy.data.scenes.new('Jet pack for the game'); made = {}
import collections
for n, (found, _, far) in PIECES.items():
    count = collections.Counter()
    for o, _ in found: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, far].polygons) if (o.name, far) in light_ else 0
    print('MOST', n, sum(count.values()), dict(count.most_common(9)), flush=True)
for n, (found, pivot, far) in PIECES.items(): made[n] = join(n, found, pivot, far, light_, PAINTS, shelf, {}, (0, 0), False, SMALL)
if not globals().get('ONLY_COUNT'):
    shade([made['Pack_LOD0']], [made['Pack_LOD0']], {}, 24, .5); shade([made['Small jets']], [made['Small jets']], {}, 24, .3); shade([made[n] for n in ('Pack_LOD1', 'Lamps', 'Gauge hand')], [], {}, 0); write(shelf, list(made.values()), 'Jet pack', PAINTS, '')
box = [V(v.co) for v in made['Pack_LOD0'].data.vertices]; print('BOX', [(round(min(p[i] for p in box), 3), round(max(p[i] for p in box), 3)) for i in range(3)], 'lamps', MIDX, .152, TOP_Z + .130)
