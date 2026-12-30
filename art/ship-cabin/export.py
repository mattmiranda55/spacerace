"""Builds the large ship's crew section, makes it light enough for the game, and saves it for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
The outside of the ship, with its windows and outer door, is in art/outer-banks/heavy_parts.py. Heights are from the main floor, half a meter above the bottom of crew_deck_96."""
if 'SIZE' not in globals(): SIZE, BAKES = 3072, 512  # BAKES = 0 keeps the light that was baked before.
exec(compile(open(ROOT + 'art/ship-cabin/build.py').read(), 'build.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
C = KIND
# Nobody sits in the seats here, so the straps lie loose.
for o in list(bpy.data.collections[C + 'seats'].objects): bpy.data.objects.remove(o, do_unlink=True)
INTO = bpy.data.collections[C + 'seats']; PLACES = [(T(at(a, HIPS_AT, HIPS_Z)) @ turned('Z', a + 90) @ turned('X', TILT), T(at(a, HIPS_AT, DECK)) @ turned('Z', a + 90)) for a in (-131, -98.5, -81.5, -49)]
for i, (P, floor) in enumerate(PLACES): ship_seat(P, floor, SEATS[i][3], None, RESTING[i])
# The airlock's upper hatch shuts the way down to the cargo bay. The rest of it is in art/ship-bay/airlock_export.py.
LOCK = alone('art/ship-bay/room.py'); LID_AT = LOCK['hatch'](.01, 0); LID_PIN = LID_AT @ LOCK['PIN']; K = 'Airlock '
piece('lid feet')
for x in (-.095, .095): block('Hinge foot', (.045, .09, .06), dark_metal, at=(x, LOCK['PIN'].y, .05), r=.008)

GLASS = {}; A, S = 'Cabin ', C
PAINTS = Paints('Ship', {
    'white': ({}, S + 'panel', K + 'panel', S + 'seat white', A + 'white panel', S + 'cut wall', S + 'joint'), 'frame': ({}, S + 'window frame', S + 'handle black', A + 'black', A + 'panel board', A + 'button block'), 'dark': ({}, S + 'seat dark', K + 'glass', A + 'panel housing', A + 'panel ledge', A + 'case'),
    'floor': (dict(bump=.01, scale=60), S + 'floor', K + 'floor'), 'floor ring': (dict(bump=.01, scale=60), S + 'floor ring'), 'metal': (dict(rough=.32), S + 'rail', K + 'metal', A + 'steel', A + 'brass'), 'dark metal': ({}, S + 'dark metal', K + 'dark metal', K + 'dark'), 'worktop': ({}, S + 'worktop'),
    'poppy': ({}, S + 'poppy', K + 'poppy', S + 'seat knob', A + 'orange'), 'bedding': (dict(bump=.02, scale=90), S + 'bedding'), 'dark cloth': (dict(bump=.02, scale=90), S + 'dark cloth', S + 'soft side'), 'cushion': (dict(bump=.02, scale=90), S + 'soft cushion'), 'slate': (dict(bump=.02, scale=90), S + 'seat slate pad'),
    'strap': ({}, S + 'harness'), 'webbing': ({}, S + 'webbing'), 'label': ({}, S + 'seat label'), 'rack': ({}, S + 'rack face'), 'quilt': (dict(bump=.012, scale=80), S + 'insulation'), 'bag': (dict(bump=.02, scale=90), S + 'bag'), 'gray bag': (dict(bump=.02, scale=90), S + 'gray bag'),
    'duct': ({}, S + 'duct'), 'cable': ({}, S + 'cable'), 'light cable': ({}, S + 'light cable'), 'bottle': ({}, S + 'bottle'), 'light': (dict(glow=3.4), S + 'strip light', S + 'dome lamp'), 'low light': (dict(glow=2.2), S + 'low light')})
def is_screen(o): return bool(o.data.materials) and ' display ' in o.data.materials[0].name
ROOMS = ('hull', 'window frames', 'lights', 'lid feet', 'way down', 'counter', 'table', 'deck', 'deck rail', 'ladder', 'seats', 'screens', 'lockers', 'beds', 'washroom', 'way in', 'port ring', 'dome frame', 'dome padding', 'dome panels', 'dome lamps', 'dome climb', 'dome bags', 'dome wires', 'ribs', 'insulation', 'ducts', 'racks', 'stowage', 'worktop things', 'handholds', 'floor', 'safety', 'bed things')
GONE = ('Window glass', 'Shaft', 'Way down side', 'Way down step', 'Panel screw', 'Floor joint seam')
inside_ = [q for n in ROOMS for q in things(C + n) if named(q[0]) not in GONE and not (q[0].data.materials[0] and q[0].data.materials[0].name == C + 'window glass')]; screens_ = [q for q in inside_ if is_screen(q[0])]; inside_ = [q for q in inside_ if not is_screen(q[0])]
door_ = [q for q in things(C + 'hatch door') if named(q[0]) != 'Door glass']; ZERO = V((0, 0, 0))
PIECES = {'Cabin': (inside_, ZERO, 0), 'Hatch': (door_, PIN, 0), 'Lid': ([(o, LID_AT @ M) for o, M in things(K + 'hatch')], LID_PIN, 0)}
RATIOS = {'Soft cushion': .045, 'Insulation': .16, 'Dome rib': .10, 'Rib bolt': .06, 'Dome ring': .12, 'Hull': .45, 'Duct': .16, 'Floor joint': .10, 'Handhold': .16, 'Net': .35, 'Rack handle': .16, 'Strap': .20, 'Shoulder strap': .12, 'Lap strap': .12, 'Middle strap': .15, 'Cable run': .3, 'Gauge': .15, 'Window bolt': .25, 'Window frame': .5, 'Duct clamp': .15, 'Cable': .3, 'Cove light': .25, 'Dome light': .25, 'Low light': .3, 'Cove lip': .4, 'Dome hatch': .4, 'Rail': .5, 'Rail middle': .4, 'Rail foot': .25,
    'Wall ring': .5, 'Table edge': .25, 'Counter light': .2, 'Counter edge': .3, 'Bed light': .15, 'Foot loop': .25, 'Rack slot': .5, 'Switch': .3, 'Switch light': .3, 'Lightening hole': .12, 'Bucket rivet': .3, 'Shoe bolt': .3, 'Grab handle': .3, 'Bucket side': .4, 'Console knob': .3, 'Seat box': .5, 'Calf pad': .3, 'Calf plate': .3, 'Back plate': .3, 'Head box': .3, 'Head side': .2, 'Head cap': .3, 'Arm pad': .3, 'Foot plate': .3, 'Damper': .4, 'Damper body': .4, 'Belt reel': .3, 'Catapult tube': .3, 'Buckle': .3, 'Buckle knob': .3,
    'Ladder rail': .4, 'Oxygen band': .2, 'Oxygen bottle': .3, 'Bottle band': .2, 'Fire bottle': .3, 'Fire hose': .3, 'Bed strap': .3, 'Bag tag': .3, 'Bag': .3, 'Panel pull': .25, 'Way in handhold': .3, 'Way down lip': .4, 'Smoke alarm': .3, 'Stool foot': .3, 'Table foot': .4, 'Stool leg': .4, 'Hand rail': .4, 'Abort handle': .4, 'Knob': .4, 'Button block': .5, 'Vent': .4, 'Worktop rail': .3, 'Shelf edge': .3, 'Port ring': .4, 'Main floor': 1, 'Deck lip': .4,
    'Rail shoe': .15, 'Handhold foot': .12, 'Rack box': .3, 'Cross bar': .2, 'Cable clip': .12, 'Seat rail': .2, 'Front foot': .15, 'Kit strap': .2, 'Kit pack': .3, 'Strap slider': .12, 'Lamp box': .3, 'Lamp face': .2, 'Ladder step': .3, 'Dome panel': .4, 'Foot grip': .3, 'Bed': .4, 'Counter box': .5,
    'Door wheel': .3, 'Door port': .4, 'Door bolt': .4, 'Door hub': .4, 'Door hinge': .5, 'Door link': .5, 'Hinge arm': .5, 'Plug': .4, 'Lead': .5, 'Pipe': .5, 'Rack latch': .3, 'Rack label': .5, 'Hatch body': .35, 'Hatch seal': .3, 'Hatch rib': .3, 'Hatch port': .3, 'Hatch glass': .5, 'Hatch wheel': .25, 'Hatch spoke': .4, 'Hatch gear': .4, 'Hatch rod': .6, 'Hatch guide': .12, 'Hatch dog': .12, 'Hatch pull': .3, 'Hatch plate': .4, 'Plate bolt': .5, 'Crank hub': .4, 'Crank': .4, 'Crank knob': .5, 'Hatch rail': .3, 'Hinge leaf': .2, 'Hinge pin': .6, 'Hinge foot': .2, 'Galley latch': .3, 'Galley door': .4}
light_ = lighten(PIECES, RATIOS, (), 1.); shelf = bpy.data.scenes.new('Ship cabin for the game'); made = {}
import bmesh, collections
for o, _ in pick(inside_, 'Hull'):  # Nobody sees the back of the wall, which is just under the ship's skin.
    me = light_[o.name, 0]; b = bmesh.new(); b.from_mesh(me); middles = [(f, f.calc_center_median()) for f in b.faces]; bmesh.ops.delete(b, geom=[f for f, c in middles if math.hypot(c.x, c.y) > 4.72 or c.z > 7.3 or c.z < -.1], context='FACES'); b.to_mesh(me); b.free()
count = collections.Counter()
for o, _ in inside_: count[named(o)] += sum(len(p.vertices) - 2 for p in light_[o.name, 0].polygons)
print('MOST', dict(count.most_common(30)), flush=True)
def eyes(c):
    """On the deck, or on the floor."""
    if c.z > DECK - .05 and c.y < -EDGE: return V((max(-3, min(3, c.x)) * .5, -2.6, DECK + 1.3))
    return V((c.x * .45, c.y * .45, min(max(c.z, .4), 2.0) if c.z < 2.6 else 3.4))
for name, (objects, pivot, far) in PIECES.items(): made[name] = join(name, objects, pivot, far, light_, PAINTS, shelf, GLASS, (0, 0), True, (), eyes)

def flat_piece(name, found, keep_uv):
    """Things as they are, each with its own material. The displays keep where their pictures go."""
    b = bmesh.new(); mats = []; uv = b.loops.layers.uv.new('Picture') if keep_uv else None
    for o, place in found:
        n = 'Screen ' + o.data.materials[0].name.split(' display ')[1] if keep_uv else 'Ship solid'; n in mats or mats.append(n); layer = o.data.uv_layers[0].data if keep_uv else None; verts = [b.verts.new(TURN @ (place @ v.co)) for v in o.data.vertices]
        for p in o.data.polygons:
            f = b.faces.new([verts[i] for i in p.vertices]); f.material_index = mats.index(n)
            if keep_uv:
                for loop, i in zip(f.loops, p.loop_indices): loop[uv].uv = layer[i].uv
    me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); [me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n)) for n in mats]; o = bpy.data.objects.new(name, me); shelf.collection.objects.link(o); print('PIECE', name, sum(len(p.vertices) - 2 for p in me.polygons), mats); return o

# What to bump into on foot: simple shapes, so nobody gets stuck on a strap. The steps of the ladder aren't here, because climbing it is a move of its own.
def shell_part(r, z0, z1, a0, a1, n=48, out_=False):
    v = [at(a0 + (a1 - a0) * k / n, r, z) for z in (z0, z1) for k in range(n + 1)]; f = [(k, k + 1, n + k + 2, n + k + 1) for k in range(n)]; return v, [q if out_ else q[::-1] for q in f]
def solid_sector(name, r0, r1, a0, a1, z0, z1): return sector(name, r0, r1, a0, a1, z0, z1, metal)
piece('solid'); half_door = math.degrees(HATCH[2][0] / 2 / IN); top_ = HATCH[1] + HATCH[2][1] / 2
lathe('Solid floor', [(.0005, 0), (IN + .4, 0), (IN + .4, -.3), (.0005, -.3)], metal, 64, closed=True)
solid_sector('Solid wall', IN - .04, IN + .4, HATCH[0] + half_door, HATCH[0] + 360 - half_door, -.1, 7.0); solid_sector('Solid over the door', IN - .04, IN + .4, HATCH[0] - half_door, HATCH[0] + half_door, top_, 7.0)
solid_sector('Solid deck', EDGE, IN, A0, A1, DECK - THICK, DECK); lathe('Solid rail', [(.0005, 0), (.80, 0), (.80, 1.0), (.0005, 1.0)], metal, 32)
gap_ = [math.degrees(math.asin(min(1, x))) for x in (.36 / 2.2, )]
for x0, x1 in ((EDGE + .03, abs(LADDER_X) - .36), (abs(LADDER_X) + .36, IN)): o = block('Solid deck rail', (x1 - x0, .06, 1.1), metal, at=(-(x0 + x1) / 2, at(A0 + 2, (x0 + x1) / 2).y, DECK + .55))
solid_sector('Solid deck rail', EDGE + .03, EDGE + .09, A0 + 2, A1 - 2, DECK, DECK + 1.1); block('Solid deck rail', (IN - EDGE, .06, 1.1), metal, at=((IN + EDGE) / 2, at(A1 - 2, 3).y, DECK + .55))
solid_sector('Solid counter', 3.84, IN, 35, 145, 0, .93); solid_sector('Solid table', 2.38, 3.0, 62, 118, 0, .76); solid_sector('Solid lockers', 1.58, 2.2, -122, -58, 0, TOP); solid_sector('Solid beds', 3.52, IN, -175, -110, 0, TOP); solid_sector('Solid washroom', 3.10, IN, -69, -42, 0, TOP)
for i, (P, floor) in enumerate(PLACES): block('Solid seat', (.72, 1.12, 1.35), metal, place=floor, at=(0, .04, .68))  # Someone just fits between its back and the rail.
block('Solid panel', (1.7, .35, 1.5), metal, at=(0, -3.62, DECK + .75))
for q in things(C + 'racks'): pass
boxes_ = {}
for n in ('racks', 'safety'):  # What stands against the wall, each as the piece of a ring it fills.
    for o, M in things(C + n):
        if named(o) in ('Rack body', 'Rack side', 'Rack face', 'Oxygen bottle', 'Rack'): boxes_.setdefault((n, round(math.degrees(math.atan2((M @ V(o.bound_box[0])).y, (M @ V(o.bound_box[0])).x)) / 30)), []).extend(M @ V(p) for p in o.bound_box)
for (n, _), pts in boxes_.items():
    a_ = [math.degrees(math.atan2(p.y, p.x)) for p in pts]; a_ = [x + 360 if max(a_) - min(a_) > 180 and x < 0 else x for x in a_]; solid_sector('Solid ' + n, min(math.hypot(p.x, p.y) for p in pts), IN, min(a_), max(a_), 0, max(p.z for p in pts))
    print('SOLID', n, round(min(a_)), round(max(a_)), round(min(math.hypot(p.x, p.y) for p in pts), 2))
bpy.context.view_layer.update(); solid_ = flat_piece('Solid', [(o, o.matrix_world.copy()) for o in bpy.data.collections[C + 'solid'].objects], False)
if not globals().get('COUNT'):
    lit = [made['Cabin'], made['Hatch'], made['Lid']]; shade(lit, lit, GLASS, 48, 60., 0.); bake(lit, shelf, 'Ship cabin lamps', SIZE, BAKES, [bulb(shelf, (0, 0, -1.3), 25)]); made['Screens'] = flat_piece('Screens', screens_, True); shade([solid_], [], GLASS, 0)
    write(shelf, [*made.values(), solid_], 'Ship cabin', PAINTS, 'Ship cabin lamps')
print('PLACES seats', [tuple(round(x, 4) for x in P.translation) for P, _ in PLACES], 'turn', TILT, 'pin', tuple(PIN), 'ladder', LADDER_X, slope(0), slope(DECK), 'panel', tuple(V((0, -3.44, DECK + 1.27))))
