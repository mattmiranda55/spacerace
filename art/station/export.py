"""Makes the station's parts light enough for the game, and saves them for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
Each is called what it's called in data/parts.json and stands the way it's launched. One with a single port stands on its far end, because it docks with what's on top.
What opens comes in pieces: 'open' stands still, 'grows' gets longer or wider, and a 'box' or a 'panel' is copied and turned.
The cover over each of a room's ports is a 'port' of its own under the part, because it's gone once something is joined there. The insides are in inside_export.py."""
import bpy, math, time, json, collections
exec(compile(open(ROOT + 'art/station/parts.py').read(), 'parts.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/station/pieces.py').read(), 'pieces.py', 'exec'), globals())
MINE = pick; exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
IDS = {'node': 'node', 'short lab': 'lab_short', 'long lab': 'lab_long', 'side room': 'side_room', 'living room': 'living_room', 'window': 'window', 'truss': 'truss', 'wing': 'wing', 'radiator': 'radiator', 'arm': 'arm'}
DATA = {p['id']: p for p in json.load(open(ROOT + 'data/parts.json'))['parts']}; ZERO = V((0, 0, 0))
def stands(name): return T((0, 0, DATA['station_' + IDS[name]]['length'])) @ turned('X', 180) if len(PORTS[name]) == 1 else Matrix()
def bits(name, state): return [(o, stands(name) @ o.matrix_basis) for o in PARTS[name][state].objects if o.type == 'MESH']

# The game flies by the numbers in parts.json, so they have to be where the ports are here.
for name, short in IDS.items():
    told = [[V((p[0], -p[2], p[1])), V((p[3], -p[5], p[4]))] for p in DATA['station_' + short]['module']['ports']]; here = [stands(name) @ p for p in PORTS[name]]
    off = max(max((a - p.translation).length, (w - p.to_3x3() @ V((0, 0, 1))).length) for (a, w), p in zip(told, here)); print('PORTS', name, len(told), round(off, 4))
    if len(told) != len(here) or off > .002: raise ValueError(f'The ports of the {name} in parts.json are not where they are in the model.')

library('stand for the game'); stand(T((0, 0, .40)), 1.95)
lathe('Stand base', [(.0005, .01), (2.17, .01), (2.17, .10), (2.12, .11), (2.12, .29), (2.17, .30), (2.17, .395), (.0005, .395)], gray, 96); ring('Stand band', 2.115, .15, .10, .02, poppy, T((0, 0, 0)), 96)
EACH, WIDE_ = 1.05, 2.4; library('panel for the game'); block('Radiator', (WIDE_, .035, EACH - .05), fins, r=.008)
for k in range(9): block('Radiator pipe', (.018, .045, EACH - .14), alu, at=((k / 8 - .5) * WIDE_ * .92, 0, 0), r=.004)
for e in (-1, 1): rod('Radiator hinge', (e * WIDE_ * .32 - .1, 0, -EACH / 2), (e * WIDE_ * .32 + .1, 0, -EACH / 2), .035, steel, 12)

KIND_ = KIND
def own(name): return [(o, o.matrix_basis.copy()) for o in bpy.data.collections[KIND_ + name].objects]
GROWS = {'living room': ('Soft room', 'Strap'), 'wing': ('Mast rail', 'Mast lace', 'Wing bar', 'Cells', 'Cells back', 'Wing fold', 'Wing wire'), 'radiator': ('Radiator', 'Radiator pipe', 'Radiator hinge')}; BOX = ('Cell box', 'Cell box rib')
# The arm's pieces move on their own, and both ends have the same ones.
for n, build in (('hand', hand), ('wrist', arm_wrist), ('neck', arm_neck), ('boom', arm_boom), ('plate', foot_plate)): library('arm ' + n); build(UP)
box_at = stands('wing') @ V((.21 + CELLS / 2, 0, START + .02)); mast_at = stands('wing') @ V((0, 0, START))
PIECES = {'station_' + short: (bits(name, 'packed'), ZERO, 0) for name, short in IDS.items()}
for name in GROWS: PIECES[f'station_{IDS[name]} open'] = (drop(bits(name, 'open'), *GROWS[name], *BOX), ZERO, 0)
PIECES['station_living_room grows'] = (pick(bits('living room', 'open'), *GROWS['living room']), ZERO, 0); PIECES['station_wing grows'] = (pick(bits('wing', 'open'), *GROWS['wing']), mast_at, 0)
PIECES['station_wing box'] = ([q for q in pick(bits('wing', 'open'), *BOX) if (q[1] @ V(q[0].bound_box[0])).x > 0], box_at, 0)
PIECES['station_radiator panel'] = (own('panel for the game'), ZERO, 0); PIECES['station_stand_46'] = (own('stand for the game'), ZERO, 0)

PIECES['station_arm open'] = ([(o, stands('arm') @ o.matrix_basis) for o in BARE.objects], ZERO, 0); PIECES.update({f'station_arm {n}': (own('arm ' + n), ZERO, 0) for n in ('hand', 'wrist', 'neck', 'boom', 'plate')})

COVER_ = ('Port hatch', 'Port hatch glass', 'Port latch'); UNDER_ = {}
for name in (n for n, short in IDS.items() if 'room' in DATA['station_' + short]['module']):
    for whole in (f'station_{IDS[name]}', f'station_{IDS[name]} open'):
        if whole not in PIECES: continue
        found = PIECES[whole][0]; PIECES[whole] = (drop(found, *COVER_), ZERO, 0)
        for k, p in enumerate(PORTS[name]):
            at = stands(name) @ p.translation; mine = [q for q in pick(found, *COVER_) if (q[1] @ (sum((V(c) for c in q[0].bound_box), V()) / 8) - at).length < .8]; PIECES[f'{whole} port {k}'] = (mine, ZERO, 0); UNDER_[f'{whole} port {k}'] = whole
            if len(mine) != 8: raise ValueError(f'Port {k} of the {name} has {len(mine)} pieces of cover.')

# The underside of the airlock's hatch to space, which slides away with the rest of it.
LID_ = ('Way out hatch', 'Way out glass', 'Way out rib', 'Way out latch'); found = PIECES['station_side_room'][0]; PIECES['station_side_room'] = (drop(found, *LID_), ZERO, 0); PIECES['station_side_room lid'] = (pick(found, *LID_), ZERO, 0); UNDER_['station_side_room lid'] = 'station_side_room'

S_ = KIND_; GLASS = {S_ + 'window glass': 'Crew window'}
PAINTS = Paints('Module', {'cloth': (dict(bump=.02, scale=4), S_ + 'cloth'), 'cloth warm': (dict(bump=.02, scale=4), S_ + 'cloth warm'), 'cloth gray': (dict(bump=.02, scale=4), S_ + 'cloth gray'), 'dark cloth': (dict(bump=.02, scale=4), S_ + 'dark cloth'), 'soft cloth': (dict(bump=.03, scale=3), S_ + 'soft cloth'),
    'poppy': ({}, S_ + 'poppy'), 'steel': ({}, S_ + 'steel'), 'aluminum': ({}, S_ + 'aluminum'), 'frame': ({}, S_ + 'frame', S_ + 'lens', S_ + 'wire'), 'gray': ({}, S_ + 'gray paint'), 'white': ({}, S_ + 'white paint'), 'silver': (dict(rough=.32, metal=.9, bump=.05, scale=9), S_ + 'silver foil'),
    'gold': (dict(rough=.30, metal=1, bump=.05, scale=9), S_ + 'gold foil', S_ + 'foil tape'), 'radiator': ({}, S_ + 'radiator'), 'wing back': ({}, S_ + 'wing back amber'), 'cells': (dict(a='#0d1630', b='#1b2a5c', rough=.18, metal=.3, scale=6), S_ + 'solar cells'), 'warm light': (dict(glow=3.4), S_ + 'warm light')})
RATIOS = {'Port ring': .35, 'Port seal': .2, 'Port band': .3, 'Port flange': .35, 'Port hatch': .35, 'Port hatch glass': .5, 'Port hook': .1, 'Port latch': .1, 'Way out': .35, 'Way out band': .3, 'Way out hatch': .35, 'Way out glass': .5, 'Way out rib': .1, 'Way out latch': .1, 'Window collar': .5, 'Unit': .12, 'Unit foot': .1, 'Truss knot': .1, 'Radiator pipe': .1, 'Belt buckle': .1, 'Wire': .25, 'Truss wire': .25, 'Hoop': .3, 'Stitch': .2, 'Bolts': .3, 'Room': .6, 'Packed cloth': .12, 'Soft room': .35, 'Strap': .2, 'Belt': .3, 'Soft room ring': .4, 'Dome glass': .4, 'Dome rib': .35, 'Dome foot': .4, 'Dome band': .3, 'Dome bolt': .5,
    'Can hoop': .3, 'Foot': .5, 'Foot band': .3, 'Turning joint': .5, 'Mast can': .5, 'Window ring': .5, 'Window bolt': .5, 'Window drum': .5, 'Handrail': .6, 'Rail foot': .5, 'Grip': .4, 'Grip foot': .4, 'Plate socket': .4, 'Arm wire': .4, 'Arm joint': .3, 'Arm joint edge': .3, 'Arm joint cap': .3, 'Arm bolt': .5, 'Arm knuckle': .12, 'Arm neck': .4, 'Arm seam': .25, 'Arm collar': .25, 'Arm collar lug': .12, 'Arm band': .3, 'Arm': .5, 'Wire clip': .1, 'Hand': .4, 'Hand mouth': .4, 'Hand band': .3, 'Hand claw': .12, 'Hand latch': .12, 'Hand latch tip': .12, 'Camera': .12, 'Camera arm': .12, 'Camera hood': .5, 'Camera lens': .5, 'Camera lamp': .5, 'Camera light': .6, 'Camera foot': .4, 'Foot plate': .5, 'Foot pad': .12, 'Foot strap': .25, 'Band': .4, 'Stand ring': .4, 'Stand base': .6, 'Stand band': .3}
light_ = lighten(PIECES, RATIOS, (), 1.); shelf = bpy.data.scenes.new('Station parts for the game'); made = {}
for n, (found, _, _) in PIECES.items():
    count = collections.Counter()
    for o, _ in found: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, 0].polygons)
    print('MOST', n, sum(count.values()), dict(count.most_common(6)), flush=True)
for n, (found, pivot, far) in PIECES.items(): made[n] = join(n, found, pivot, far, light_, PAINTS, shelf, GLASS, (0, 0), False, ())
if not globals().get('ONLY_COUNT'):
    for n, o in made.items(): shade([o], [o, made[UNDER_[n]]] if n in UNDER_ else [o] + [made[k] for k, whole in UNDER_.items() if whole == n], GLASS, 24)
    for n, whole in UNDER_.items(): made[n].parent = made[whole]
    write(shelf, list(made.values()), 'Station parts', PAINTS, '')
print('PLACES wing starts', tuple(mast_at), 'box', tuple(box_at), 'cells', CELLS, 'radiator', EACH)
