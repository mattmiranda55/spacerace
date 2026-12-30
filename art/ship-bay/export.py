"""Makes the large ship's cargo bay and its satellites light enough for the game, and saves them for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
The skin of the ship and the outside of the door are in art/outer-banks/heavy_parts.py. Heights here are from the bottom of cargo_bay_96, which is 5.8 m up the ship."""
import bpy, math, time
if 'SIZE' not in globals(): SIZE, BAKES = 2048, 512  # BAKES = 0 keeps the light that was baked before.
def run_file(path): exec(compile(open(ROOT + path).read(), path, 'exec'), globals()); print(path, 'built', flush=True)
run_file('art/satellites/build.py')
library('game survey root'); framed_root(LONG / 2, .34, TALL, UP); library('game survey panel'); panel(LONG, TALL, UP)
library('game plate root'); truss(1.24, 1.0, 1.62, UP, .0055); library('game plate panel'); panel(1.24, 1.66, UP, .010)
library('game plate pack'); block('Pack', (1.24, 1.66, .095), back, r=.008, at=(.71, 0, -.0575))
library('game rod'); rod('Tension rod', (0, 0, 0), (0, 0, top_of - .38), .017, red, 20); lathe('Rod nut', [(.030, 0), (.030, .035), (.018, .045), (.0005, .045)], alu, 6, place=T((0, 0, top_of - .39))); block('Rod clamp', (.075, .13, .022), alu, r=.005, at=(0, -.05, top_of - .415))
TRUSS = {o.name.split('.')[0] for o in bpy.data.collections['Satellite game plate root'].objects}
SCENE, KIND = 'Large rocket', 'Large '; CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'; R, GROUND = 5.0, -13.0
for part in ('art/crew-cabin/kit', 'art/crew-cabin/space', 'art/crew-cabin/skin', 'art/satellites/common', 'art/rockets/common', 'art/rockets/large/steel', 'art/rockets/shapes', 'art/rockets/large/engines', 'art/rockets/large/gear', 'art/rockets/large/lifter', 'art/rockets/large/bay'): run_file(part + '.py')
run_file('art/game/lighter.py')
FOOT = T((0, 0, -5.8)); HOLE = .60; L_, S_ = 'Large ', 'Satellite '

# Above the roof is the airlock, which is a model of its own: airlock_export.py. The ladder ends under it.
library('game ladder')
for x in (-.24, .24): rod('Ladder side', (x, .40, FLOOR), (x, .40, ROOF - .07), .028, hold, 16)
library('game cork'); lathe('Cork', [(HOLE, ROOF + .02), (.0005, ROOF + .02)], lining, 64)
library('game roof'); lathe('Bay roof', [(WALL, ROOF), (HOLE, ROOF)], lining, 128)

GLASS = {}
PAINTS = Paints('Bay', {'quilt': (dict(bump=.012, scale=80), L_ + 'bay insulation'), 'rib': ({}, L_ + 'bay rib'), 'lining': ({}, L_ + 'door lining'), 'hold': ({}, L_ + 'bay hold'), 'floor': (dict(bump=.01, scale=60), L_ + 'bay floor'), 'dark': ({}, L_ + 'bay dark'),
    'bag': (dict(bump=.02, scale=90), L_ + 'bay bag'), 'strap': ({}, L_ + 'bay strap'), 'dark steel': ({}, L_ + 'dark steel'), 'steel': (dict(rough=.34), L_ + 'plain steel', L_ + 'bay wall'), 'light': (dict(glow=3.4), L_ + 'bay lamp')})
SAT = Paints('Satellite', {'gold': (dict(rough=.30, metal=1, bump=.05, scale=9), S_ + 'gold foil', S_ + 'foil tape'), 'silver': (dict(rough=.32, metal=.9, bump=.05, scale=9), S_ + 'silver foil'), 'hull': ({}, S_ + 'dark hull'), 'aluminum': ({}, S_ + 'aluminum'), 'white': ({}, S_ + 'white paint'), 'gray': ({}, S_ + 'gray paint'),
    'black': ({}, S_ + 'black', S_ + 'wire', S_ + 'nozzle', S_ + 'lens'), 'red': ({}, S_ + 'red'), 'back': ({}, S_ + 'wing back'), 'cells': (dict(a='#0d1630', b='#1b2a5c', rough=.18, metal=.3, scale=6), S_ + 'solar cells')})
for m in bpy.data.materials:  # Whatever else a satellite has on it, by what it looks like.
    if m.name.startswith(S_) and m.name not in SAT.of: SAT.of[m.name] = 'Satellite cells' if 'cell' in m.name else 'Satellite white' if sum(m.diffuse_color[:3]) > 1.2 else 'Satellite gray' if sum(m.diffuse_color[:3]) > .3 else 'Satellite black'; print('ALSO', m.name, SAT.of[m.name])
def put(found): return [(o, FOOT @ M) for o, M in found]
ZERO = V((0, 0, 0)); LINING = ('Door lining', 'Door rib', 'Door hoop', 'Latch', 'Latch bolt', 'Latch grip')
bay_ = drop(things(L_ + 'bay'), 'Bay roof', 'Ladder side') + things(L_ + 'game roof') + things(L_ + 'game ladder') + things(L_ + 'bay rack')
bay_ = [(o, M) for o, M in bay_ if named(o) != 'Rib bolt' and (named(o) != 'Ladder step' or max((M @ V(c)).z for c in o.bound_box) < ROOF - .1)]
trays = {f'Tray {k + 1}': (put([(o, T((0, 0, SHELF + STEP_Z * k)) @ M) for o, M in things(L_ + 'bay tray') + [(o, T((0, 3.02, 0)) @ M) for o, M in things(L_ + 'tray rails')]]), ZERO, 0) for k in range(3)}
PIECES = {'Bay': (put(bay_), ZERO, 0), **trays, **{f'Lining {s}': (put(pick(things(L_ + f'door half {s}'), *LINING)), ZERO, 0) for s in (-1, 1)}}
stack_ = [q for q in things(S_ + 'stack') if named(q[0]) in ('Cone', 'Cone edge', 'Cone top', 'Pallet', 'Pallet beam', 'Rod foot')]; WING = TRUSS | {'Panel', 'Cells', 'Panel edge', 'Panel end', 'Hinge', 'Harness'}
plate_ = [q for q in things(S_ + 'plate packed') if named(q[0]) not in WING]
LOADS = {'Survey body': things(S_ + 'survey body'), 'Survey root': things(S_ + 'game survey root'), 'Survey panel': things(S_ + 'game survey panel'), 'Stack base': stack_, 'Stack rod': things(S_ + 'game rod'), 'Plate body': plate_, 'Plate pack': things(S_ + 'game plate pack'), 'Plate root': things(S_ + 'game plate root'), 'Plate panel': things(S_ + 'game plate panel')}
LOADS = {n: (found, ZERO, 0) for n, found in LOADS.items()}; CORK = {'Cork': (put(things(L_ + 'game cork')), ZERO, 0)}
RATIOS = {'Insulation': .05, 'Bay ring': .35, 'Bay rib': .5, 'Hold': .3, 'Crate': .3, 'Crate strap': .3, 'Ladder step': .5, 'Ladder side': .5, 'Roof lamp': .3, 'Roof lamp box': .3, 'Rack post': .3, 'Rack rail': .3, 'Rack beam': .3, 'Tray': .3, 'Tray edge': .3, 'Tray rib': .3, 'Tray rail': .3, 'Latch': .2, 'Latch grip': .2, 'Door hoop': .4, 'Door rib': .5, 'Lamp box': .5, 'Bay lamp': .6, 'Rib bolt': .3, 'Bay floor': 1,
    'Launch ring': .4, 'Foil body': .3, 'Corner': .12, 'Edge': .12, 'Telescope': .25, 'Telescope inside': .2, 'Baffle': .15, 'Mirror': .2, 'Small mirror': .2, 'Unit': .12, 'Unit foot': .12, 'Louver': 1, 'Radiator': .15, 'Patch': .15, 'Dish': .3, 'Dish rib': .4, 'Dish hub': .3, 'Dish mount': .3, 'Feed horn': .3, 'Tracker box': .15, 'Tracker shade': .3, 'Tracker eye': .3, 'Nozzle': .3, 'Lid': .2, 'White cover': .3, 'Top deck': .15, 'Cable': .3, 'Horn': .3, 'Aerial foot': .3,
    'Plate': .12, 'Plate rail': .12, 'Tile': .10, 'Stand': .12, 'Battery': .12, 'Drive': .2, 'Drive slot': .2, 'Cathode': .3, 'Bolts': .25, 'Panel': .1, 'Panel edge': .1, 'Panel end': .1, 'Harness': .1, 'Hinge': .4, 'Pack': .15, 'Cone': .4, 'Cone edge': .4, 'Cone top': .4, 'Pallet': .15, 'Pallet beam': .15, 'Rod foot': .15, 'Tension rod': .5, 'Rod clamp': .15, 'Wing root': .5}
ALL_ = {**PIECES, **CORK, **LOADS}; light_ = lighten(ALL_, RATIOS, (), 1.); shelf = bpy.data.scenes.new('Ship bay for the game'); made = {}
import collections
for n, (found, _, _) in ALL_.items():
    count = collections.Counter()
    for o, _ in found: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, 0].polygons)
    print('MOST', n, sum(count.values()), dict(count.most_common(9)), flush=True)
def eyes(c): return V((c.x * .45, c.y * .45, c.z)) if c.z > 12.6 else V((c.x * .5, c.y * .5, min(max(c.z, 1.2), 11.5)))
for n, (found, pivot, far) in {**PIECES, **CORK}.items(): made[n] = join(n, found, pivot, far, light_, PAINTS, shelf, GLASS, (0, 0), n != 'Cork', (), eyes if n == 'Bay' else None)

# What to bump into while floating.
library('game solid'); F_, R_ = FLOOR - 5.8, ROOF - 5.8
own = [ring_wall(4.46, F_ - .2, R_ + .2, dark_), ring_wall(.0005, F_ - .3, F_, dark_, thick=4.7), ring_wall(HOLE, R_, R_ + .3, dark_, thick=4.1)]
own += [block('Solid', (.56, .10, R_ - F_), dark_, at=(0, .40, (R_ + F_) / 2))] + [block('Solid', (.14, .14, R_ - F_), dark_, at=(x, y, (R_ + F_) / 2)) for x in (-POST_X, POST_X) for y in (FRONT, BACK)]
own += [ring_wall(3.30, F_, F_ + 1.85, dark_, 32, 148, 24, 1.3)]
made['Solid'] = solid_piece('Solid', own, shelf); tray_solid = [block('Solid', (2 * POST_X - .2, BACK - FRONT, .16), dark_, at=(0, (FRONT + BACK) / 2, -.08))]; made['Tray solid'] = solid_piece('Tray solid', tray_solid, shelf)
made['Cork solid'] = solid_piece('Cork solid', [ring_wall(.0005, R_, R_ + .3, dark_, thick=.7)], shelf)
if not globals().get('ONLY_COUNT'):
    lit = [made[n] for n in PIECES]; shade(lit, lit, GLASS, 48, 60., 0.); shade([made['Cork']], [], GLASS, 0); bake(lit, shelf, 'Ship bay lamps', SIZE, BAKES); shade([o for n, o in made.items() if 'olid' in n], [], GLASS, 0)
    write(shelf, list(made.values()), 'Ship bay', PAINTS, 'Ship bay lamps')
    bay_used = set(PAINTS.used); PAINTS.used.clear(); far_shelf = bpy.data.scenes.new('Satellites for the game')
    loads = [join(n, found, pivot, far, light_, SAT, far_shelf, GLASS, (0, 0), False, ()) for n, (found, pivot, far) in LOADS.items()]
    for o in loads: shade([o], [o], GLASS, 24)
    SAT.used -= bay_used; SAT.used |= {m.name for o in loads for m in o.data.materials}  # Some are called the same in Blender.
    write(far_shelf, loads, 'Satellites', SAT, '')
print('SURVEY', 'root', (B / 2 + .022, low), 'long', LONG, 'STACK', STACK, STEP, BASE, 'top', top_of, 'tray', SHELF - 5.8, STEP_Z, (FRONT + BACK) / 2)
