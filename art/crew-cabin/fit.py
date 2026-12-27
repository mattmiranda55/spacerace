"""Checks how the crew fits. Run it after build.py. Everything it prints is in millimeters unless it says otherwise."""
import numpy as np
scene().view_layers[0].update(); GRAPH = bpy.context.evaluated_depsgraph_get(); base = lambda o: o.name.split('.')[0]
def whole(objects):
    v, f = [], []
    for o in objects:
        if o.type not in ('MESH', 'FONT', 'CURVE'): continue
        e = o.evaluated_get(GRAPH); m = e.to_mesh(); k = len(v); M = o.matrix_world; v += [M @ x.co for x in m.vertices]; f += [tuple(k + i for i in p.vertices) for p in m.polygons]; e.to_mesh_clear()
    return v, f, BVHTree.FromPolygons(v, f)
def parts(where, names=None, without=()): return [o for o in bpy.data.collections['Cabin ' + where].objects if (names is None or base(o) in names) and base(o) not in without]
def gap(a, b, step=2):
    best = 3.
    for p in a[0][::step]:
        h = b[2].find_nearest(p, best)  # Only looks closer than the best so far.
        if h[0]: best = h[3]
    return best * 1000
FAULTS = []
def check(name, a, b, may=0):
    """Counts the faces of two things that cross. may is how many are fine."""
    n = len(a[2].overlap(b[2])); g = 0. if n else gap(a, b)
    if n > may: FAULTS.append(name)
    print(f'{name:<46}', 'CROSSES, %d faces' % n if n > may else 'touches' if n else '%.0f clear' % g)
PLACE = [Matrix.Translation((x, y, .74)) @ Matrix.Rotation(math.radians(-t), 4, 'Z') for x, y, t, _ in SEATS]; crew_ = parts('crew'); each = len(crew_) // len(CREW)
WHO = {i: whole(crew_[k * each:(k + 1) * each]) for k, i in enumerate(CREW)}; SOFT = {i: whole([o for o in crew_[k * each:(k + 1) * each] if base(o) in ('Suit', 'Helmet')]) for k, i in enumerate(CREW)}; SOLES = {i: whole([o for o in crew_[k * each:(k + 1) * each] if base(o) == 'Sole']) for k, i in enumerate(CREW)}
STRAPS = ('Shoulder strap', 'Lap strap', 'Buckle', 'Buckle button', 'Stick', 'Stick button', 'Stick boot'); room = whole(parts('shell') + parts('wall details') + parts('wall padding') + parts('windows') + parts('ceiling') + parts('floor')); panel = whole(parts('screens')); stow = whole(parts('cargo')); door_ = whole(parts('hatch'))
frames = {i: whole(parts(f'seat {i + 1}', without=STRAPS + ('Seat cushion',))) for i in range(4)}
for i in CREW:
    n = f'seat {i + 1}: '; seat_ = f'seat {i + 1}'; cushion = whole(parts(seat_, ('Seat cushion',)))
    check(n + 'person and cushion', SOFT[i], cushion); print(f"{n + 'cushion gives way by at most':<46}", '%.0f' % (parts(seat_, ('Seat cushion',))[0].get('sunk', 0) * 1000))
    check(n + 'person and hard parts', WHO[i], frames[i]); check(n + 'person and straps', WHO[i], whole(parts(seat_, ('Shoulder strap', 'Lap strap', 'Buckle')))); SEATS[i][3] and check(n + 'person and stick', WHO[i], whole(parts(seat_, ('Stick', 'Stick boot', 'Stick button'))))
    check(n + 'soles and foot plate', SOLES[i], whole(parts(seat_, ('Foot grip',))))
    for a, b in ((room, 'walls'), (panel, 'screens'), (stow, 'cargo'), (door_, 'hatch')): check(n + 'person and ' + b, WHO[i], a)
    for a, b in ((room, 'walls'), (stow, 'cargo')): check(n + 'seat and ' + b, whole(parts(seat_, without=('Strut', 'Strut foot', 'Strut sleeve', 'Strut joint', 'Strut pin', 'Bolt'))), a)
    p = sit(STICKS[i], bool(SEATS[i][3])); M = PLACE[i]; eye = M @ (p.head('Head') + p.q('Head') @ (V(A['H0']) - A['end']('Head', 0))); look = (M.to_3x3() @ p.q('Head') @ V((0, -1, 0))).normalized(); to = MID - eye; print(f"{n + 'eyes to the middle screen':<46}", '%.0f, %.0f degrees above straight ahead' % (to.length * 1000, math.degrees(math.asin(to.normalized().z) - math.asin(look.z))))
    # Reach: a straight arm, from the shoulder to the finger tips, still strapped in.
    long = A['UPPER'] + A['FORE'] + .165
    for what, at in [('abort handle', LEDGE @ V((0, -.04, -.05)))] + [(f'screen {k + 1}', front @ V((x, -.007, 0))) for k, x in enumerate((-.437, 0, .437))]: d = min((at - M @ p.head(s + 'UpperArm')).length for s in ('Left', 'Right')); print(f"{n + 'reach to ' + what:<46}", '%.0f to spare' % ((long - d) * 1000) if d < long else '%.0f too far' % ((d - long) * 1000))
for a, b in ((0, 1), (1, 2), (2, 3)):
    check(f'seats {a + 1} and {b + 1}', frames[a], frames[b])
    if a in CREW and b in CREW: check(f'people in {a + 1} and {b + 1}', WHO[a], WHO[b])
    if a in CREW: check(f'person in {a + 1} and seat {b + 1}', WHO[a], frames[b])
    if b in CREW: check(f'person in {b + 1} and seat {a + 1}', WHO[b], frames[a])
# Getting in: on hands and knees, straight through the hatch, which is 800 wide and 1020 tall.
w_ = bpy.context.window_manager.windows[0]; w_.scene = A['scene'](); A['crawl']().show(); q = np.concatenate([A['verts'](type('o', (), {'data': m})) for _, m in A['frozen']()]); A['stand']().show(); w_.scene = scene(); size = (q.max(0) - q.min(0)) * 1000
print(f"{'hatch: person on hands and knees':<46}", '%.0f wide, %.0f tall, so %.0f to spare on each side and %.0f in height' % (size[0], size[2], (800 - size[0]) / 2, 1020 - size[2]))
if size[0] > 760 or size[2] > 980: FAULTS.append('hatch')
print('FAULTS:', FAULTS or 'none')
