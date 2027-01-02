"""Builds the crew capsule with its cabin, opens a real way in, makes it light enough for the game, and saves it for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
Heights are from the cabin's floor. The trunk's foot is 4.55 m below it."""
import time
if 'SIZE' not in globals(): SIZE, BAKES = 4096, 512  # BAKES = 0 keeps the light that was baked before, for a change that nobody in the cabin sees.
SCENE, KIND, HERE = 'Crew cabin', 'Cabin ', ROOT + 'art/crew-cabin/'
def step(name): exec(compile(open(HERE + name + '.py').read(), name + '.py', 'exec'), globals()); print(name, 'built', flush=True)
for name in ('kit', 'shell', 'niche', 'seats'): step(name)
CREW = (); STICKS = [1 if x > 0 else -1 for x, *_ in SEATS]; BODIES = [None] * 4  # Nobody sits in them here. crew.py takes minutes.
for name in ('place_seats', 'cargo', 'screens', 'outside', 'docking', 'trunk', 'way_out'): step(name)
exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
C = KIND

# The way in. The skin's opening is larger than the cabin wall's, and the door is what was cut out of both, a little smaller.
def hole(w0, w1, z0, z1, r, less=0.): return [(p.x, p.y) for p in rounded([(-w0 / 2 + less, z0 + less, 0), (w0 / 2 - less, z0 + less, 0), (w1 / 2 - less, z1 - less, 0), (-w1 / 2 + less, z1 - less, 0)], r, 10)]
def body(name, *collections): return next(o for c in collections for o in bpy.data.collections[C + c].objects if o.name.split('.')[0] == name)
skin_, wall_ = body('Skin', 'outside'), body('Shell', 'shell'); INTO = bpy.data.collections.get(C + 'hatch') or piece('hatch')
OUTLINES = {'skin': (1.0, .94, .36, 1.70, .20), 'wall': (.80, .80, .52, 1.54, .16)}; leaf = []
def kept(o, tool):
    c = bpy.data.objects.new('Hatch leaf', o.data.copy()); INTO.objects.link(c); c.matrix_world = o.matrix_world; b = c.modifiers.new('Keep', 'BOOLEAN'); b.object = tool; b.operation = 'INTERSECT'; b.solver = 'EXACT'; b.material_mode = 'TRANSFER'
    scene().view_layers[0].update(); me = bpy.data.meshes.new_from_object(c.evaluated_get(bpy.context.evaluated_depsgraph_get())); c.modifiers.clear(); c.data = me; bpy.data.objects.remove(tool, do_unlink=True); me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(35)); return c
for o, which, m in ((skin_, 'skin', gray), (wall_, 'wall', dark)):
    leaf.append(kept(o, prism('Tool', hole(*OUTLINES[which], less=.007), -2.6, -1.0, m))); carve(o, [prism('Tool', hole(*OUTLINES[which]), -2.6, -1.0, m)])
# Between the skin and the wall there's a hand's width of nothing, so the door and the doorway each get a collar.
ring_out, ring_in = hole(*OUTLINES['skin']), hole(*OUTLINES['wall']); radius_at = lambda x, z, off: -math.sqrt(max(radius(z) ** 2 - x * x, .01)) + off
def collar(name, a, b, off_a, off_b, m):
    n = len(a); o = thing(name, [(x, radius_at(x, z, off_a), z) for x, z in a] + [(x, radius_at(x, z, off_b), z) for x, z in b], [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)], m); return o
frame_in = collar('Hatch frame', ring_out, ring_in, .012, .040, dark); door_back = collar('Hatch leaf', hole(*OUTLINES['skin'], less=.007), hole(*OUTLINES['wall'], less=.007), .016, .036, gray); leaf.append(door_back)
for o in [o for o in bpy.data.collections[C + 'outside'].objects if named(o) in ('Handle cup', 'Handle')]: leaf.append(o)
for o in [o for o in bpy.data.collections[C + 'hatch'].objects if named(o) in ('Lever hub', 'Lever', 'Lever grip', 'Arrow', 'Arrow tip')]: leaf.append(o)

# The cover over the parachutes comes off, and there's a bay behind it. The cabin's ceiling is in the way low down, so the bay only gets deep above that.
COVER = lambda less=0.: hole(1.10, .74, 1.84, 2.66, .08, less); INTO = bpy.data.collections.get(C + 'cover') or piece('cover'); cloth_ = paint('bag', '#8d8571', .9, edge=0)
for o in list(bpy.data.collections[C + 'outside'].objects):
    if named(o) == 'Cover gap' or named(o) == 'Rivet' and o.matrix_world.translation.y < 0 and o.matrix_world.translation.z > 1.8: bpy.data.objects.remove(o, do_unlink=True)
lid = kept(skin_, prism('Tool', COVER(.006), -2.6, -1.0, gray)); lid.name = 'Cover lid'
carve(skin_, [prism('Tool', COVER(), -2.6, -1.0, gray)]); INTO = bpy.data.collections[C + 'outside']
deep_at = lambda z: next(y0 + (y1 - y0) * (z - z0) / (z1 - z0) for (z0, y0), (z1, y1) in zip(BAY, BAY[1:]) if z <= z1); BAY = [(1.80, -1.53), (2.13, -1.47), (2.32, -1.17), (2.70, -1.10)]
rim = COVER(); n_ = len(rim); thing('Bay', [(x, radius_at(x, z, .004), z) for x, z in rim] + [(x * .96, deep_at(z), z) for x, z in rim], [(k, (k + 1) % n_, (k + 1) % n_ + n_, k + n_) for k in range(n_)], gray, smooth=30)
right = sorted([(x * .96, z) for x, z in rim if x > 0], key=lambda q: q[1]); right = [q for k, q in enumerate(right) if not k or q[1] - right[k - 1][1] > 1e-4]; levels = sorted({z for _, z in right} | {2.13, 2.32}); half_at = lambda z: next(a[0] + (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) for a, b in zip(right, right[1:]) if z <= b[1] + 1e-9)
thing('Bay back', [(s_ * half_at(z), deep_at(z), z) for z in levels for s_ in (-1, 1)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(len(levels) - 1)], gray, smooth=30)
for x, y, z, w, d, h in ((-.18, -1.33, 2.43, .32, .24, .26), (.17, -1.32, 2.42, .30, .24, .24), (0, -1.575, 1.99, .74, .09, .20)): block('Empty bag', (w, d, h), cloth_, place=Matrix.Translation((x, y, z)), r=.04)

# The nose cap's hinge: a bracket on the collar, and two plates that turn with the cap. The ram between them is a meter long, and the game sets its length. They're shaped for the cap this far open, and the game swings it on to 150.
CAP_TURNS = 104; opened = Matrix.Translation(pin) @ Matrix.Rotation(math.radians(-CAP_TURNS), 4, 'X') @ Matrix.Translation(-pin); foot = V((0, .90, Z + .06)); tip = opened @ V((0, .86, Z + .10)); SIDE = Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Diagonal((1, -1, 1, 1)); RAM = foot + V((0, 0, .04)), (foot + tip) / 2 + V((0, .04, .10))
piece('cap foot')
for k in (-1, 1): prism('Cap arm', rounded([(foot.y - .06, foot.z), (foot.y + .10, foot.z), (pin.y + .055, pin.z - .02), (pin.y + .055, pin.z + .075), (pin.y - .05, pin.z + .11)], .025, 5), k * .130 - .012, k * .130 + .012, black, place=SIDE)
rod('Cap motor', pin + V((-.17, 0, .03)), pin + V((.17, 0, .03)), .045, metal, 32)
piece('cap plates')
for k in (-1, 1): prism('Cap arm', rounded([(pin.y - .05, pin.z + .0), (pin.y + .065, pin.z - .02), (tip.y + .02, tip.z + .06), (tip.y - .06, tip.z - .02), (pin.y - .06, pin.z + .12)], .025, 5), k * .102 - .012, k * .102 + .012, black, place=opened.inverted() @ SIDE)
piece('cap ram'); rod('Cap ram', (0, 0, 0), (0, 0, 1), .022, steel, 18)

O = C + 'outer '
PAINTS = Paints('Capsule', {
    'white': ({}, C + 'white panel', C + 'seat shell', C + 'number plate', C + 'locker door'), 'dark': ({}, C + 'dark panel', C + 'panel ledge', C + 'panel housing', C + 'case'), 'black': ({}, C + 'black', C + 'panel board', C + 'button block', C + 'wing', C + 'carbon'),
    'pad': (dict(bump=.012, scale=80), C + 'wall padding'), 'cloth': (dict(bump=.02, scale=90), C + 'black cloth'), 'slate': (dict(bump=.02, scale=90), C + 'slate cloth'), 'strap': ({}, C + 'strap', C + 'canvas', C + 'piping', C + 'bag'), 'steel': (dict(rough=.3), C + 'steel'), 'brass': ({}, C + 'brass'),
    'rubber': ({}, C + 'rubber'), 'orange': ({}, C + 'orange', C + 'outside rail'), 'seam': ({}, C + 'seam', C + 'label'), 'light': (dict(glow=3.4), C + 'light', C + 'soft light'), 'tunnel light': (dict(glow=2.6), C + 'tunnel lamp'), 'gray': ({}, C + 'hatch gray'), 'glass': ({}, C + 'hatch glass'),
    'skin': (dict(streak=.06), O + 'white', C + 'trunk inside', C + 'flag white'), 'skin black': ({}, O + 'black', C + 'soot', C + 'solar cell', C + 'engine bell', C + 'heat tile'), 'skin gray': ({}, O + 'gray', C + 'cell line'), 'skin red': ({}, O + 'red', C + 'flag red'), 'skin metal': ({}, O + 'metal'), 'navy': ({}, C + 'marking', C + 'flag blue')})
GLASS = {C + 'window glass': 'Capsule window'}
leaf_names = {o.name for o in leaf}; get = lambda *names: [q for n in names for q in things(C + n) if q[0].name not in leaf_names]
def is_screen(o): return bool(o.data.materials) and o.data.materials[0].name.startswith(C + 'display ')
RAILS = ('Outside rail', 'Rail foot'); outside_ = get('outside', 'docking', 'cap foot') + pick(get('way out'), *RAILS); cap_ = get('nose cap', 'cap plates'); tunnel_ = drop(get('way out', 'hatch post'), *RAILS); trunk_ = get('trunk'); inside_ = [q for q in get('shell', 'windows', 'seams', 'ceiling', 'floor', 'wall details', 'wall padding', 'niche', 'seat 1', 'seat 2', 'seat 3', 'seat 4', 'cargo', 'screens', 'hatch') if not is_screen(q[0])]
PANES = [q for q in outside_ if q[0].data.materials and q[0].data.materials[0].name in GLASS]; outside_ = [q for q in outside_ if q not in PANES]; ZERO = V((0, 0, 0)); PLANE = UNDER - .009; HUNG = POST + V((0, 0, PLANE)); leaf_ = [(o, T((0, 0, PLANE)) @ M) for n in ('hatch leaf', 'hatch arm') for o, M in things(C + n)]; piece('hatch rod'); rod('Hatch post', HUNG + V((0, 0, low)), HUNG + V((0, 0, .27)), .024, steel, 24); HINGE = V((-.50, -math.sqrt(radius(1.03) ** 2 - .25), 0))
PIECES = {'Outside_LOD0': (outside_, ZERO, 0), 'Outside_LOD1': (outside_ + [(o, o.matrix_world) for o in leaf], ZERO, 1), 'Trunk_LOD0': (trunk_, ZERO, 0), 'Trunk_LOD1': (trunk_, ZERO, 1), 'Cover_LOD0': (get('cover'), ZERO, 0), 'Cover_LOD1': (get('cover'), ZERO, 1), 'Panes': (PANES, ZERO, 0), 'Cap_LOD0': (cap_, pin, 0), 'Cap_LOD1': (cap_, pin, 1), 'Cap ram': (get('cap ram'), ZERO, 0), 'Tunnel': (tunnel_, ZERO, 0), 'Ceiling hatch': (leaf_, HUNG, 0), 'Hatch post': (get('hatch rod'), HUNG, 0), 'Hatch': ([(o, o.matrix_world) for o in leaf], HINGE, 0), 'Cabin': (inside_, ZERO, 0)}
RATIOS = {'Wall pad': .18, 'Seat cushion': .32, 'Seat shell': .28, 'Nose cap': .12, 'Skin': .22, 'Pod': .22, 'Shell': .30, 'Hatch leaf': .5, 'Heat shield': .3, 'Bolts': .35, 'Window rim': .3, 'Escape engine': .4, 'Pod band': .3, 'Shoulder strap': .5, 'Lap strap': .5, 'Piping': .3, 'Arm pad': .3, 'Footrest': .4, 'Radiator': .3, 'Cell line': 1, 'Solar panel': .3, 'Trunk hoop': .4, 'Fastener': .2, 'Locker seal': .3, 'Locker pull': .25, 'Latch cup': .3,
    'Hatch seal': .2, 'Bag strap': .3, 'Hatch ring': .5, 'Hatch handle': .4, 'Hatch bolt': .4, 'Window ring': .4, 'Window seal': .4, 'Grab handle': .4, 'Seam': .5, 'Docking seal': .5, 'Soft ring': .5, 'Docking base': .5, 'Barrel': 1, 'Umbilical': .5, 'Foot': .5, 'Frame': .5, 'Frame seal': .4, 'Latch': .15, 'Latch hook': .15, 'Tunnel': .6, 'Tunnel rib': .5, 'Tunnel lamp': .3, 'Tunnel lamp box': .3, 'Tunnel rail': .3, 'Tunnel panel': .4, 'Panel screw': .5, 'Outside rail': .3, 'Rail foot': .5, 'Hatch body': .3, 'Hatch face': .3, 'Hatch window': .4, 'Hatch glass': .5, 'Hatch strap': .3, 'Strap foot': .15, 'Crank hub': .4, 'Crank': .4, 'Crank knob': .5, 'Hatch arm': .5, 'Arm foot': .5, 'Arm foot plate': .5, 'Arm sleeve': .5, 'Hatch post': .6, 'Post socket': .5, 'Cap arm': .5, 'Cap motor': .5}
SMALL = ('Rivet', 'Bolts', 'Fastener', 'Thruster mouth', 'Seam', 'Handle', 'Handle cup', 'Hatch gap', 'Cap spoke', 'Cap inside', 'Notch', 'Cell line', 'Sensor')
light_ = lighten(PIECES, RATIOS, SMALL, .3); shelf = bpy.data.scenes.new('Capsule for the game'); made = {}
for name, (objects, pivot, far) in PIECES.items(): made[name] = join(name, objects, pivot, far, light_, PAINTS, shelf, GLASS, (0, 0), name in ('Cabin', 'Hatch', 'Tunnel', 'Ceiling hatch', 'Hatch post'), SMALL, (lambda c: V((0, 0, 1.4))) if name == 'Cabin' else (lambda c: V((0, 0, min(max(c.z, 2.0), 3.6)))) if name == 'Tunnel' else None)

# What to bump into while floating: the wall, the ceiling with the way out, the seats and the panel.
piece('solid'); lathe('Solid', [(r - .05, z) for r, z in INNER[::3] + INNER[-1:]] + [(1.9, 2.06), (2.1, .8), (1.5, -.1)], dark, 48, closed=True); lathe('Solid', [(.0005, 0), (1.5, 0), (1.5, -.3), (.0005, -.3)], dark, 48, closed=True)
lathe('Solid', [(1.40, 2.03), (1.25, 2.06), (.98, 2.16), (.58, UNDER), (WAY, UNDER), (WAY, 3.6), (.585, TOP_), (.735, TOP_), (.75, 3.56), (1.10, 3.47), (1.45, 2.4)], dark, 48, closed=True)
for at_, size_ in (((0, .80, .68), (3.2, 1.8, 1.36)), ((0, -.41, .49), (3.0, .62, .98)), ((0, .40, 1.9), (1.40, .44, .80))): block('Solid', size_, dark, at=at_)
made['Solid'] = solid_piece('Solid', bpy.data.collections[C + 'solid'].objects, shelf); piece('hatch solid'); lathe('Solid', [(.0005, .04), (.50, .04), (.50, -.10), (.0005, -.10)], dark, 32, closed=True, place=T(-POST))
made['Hatch solid'] = solid_piece('Hatch solid', bpy.data.collections[C + 'hatch solid'].objects, shelf); made['Hatch solid'].location = TURN @ HUNG


def screens():
    """The displays, which keep where their pictures go."""
    import bmesh; b = bmesh.new(); mats = []; uv = b.loops.layers.uv.new('Picture')
    for o, place in [q for n in ('screens', 'hatch') for q in things(C + n) if is_screen(q[0])]:
        n = 'Screen ' + o.data.materials[0].name[len(C + 'display '):]; n in mats or mats.append(n); layer = o.data.uv_layers[0].data
        for p in o.data.polygons:
            f = b.faces.new([b.verts.new(TURN @ (place @ o.data.vertices[i].co)) for i in p.vertices]); f.material_index = mats.index(n)
            for loop, i in zip(f.loops, p.loop_indices): loop[uv].uv = layer[i].uv
    me = bpy.data.meshes.new('Screens'); b.to_mesh(me); b.free(); [me.materials.append(bpy.data.materials.new(n)) for n in mats]; o = bpy.data.objects.new('Screens', me); shelf.collection.objects.link(o); print('PIECE Screens', mats); return o
if globals().get('ONLY_COUNT'): raise SystemExit
closed = [made[n] for n in ('Cabin', 'Hatch', 'Tunnel', 'Ceiling hatch', 'Hatch post')]; shade(closed, closed, GLASS, 48, 60., 0.); shade([made['Cap_LOD0']], [made['Cap_LOD0']], GLASS, 24); shade([made[n] for n in ('Cap_LOD1', 'Cap ram', 'Solid', 'Hatch solid')], [], GLASS, 0); shade([made['Outside_LOD0']], [made['Outside_LOD0'], made['Hatch']], GLASS, 24); shade([made['Trunk_LOD0']], [made['Trunk_LOD0']], GLASS, 24); shade([made['Cover_LOD0'], made['Cover_LOD1']], [], GLASS, 0); shade([made['Outside_LOD1'], made['Trunk_LOD1'], made['Panes']], [], GLASS, 0)
bake(closed, shelf, 'Crew capsule lamps', SIZE, BAKES); made['Screens'] = screens()
write(shelf, list(made.values()), 'Crew capsule', PAINTS, 'Crew capsule lamps')
import shutil
os.makedirs(ART + 'Displays', exist_ok=True)
for n in {n.name[len('Screen '):] for n in made['Screens'].data.materials} | {'attitude-back', 'orbit-back', 'cabin-back', 'cabin-seated-back', 'arm', 'arm-hand', 'arm-elbow', 'arm-back', 'land'}: shutil.copyfile(HERE + 'displays/' + n + '.png', ART + 'Displays/' + n + '.png')
print('WAY OUT pin', tuple(pin), 'ram', [tuple(p) for p in RAM], 'hung', tuple(HUNG), 'across', tuple(across), 'low', low, SWING, TILT, DROP); print('TRUNK TOP', max(v.co.z for v in made['Trunk_LOD0'].data.vertices), 'SHIELD', min(v.co.z for v in made['Outside_LOD0'].data.vertices)); print('TOP', max((o.location.z + v.co.z) for o in made.values() for v in o.data.vertices), 'BOTTOM', min((o.location.z + v.co.z) for o in made.values() for v in o.data.vertices), 'HINGE', tuple(HINGE)); print('SHAPE', [(round(z, 2), round(2 * radius(z), 2)) for z in (-.3, 0, .6, 1.2, 1.8, 2.4, 3.0, 3.4)])
