"""Makes the insides of the station's rooms light enough for the game, and saves them for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
Each room has the axes of its part, like in export.py. It comes in pieces: 'room' stands still, a 'hatch' for each port that has one, 'screens' for the displays, and 'solid' to bump into.
The airlock also has a 'lid', which is its hatch to space, and what moves or lights up on its air panel.
All rooms share one picture of their lamps' light. The suits and jet packs in the airlock are the game's own, so they're left out here."""
import bpy, math, time, json, collections, bmesh
if 'SIZE' not in globals(): SIZE, BAKES = 4096, 512  # BAKES = 0 keeps the light that was baked before.
exec(compile(open(ROOT + 'art/station/inside.py').read(), 'inside.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
S_, L_, ZERO = KIND, 'Airlock ', V((0, 0, 0)); IDS = {'node': 'node', 'short lab': 'lab_short', 'long lab': 'lab_long', 'side room': 'side_room', 'living room': 'living_room', 'window': 'window'}
DATA = {p['id']: p for p in json.load(open(ROOT + 'data/parts.json'))['parts']}
def stands(name): return (T((0, 0, DATA['station_' + IDS[name]]['length'])) @ turned('X', 180) if len(PORTS[name]) == 1 else Matrix()) @ along().inverted()
def flat(c, at):
    """Everything in a room but its hatches, its suits and its jet packs."""
    found = []
    for o in c.objects:
        if o.instance_collection: found += flat(o.instance_collection, at @ o.matrix_basis) if o.instance_collection not in (R['HATCH_'], SUIT, PACK) else []
        elif o.type == 'MESH' and len(o.data.polygons): found.append((o, at @ o.matrix_basis))
    return found
def is_screen(o): return bool(o.data.materials) and o.data.materials[0].name.startswith(S_ + 'display ')

# Where each hatch is when it's shut, and how far it slides or which way it swings. The game has the same numbers in parts.json.
def shut(at, out): return faces(at, out) @ T((0, 0, .036)) @ Matrix.Scale(COVERS, 4)
def ends(a, b, long, first, last): return [(shut((0, a, 0), BACK), first), (shut((0, b, 0), AHEAD_), last)]
lab_ = lambda long, n: ends(long / 2 - n * WIDE_ / 2 - POCKET, long / 2 + n * WIDE_ / 2 + POCKET, long, UP_ * 1.2, UP_ * 1.2)
side_hatch = lambda way, slide: (shut(V((0, MID, 0)) + V(way) * DEEP, way), V(slide) * 1.2)
HATCHES = {'short lab': lab_(7.0, 4), 'long lab': lab_(9.6, 7), 'living room': ends(.54, 6.26, 6.8, UP_ * 1.2, UP_ * 1.2), 'side room': ends(A0, A1, 6.0, 'swings', 'swings'), 'window': [],
    'node': ends(N0, N1, 5.0, DOWN_ * 1.2, UP_ * 1.2) + [side_hatch((1, 0, 0), BACK), side_hatch((0, 0, 1), BACK), side_hatch((-1, 0, 0), AHEAD_), side_hatch((0, 0, -1), AHEAD_)]}
ports_ = {n: [stands(n) @ along() @ p for p in PORTS[n]] for n in IDS}; told = {n: DATA['station_' + IDS[n]]['module'].get('room') for n in IDS}
for name, hatches in HATCHES.items():
    here = []
    for m, moves in hatches:
        c = stands(name) @ m @ V((0, 0, 0)); k = min(range(len(ports_[name])), key=lambda i: (ports_[name][i].translation - c).length); w = stands(name).to_3x3() @ moves if moves != 'swings' else None
        here.append({'port': k, 'in': round((ports_[name][k].translation - c).length, 3), **({'slides': [round(x, 2) + 0. for x in (w.x, w.z, -w.y)]} if w else {'swings': True})})
    here.sort(key=lambda h: h['port']); print('HATCHES', name, json.dumps(here)); had = (told[name] or {}).get('hatches')
    if not globals().get('ONLY_COUNT') and had != here: raise ValueError(f'The hatches of the {name} in parts.json are not where they are in the model.')

# The airlock's hatch to space, which is open in the pictures.
part_ = lambda v: [round(x, 2) + 0. for x in (v.x, v.z, -v.y)]; lid_ = {'at': part_(stands('side room') @ V((0, OUT_Y, SHUT))), 'slides': part_(stands('side room').to_3x3() @ V((0, ASIDE, 0))), 'radius': OUT_R}
print('LID', json.dumps(lid_)); had = (told['side room'] or {}).get('out') or {}
if not globals().get('ONLY_COUNT') and {k: had.get(k) for k in lid_} != lid_: raise ValueError('The way out of the side room in parts.json is not where it is in the model.')
for o in INSIDE['side room'].objects:
    if named(o).startswith('Wide hatch'): o.matrix_basis = T((0, -ASIDE, 0)) @ o.matrix_basis
def moves(o): return 'lid' if named(o).startswith('Wide hatch') else MOVES.get(o.name)
GONE = ('Screw', 'Hinge', 'Hinge pin')
# Each room has lamps of its own, because in the pictures each was lit as bright as it needed.
POWER = {'long lab': 1, 'short lab': 1, 'node': 1.19, 'window': 1.32, 'living room': 1.87, 'side room': 1.15}
for name, power in POWER.items():
    for kind in ('strip light', 'soft light'):
        m = bpy.data.materials[S_ + kind].copy(); m.name = f'{S_}{kind} {name}'; shader(m, 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value *= power
    for o, _ in flat(INSIDE[name], Matrix()):
        for k, m in enumerate(o.data.materials):
            if m and m.name in (S_ + 'strip light', S_ + 'soft light'): o.data.materials[k] = bpy.data.materials[f'{m.name} {name}']

PAINTS = Paints('Home', {'white': ({}, S_ + 'rack white', L_ + 'panel', S_ + 'white paint'), 'gray': ({}, S_ + 'rack gray', S_ + 'gray paint'), 'dark': ({}, S_ + 'rack dark', L_ + 'dark', L_ + 'glass', S_ + 'frame'), 'seam': ({}, S_ + 'seam'), 'padding': (dict(bump=.012, scale=60), S_ + 'padding'),
    'bag': (dict(bump=.02, scale=50), S_ + 'bag'), 'gray bag': (dict(bump=.02, scale=50), S_ + 'gray bag'), 'blue bag': (dict(bump=.02, scale=50), S_ + 'blue bag'), 'black': ({}, S_ + 'webbing', S_ + 'rubber', S_ + 'wire'), 'steel': ({}, S_ + 'steel', S_ + 'aluminum', L_ + 'metal'), 'gun': ({}, L_ + 'dark metal'),
    'poppy': ({}, S_ + 'poppy', L_ + 'poppy'), 'floor': (dict(bump=.01, scale=60), L_ + 'floor'), 'wood': ({}, S_ + 'table top'), 'paper': ({}, S_ + 'paper', L_ + 'dial'), 'yellow': ({}, S_ + 'yellow', S_ + 'gold foil'), 'teal': ({}, S_ + 'teal'), 'red': ({}, S_ + 'bottle red'), 'pouch': (dict(bump=.02, scale=40), S_ + 'pouch', S_ + 'silver foil'),
    'leaf': ({}, S_ + 'leaf'), 'young leaf': ({}, S_ + 'young leaf'), 'soil': ({}, S_ + 'soil'), 'grow light': (dict(glow=2.6), S_ + 'grow light'), 'green lamp': (dict(glow=3.), S_ + 'green lamp', L_ + 'green lamp'), 'red lamp': (dict(glow=3.), S_ + 'red lamp', L_ + 'red lamp'),
    **{f'{new} {n}': (dict(glow=glow), f'{S_}{old} {n}') for n in POWER for new, old, glow in (('strip', 'strip light', 3.6), ('lamp', 'soft light', 2.6)) if f'{S_}{old} {n}' in {m.name for o, _ in flat(INSIDE[n], Matrix()) for m in o.data.materials if m}}})
GLASS = {S_ + 'window glass': 'Crew window'}
RATIOS = {'Handle': .3, 'Corner pipe': .35, 'Strap': .25, 'Grab rail': .25, 'Grab foot': .15, 'Lead': .35, 'Switch': .4, 'Door latch': .15, 'Door label': .2, 'Slot': .3, 'Plug': .35, 'Loose cable': .35, 'Gauge': .3, 'Gauge face': .5, 'Bungee': .35, 'Fan ring': .35, 'Fan hole': .5, 'Switch light': .5, 'Tag': .3, 'Window rim': .3, 'Window band': .25, 'Window lamp': .5, 'Window glass': .5, 'Window way': .6,
    'Hatch rim': .3, 'Hatch rim band': .25, 'Rim bolt': .5, 'Hull': .5, 'Bulkhead': .4, 'Neck': .5, 'Neck lamp': .35, 'Label': .3, 'Latch': .3, 'Vent': .3, 'Food label': .3, 'Hook strip': .3, 'Crew badge': .5, 'Glove': .5, 'Glove ring': .4, 'Node rim': .35, 'Node rim band': .3, 'Node bolt': .5, 'Port wall': .4, 'Node wall': .6, 'Bag': .12, 'Buckle': .2, 'Box': .2, 'Door': .15, 'Pad': .12, 'Lamp box': .15, 'Lamp': .2, 'Pipe clip': .2,
    'Rack': .5, 'Rack side': .2, 'Rack end': .2, 'Rack post': .2, 'End panel': .2, 'Screen edge': .4, 'Screen lid': .2, 'Keys': .2, 'Key block': .3, 'Tray': .2, 'Food': .15, 'Sleeping bag': .15, 'Pillow': .12, 'Oven': .2, 'Oven door': .3, 'Oven glass': .3, 'Oven knob': .4, 'Water box': .2, 'Bin door': .2, 'Glove box': .2, 'Glove window': .3, 'Glove light': .3, 'Bench': .2, 'Bench drawer': .2, 'Bench lens': .3, 'Vise': .2, 'Camera': .2, 'Lens': .3, 'Bracket': .6, 'Bracket joint': .5,
    'Window cone': .5, 'Window seam': .4, 'Window cushion': .15, 'Window rail': .3, 'Dome rib': .4, 'Dome glass': .4, 'Dome foot': .4, 'Dome band': .3, 'Dome top ring': .4, 'Dome bolt': .5, 'Dome top glass': .5, 'Home cloth': .35, 'Home strap': .15, 'Home hoop': .2, 'Home lamp': .3, 'Home lamp box': .2, 'Net': .25, 'End ring': .35, 'End rim': .35, 'End rim band': .3, 'End glass': .5, 'Bed side': .15, 'Bed end': .15, 'Bed back': .15, 'Bed lamp': .2, 'Bed strap': .3,
    'Screen back': .4, 'Screen key': .12, 'Screen arm': .5, 'Console tube': .4, 'Console foot': .5, 'Console foot plate': .5, 'Console joint': .5, 'Panel arm': .5, 'Knob': .4, 'Knob mark': 1, 'Panel key': .12, 'Stop plate': .5, 'Stop': .5, 'Stop guard': .5, 'Control arm': .5, 'Control joint': .5, 'Control box': .15, 'Control lid': .15, 'Control boot': .5, 'Control light': .5, 'Knob stalk': .6, 'Move knob': .15, 'Move mark': .15, 'Turn stick': .5, 'Turn stick top': .15, 'Thumb button': .6, 'Thumb hat': .6, 'Trigger': .15,
    'Table edge': .4, 'Table leg': .6, 'Table top': .5, 'Bike wheel': .5, 'Drink': .5, 'Foot rail': .6, 'Curtain': 1, 'Cushion': .10, 'Way out rim': .7, 'Way out rim band': .7, 'Wide hatch': .6, 'Wide hatch rib': .2, 'Wide hatch dog': .2, 'Wide hatch pull': .3, 'Wide hatch glass': .5, 'Tether': .25, 'Tether hook': .2, 'Tether clip': .2, 'Air pipe': .4, 'Suit post': .2, 'Suit bar': .2, 'Suit clamp': .15, 'Foot plate': .2, 'Pack post': .2, 'Pack clamp': .15, 'Panel back': .3,
    'Panel': .3, 'Panel face': .2, 'Gauge hub': .5, 'Lamp bezel': .4, 'Dead signal': .5, 'Signal': .5, 'Valve plate': .5, 'Valve hub': .5, 'Valve lever': .4, 'Switch plate': .15, 'Pipe clamp': .15, 'Pipe valve': .5, 'Pipe wheel': .3, 'Pipe wheel hub': .5, 'Hose end': .4,
    'Hatch body': .30, 'Hatch seal': .2, 'Hatch rib': .2, 'Hatch port': .25, 'Hatch glass': .5, 'Hatch wheel': .2, 'Hatch spoke': .4, 'Hatch gear': .35, 'Hatch rod': .5, 'Hatch guide': .12, 'Hatch dog': .12, 'Hatch pull': .25, 'Hatch plate': .35, 'Plate bolt': .5, 'Crank hub': .4, 'Crank': .4, 'Crank knob': .5, 'Hatch rail': .25, 'Hinge leaf': .2, 'Hatch track': .6}

def eyes(name):
    """Where someone would look from at a place in this room, to tell which side of a thin sheet they see. Rooms run along z here, and y points down out of them."""
    long = DATA['station_' + IDS[name]]['length']
    def near(c):
        if name == 'node' and max(abs(c.x), abs(c.y)) > SIDE and abs(c.z - MID) < .7: return V((math.copysign(1.7, c.x), 0, MID)) if abs(c.x) > abs(c.y) else V((0, math.copysign(1.7, c.y), MID))
        if name == 'window': return V((0, 0, max(1.5, c.z)))
        return V((0, 0, c.z if c.z < .9 or c.z > long - .9 else min(max(c.z, 1.3), long - 1.3)))
    return near
SIDE = FACE - .02; PIECES = {}
for name, short in IDS.items(): PIECES[f'station_{short} room'] = ([q for q in flat(INSIDE[name], stands(name)) if not is_screen(q[0]) and named(q[0]) not in GONE and not moves(q[0])], ZERO, 0)
hatch_ = [(o, M) for o, M in flat(R['HATCH_'], Matrix()) if named(o) not in GONE]
for name, short in IDS.items():
    if HATCHES[name]: PIECES[f'station_{short} hatch'] = (hatch_, ZERO, 0)
spot_ = lambda m: stands('side room') @ PANEL_AT @ P_ @ m.translation; SIDE_ = {'lid': ZERO, 'air hand': spot_(R['GAUGE']), 'valve lever': spot_(R['VALVE']), 'signal go': ZERO, 'signal stop': ZERO}
for what, pivot in SIDE_.items(): PIECES[f'station_side_room {what}'] = ([q for q in flat(INSIDE['side room'], stands('side room')) if moves(q[0]) == what], pivot, 0)
light_ = lighten(PIECES, RATIOS, (), 1.); shelf = bpy.data.scenes.new('Station rooms for the game'); made = {}
for n, (found, _, _) in PIECES.items():
    count = collections.Counter()
    for o, _ in found: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, 0].polygons)
    if 'hatch' not in n or 'node' in n: print('MOST', n, sum(count.values()), dict(count.most_common(30)), flush=True)
if globals().get('ONLY_COUNT'): raise SystemExit
for name, short in IDS.items():
    for what in ('room', 'hatch'):
        n = f'station_{short} {what}'
        if n in PIECES: made[n] = join(n, PIECES[n][0], ZERO, 0, light_, PAINTS, shelf, GLASS, (0, 0), True, (), eyes(name) if what == 'room' else None)
side_ = {what: join(f'station_side_room {what}', *PIECES[f'station_side_room {what}'][:2], 0, light_, PAINTS, shelf, GLASS, (0, 0), 'signal' not in what, ()) for what in SIDE_}; glows_ = [side_['signal go'], side_['signal stop']]; more_ = [o for o in side_.values() if o not in glows_]

def screens(name):
    """The displays, which keep where their pictures go."""
    found = [q for q in flat(INSIDE[name], stands(name)) if is_screen(q[0])]
    if not found: return
    b = bmesh.new(); mats = []; uv = b.loops.layers.uv.new('Picture')
    for o, place in found:
        n = 'Screen ' + o.data.materials[0].name[len(S_ + 'display '):]; n in mats or mats.append(n); layer = o.data.uv_layers[0].data
        for p in o.data.polygons:
            f = b.faces.new([b.verts.new(TURN @ (place @ o.data.vertices[i].co)) for i in p.vertices]); f.material_index = mats.index(n)
            for loop, i in zip(f.loops, p.loop_indices): loop[uv].uv = layer[i].uv
    me = bpy.data.meshes.new('Screens'); b.to_mesh(me); b.free(); [me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n)) for n in mats]; o = bpy.data.objects.new('Screens', me); shelf.collection.objects.link(o); print('PIECE', name, 'screens', mats); return o

class Solid:
    """Simple closed shapes in a room's own axes, as one mesh. Someone who floats is a ball, so nothing needs to be exact."""
    def __init__(self, name): self.name, self.b = name, bmesh.new(); self.to = TURN @ stands(name)
    def add(self, points, faces_): v = [self.b.verts.new(self.to @ V(p)) for p in points]; [self.b.faces.new([v[i] for i in f]) for f in faces_]
    def box(self, low, high, at=Matrix()): self.add([at @ V((x, y, z)) for x in (low[0], high[0]) for y in (low[1], high[1]) for z in (low[2], high[2])], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    def turn(self, outline, at=None, n=48):
        """An outline of (radius, along) points, turned round the room's length or round another place's z."""
        at = at or along(); k = len(outline); self.add([at @ V((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z)) for r, z in outline for i in range(n)], [(j * n + i, j * n + (i + 1) % n, (j + 1) % k * n + (i + 1) % n, (j + 1) % k * n + i) for j in range(k) for i in range(n)])
    def arc(self, r0, r1, a, b, gap, n=48):
        """A round wall, open for so many degrees to both sides of straight down."""
        if not gap: return self.turn([(r0, a), (r0, b), (r1, b), (r1, a)])
        w = n + 1; turns = [math.radians(-90 + gap + (360 - 2 * gap) * k / n) for k in range(w)]
        self.add([(r * math.cos(t), y, r * math.sin(t)) for r, y in ((r0, a), (r0, b), (r1, b), (r1, a)) for t in turns], [(j * w + k, j * w + k + 1, (j + 1) % 4 * w + k + 1, (j + 1) % 4 * w + k) for j in range(4) for k in range(n)] + [tuple(j * w for j in range(4)), tuple(j * w + n for j in range(4))])
    def ends(self, a, b, long, r=2.0): self.turn([(PORT, 0), (PORT, a), (r, a), (r, 0)]); self.turn([(PORT, b), (PORT, long), (r, long), (r, b)])
    def corners(self, a, b):
        for k in range(4): self.box((1.38, a, -.3), (1.7, b, .3), turned('Y', 45 + 90 * k))
    def done(self):
        bmesh.ops.recalc_face_normals(self.b, faces=self.b.faces); me = bpy.data.meshes.new('Solid'); self.b.to_mesh(me); self.b.free(); me.materials.append(bpy.data.materials.get('Ship solid') or bpy.data.materials.new('Ship solid')); o = bpy.data.objects.new('Solid', me); shelf.collection.objects.link(o); print('PIECE', self.name, 'solid', len(me.polygons)); return o
def solid(name):
    s_ = Solid(name); w = FACE - .02
    if 'lab' in name:
        (a, b), long = [(stands(name).inverted() @ stands(name) @ m).translation.y for m, _ in HATCHES[name]], DATA['station_' + IDS[name]]['length']; a, b = a - .036, b + .036; s_.ends(a, b, long); s_.corners(a, b)
        for x0, x1 in ((-1.7, -w), (w, 1.7)): s_.box((x0, a, -1.7), (x1, b, 1.7)); s_.box((-1.7, a, x0), (1.7, b, x1))
    elif name == 'node':
        s_.ends(N0, N1, 5.0); s_.corners(N0, N1)
        for way in ((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1)): s_.turn([(HOLE, w), (HOLE, DEEP), (PORT, DEEP), (PORT, 2.4), (1.0, 2.4), (1.0, 1.4), (1.5, 1.4), (1.5, w)], T((0, MID, 0)) @ V(way).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    elif name == 'window': s_.turn([(PORT, 0), (PORT, .47), (1.10, .86), (1.17, .95), (1.17, 1.70)] + [(1.22 * math.cos(math.radians(a)), 1.70 + 1.02 * math.sin(math.radians(a))) for a in range(8, 88, 8)] + [(.01, 2.73), (.01, 3.1), (1.9, 3.1), (1.9, 0)]); s_.box((-.62, 1.0, -1.25), (.62, 1.42, -.80))
    elif name == 'living room':
        s_.turn([(PORT, 0), (PORT, .54)] + [(fat(x) * .925, x + .30) for x in [.24 + 5.72 * k / 16 for k in range(17)]] + [(PORT, 6.26), (PORT, 6.8), (3.4, 6.8), (3.4, 0)]); y = CX + .30; s_.box((-2.1, y - 1.7, FLOOR - .4), (2.1, y + 1.7, FLOOR)); s_.box((-.55, y - .9, FLOOR + .90), (.55, y + .9, FLOOR + .98)); s_.box((-.15, y - .15, FLOOR), (.15, y + .15, FLOOR + .92)); s_.box((-.7, y - 1.15, 1.98), (.7, y + 1.15, 2.7)); s_.box((-1.55, y + .75, FLOOR), (-1.05, y + 1.8, FLOOR + 1.1))
        for x0, x1 in ((-2.7, -1.95), (1.95, 2.7)): [s_.box((x0, y + e * 1.02 - .44, -.62), (x1, y + e * 1.02 + .44, 1.34)) for e in (-1, 1)]
    else:
        # The round wall and the floor leave the way out open, which has a wall of its own.
        for a, b in ((0, A0), (A1, 6.0)): s_.turn([(PORT, a), (PORT, b), (2.1, b), (2.1, a)])
        for a, b, gap in ((A0, 1.15, 0), (1.15, 2.95, 36), (2.95, A1, 0)): s_.arc(1.53, 2.1, a, b, gap)
        s_.turn([(OUT_R, -LOW_), (OUT_R, 2.1), (1.35, 2.1), (1.35, -LOW_)], T((0, OUT_Y, 0)) @ turned('X', 180)); s_.box((-1.3, A0, LOW_ - .4), (1.3, 1.25, LOW_)); s_.box((-1.3, 2.85, LOW_ - .4), (1.3, A1, LOW_))
        s_.box((-1.2, A0, HIGH_), (1.2, A1, HIGH_ + .3)); s_.box((-1.5, 3.10, LOW_), (-.72, 4.85, .80)); s_.box((1.0, 3.05, LOW_), (1.5, 4.85, .50)); s_.box((-1.5, 1.68, -.35), (-1.22, 2.42, .55)); s_.box((1.2, 1.7, -.5), (1.5, 2.4, .1))
    return s_.done()

rooms_ = {n: made[f'station_{s} room'] for n, s in IDS.items()}; hung = {n: made[f'station_{s} hatch'] for n, s in IDS.items() if HATCHES[n]}
for o in list(rooms_.values()) + list(hung.values()) + more_: shade([o], [o], GLASS, 40, 60., 0.)
for o in glows_: shade([o], [], GLASS, 0)
# Far enough apart that no room's lamps reach another. Its hatch hangs a bit inside it, or its shadow would stay behind when it opens.
for k, (n, o) in enumerate(rooms_.items()):
    o.location = (30 * k, 0, 0)
    if n in hung: hung[n].matrix_world = T((30 * k, 0, 0)) @ TURN @ stands(n) @ T(V((0, .35, 0))) @ HATCHES[n][0][0] @ TURN.inverted()
at_ = rooms_['side room'].location; off_ = {side_[n]: TURN.to_3x3() @ stands('side room').to_3x3() @ V((.17, 0, 0)) for n in ('air hand', 'valve lever')}  # Away from the dial, or their color stains it.
for o in more_: o.location += at_ + off_.get(o, ZERO)
solids_ = {n: solid(n) for n in IDS}; seen_ = {}
def often(o):
    """How many times each face of a room is seen by someone who looks round from 200 places where they could float. A hatch is seen from both sides."""
    if o in hung.values() or o in more_: return [1000 * p.area for p in o.data.polygons]
    if o not in seen_:
        import random; random.seed(1); me, walls = o.data, solids_[next(n for n in rooms_ if rooms_[n] == o)].data; clear_ = {i for i, m in enumerate(me.materials) if m.name in GLASS.values()}
        numbers = [p.index for p in me.polygons if p.material_index not in clear_]; tree = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(me.polygons[i].vertices) for i in numbers]); shapes = BVHTree.FromPolygons([v.co for v in walls.vertices], [tuple(p.vertices) for p in walls.polygons])
        low, high = ([f(v.co[i] for v in me.vertices) for i in range(3)] for f in (min, max)); count, eyes_ = [0] * len(me.polygons), 0
        for _ in range(200000):
            e = V([random.uniform(a, b) for a, b in zip(low, high)]); hits = [(shapes.ray_cast(e, V(w)), V(w)) for w in ((1, .01, .02), (-1, .01, .02), (.01, 1, .02), (.01, -1, .02), (.01, .02, 1), (.01, .02, -1))]
            # Out of the open ends of the ports there's nothing, and from in a wall the first thing out is a back.
            if shapes.find_nearest(e)[3] < .25 or any(h[1] and h[1].dot(w) > 0 for h, w in hits) or sum(h[0] is None for h, _ in hits) > 1: continue
            eyes_ += 1
            for k in range(2500):
                z = 1 - 2 * (k + .5) / 2500; a = 2.39996 * k + eyes_; r = math.sqrt(1 - z * z); i = tree.ray_cast(e, V((r * math.cos(a), r * math.sin(a), z)))[2]
                if i is not None: count[numbers[i]] += 1
            if eyes_ == 200: break
        print('SEEN', o.name, 'from', eyes_, 'places', sum(c > 0 for c in count), 'of', len(count), 'faces', flush=True); seen_[o] = count
    return seen_[o]
bake(list(rooms_.values()) + list(hung.values()) + more_, shelf, 'Station rooms lamps', SIZE, BAKES, often=often); out_ = []
for o in more_: o.location -= at_ + off_.get(o, ZERO)
out_ += side_.values()
for n, short in IDS.items():
    rooms_[n].location = ZERO; out_.append(rooms_[n])
    for (m, _), p in zip(HATCHES[n], [min(range(len(ports_[n])), key=lambda i: (ports_[n][i].translation - stands(n) @ m.translation).length) for m, _ in HATCHES[n]]):  # The same hatch at every port, seen from its middle.
        c = bpy.data.objects.new(f'station_{short} hatch {p}', hung[n].data.copy()); at = stands(n) @ m; c.data.transform(TURN @ T(-at.translation) @ at @ TURN.inverted()); shelf.collection.objects.link(c); c.location = TURN @ at.translation; out_.append(c)
    for what, o in (('screens', screens(n)), ('solid', solids_[n])):
        if o: o.name = f'station_{short} {what}'; shade([o], [], GLASS, 0); out_.append(o)
for o in hung.values(): bpy.data.objects.remove(o)
write(shelf, out_, 'Station rooms', PAINTS, 'Station rooms lamps'); print('ALL', sum(len(p.vertices) - 2 for o in out_ for p in o.data.polygons), 'triangles')
