"""Makes the large ship's airlock light enough for the game, and saves it for Unity: the room, its lower hatch, what moves on its panel, and the hangers for the jet packs. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
The upper hatch is in art/ship-cabin/export.py, because it's lit from the cabin. Heights here are from the cabin's floor."""
import bpy, math, time
if 'SIZE' not in globals(): SIZE, BAKES = 2048, 512  # BAKES = 0 keeps the light that was baked before.
exec(compile(open(ROOT + 'art/ship-bay/room.py').read(), 'room.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
A = KIND; c = .16; bend = lambda cz, a0: [(R - c + c * math.cos(math.radians(a0 + 90 * k / 6)), cz + c * math.sin(math.radians(a0 + 90 * k / 6))) for k in range(7)]
library('game shell'); lathe('Room', [(HOLE, LOW)] + bend(LOW + c, -90) + bend(HIGH - c, 0) + [(HOLE, HIGH)], white, 72)
lathe('Room floor', [(HOLE + .03, LOW), (HOLE + .03, LOW + .015), (R - c - .02, LOW + .015), (R - c - .02, LOW)], tread, 72)
for x in (-.095, .095): block('Hinge foot', (.045, .09, .10), gun, at=(x, PIN.y, LOW + .06), r=.008)
HANG = -2.02
for x in (-1.32, 1.32):  # A hanger holds a jet pack by the plate behind its tanks.
    q = T((x, .30, HANG))
    for k in (-1, 1): block('Hanger', (.034, .05, 1.10), gun, place=q, at=(k * .262, .462, 1.47), r=.006); block('Hanger foot', (.10, .14, .025), metal, place=q, at=(k * .262, .462, -HANG - .012), r=.004); [block('Hanger clamp', (.050, .075, .060), poppy, place=q, at=(k * .262, .470, z), r=.008) for z in (1.42, 1.18)]
PAINTS = Paints('Airlock', {'white': ({}, A + 'panel'), 'quilt': (dict(bump=.012, scale=80), A + 'quilt'), 'rib': ({}, A + 'rib'), 'floor': (dict(bump=.01, scale=60), A + 'floor'), 'dark': ({}, A + 'dark', A + 'hose', A + 'glass'), 'metal': ({}, A + 'metal'), 'gun': ({}, A + 'dark metal'), 'poppy': ({}, A + 'poppy'), 'dial': ({}, A + 'dial'),
    'light': (dict(glow=3.4), A + 'lamp'), 'low light': (dict(glow=2.2), A + 'low lamp'), 'green': (dict(glow=3.), A + 'green lamp'), 'red': (dict(glow=3.), A + 'red lamp')})
GLASS = {}; DOWN = T((0, 0, -CABIN_FLOOR)); put = lambda n, at=Matrix(): [(o, DOWN @ at @ M) for o, M in things(A + n)]; spot = lambda p: DOWN @ V(p)
PIECES = {'Room': (put('room') + put('game shell'), V((0, 0, 0)), 0), 'Lower hatch': (put('hatch', hatch(LOW + .035, 0)), spot(PIN + V((0, 0, LOW + .035))), 0),
    'Air hand': (put('air hand'), spot(GAUGE.translation), 0), 'Valve lever': (put('valve lever'), spot(VALVE.translation), 0), 'Signal go': (put('signal go'), V((0, 0, 0)), 0), 'Signal stop': (put('signal stop'), V((0, 0, 0)), 0)}
RATIOS = {'Cushion': .10, 'Room rib': .4, 'Room lamp': .35, 'Room lamp box': .35, 'Floor lamp': .25, 'Handhold': .25, 'Handhold foot': .15, 'Hatch ring': .4, 'Ring bolt': .3, 'Collar': .6, 'Bay lip': .5, 'Cabin step': .2, 'Panel': .3, 'Panel face': .2, 'Gauge': .4, 'Gauge face': .5, 'Gauge hub': .5, 'Gauge tick': 1, 'Lamp bezel': .4, 'Dead signal': .5, 'Signal': .5, 'Valve plate': .5, 'Valve hub': .5, 'Valve lever': .4, 'Switch plate': .15, 'Switch': .5, 'Air pipe': .6, 'Pipe clamp': .15, 'Pipe valve': .5, 'Pipe wheel': .3, 'Pipe wheel hub': .5,
    'Suit hose': .22, 'Hose hook': .15, 'Hose end': .4, 'Hatch body': .35, 'Hatch seal': .3, 'Hatch rib': .3, 'Hatch port': .3, 'Hatch glass': .5, 'Hatch wheel': .25, 'Hatch spoke': .4, 'Hatch gear': .4, 'Hatch rod': .6, 'Hatch guide': .12, 'Hatch dog': .12, 'Hatch pull': .3, 'Hatch plate': .4, 'Plate bolt': .5, 'Crank hub': .4, 'Crank': .4, 'Crank knob': .5, 'Hatch rail': .3, 'Hinge leaf': .2, 'Hinge pin': .6, 'Hinge foot': .2, 'Hanger': .2, 'Hanger foot': .15, 'Hanger clamp': .15}
light_ = lighten(PIECES, RATIOS, (), 1.); shelf = bpy.data.scenes.new('Airlock for the game'); made = {}
import collections
for n, (found, _, _) in PIECES.items():
    count = collections.Counter()
    for o, _ in found: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, 0].polygons)
    print('MOST', n, sum(count.values()), dict(count.most_common(9)), flush=True)
def eyes(c): return V((c.x * .45, c.y * .45, max(-2.2, min(-1.1, c.z)))) if c.z > -2.8 else V((c.x * .6, c.y * .6 - .3, -4.5))
for n, (found, pivot, far) in PIECES.items(): made[n] = join(n, found, pivot, far, light_, PAINTS, shelf, GLASS, (0, 0), n not in ('Signal go', 'Signal stop'), (), eyes if n == 'Room' else None)

# What to bump into: the room, the cabin's floor and rail with the way down open, and the cabin's roof. The rest of what's solid up there is in Ship cabin.fbx.
library('game solid'); dome_ = [(4.40, 5.22), (4.20, 5.85), (3.62, 6.50), (2.70, 6.98), (1.55, 7.20), (.0005, 7.25)]; low_, high_ = LOW - CABIN_FLOOR, HIGH - CABIN_FLOOR
def cone_wall(p, q, n=48): w = n + 1; ring = (p, q, (q[0] + .1, q[1] + .3), (p[0] + .4, p[1] + .1)); return thing('Solid', [V((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z)) for r, z in ring for k in range(w)], [(j * w + k, j * w + k + 1, (j + 1) % 4 * w + k + 1, (j + 1) % 4 * w + k) for j in range(4) for k in range(n)], dark)
own = [ring_wall(R - .06, low_ - .1, high_ + .1, dark, thick=.2), ring_wall(HOLE, -CABIN_FLOOR - .02, low_, dark, thick=.85), ring_wall(HOLE, high_, 0, dark, thick=4.3), ring_wall(.77, 0, .97, dark, -60, 35, 24, .06), ring_wall(.77, 0, .97, dark, 145, 240, 24, .06)]
own += [block('Solid', (.22, .74, .86), dark, at=(-R + .12, 0, 1.36 - CABIN_FLOOR))] + [cone_wall(p, q) for p, q in zip(dome_, dome_[1:])]
made['Solid'] = solid_piece('Solid', own, shelf)
if not globals().get('ONLY_COUNT'):
    lit = [made[n] for n in ('Room', 'Lower hatch', 'Air hand', 'Valve lever')]; rest = [made[n] for n in ('Signal go', 'Signal stop', 'Solid')]; shade(lit, lit, GLASS, 48, 60., 0.); shade(rest, [], GLASS, 0)
    bay_lamps = [bulb(shelf, (x, y, -6.2), 130, .8) for x in (-2, 2) for y in (-1.8, 1.4)]; away = [made[n] for n in ('Air hand', 'Valve lever')]
    for o in away: o.location.x *= .86  # Toward the middle of the room, or their color stains the dial right behind them.
    bake(lit, shelf, 'Airlock lamps', SIZE, BAKES, bay_lamps)
    for o in away: o.location.x /= .86
    write(shelf, list(made.values()), 'Airlock', PAINTS, 'Airlock lamps')
print('PLACES', {n: tuple(round(x, 3) for x in (TURN @ o.location)) for n, o in made.items()}, 'hangers', [(x, .30, HANG - CABIN_FLOOR) for x in (-1.32, 1.32)])
