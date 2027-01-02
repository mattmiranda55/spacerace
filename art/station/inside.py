"""The insides of the station's rooms, one for each part with air in it: INSIDE['node'], and so on.
Each has its first port at y = 0 and runs along y, and up is z. A hatch slides up behind the racks, and the airlock's two swing up, because it's narrower.
Pictures: SET="SHOW = 'long lab,short lab,node,window,living room,airlock,hulls'" art/on-mini.sh art/station/inside.py art/shoot.py."""
# The spacewalk suit, the jet pack and the large ship's airlock are built first, in scenes of their own.
B = {'ROOT': ROOT, '__name__': 'spacewalk'}; exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), B); B['Still'] = lambda seconds, how: how
for f_ in (B['HERE'] + 'float.py', B['OUT'] + 'jetpack.py'): exec(compile(open(f_).read(), f_, 'exec'), B)
R = {'ROOT': ROOT, '__name__': 'room'}; exec(compile(open(ROOT + 'art/ship-bay/room.py').read(), 'room.py', 'exec'), R)
for f_ in ('parts', 'pieces', 'fittings'): exec(compile(open(ROOT + 'art/station/' + f_ + '.py').read(), f_ + '.py', 'exec'), globals())
# The crew: the light suit with the helmet, gloves off, floating.
A = {'ROOT': ROOT, '__name__': 'astronaut'}; exec(compile(open(ROOT + 'art/astronaut/build.py').read(), 'build.py', 'exec'), A)
A['Still'] = lambda seconds, how: how; exec(compile(open(ROOT + 'art/astronaut/float.py').read(), 'float.py', 'exec'), A); A['stand']().show()
def crew(name, pose):
    w = bpy.context.window_manager.windows[0]; w.scene = A['scene'](); pose.show(); bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get()
    hidden = {o.name for o in bpy.data.collections['Astronaut helmet'].objects if not o.name.startswith('Neck')}
    parts = [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in A['RIG'].children if o.name not in hidden]; w.scene = scene(); c = library(name); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in parts]; return c
loose = A['loose']; REST = crew('rest', loose([(.24, .36, -.16), (.27, .30, -.20)], t=.1)); REACH = crew('reach', loose([(.10, .46, -.05), (.16, .42, -.14)], bend=(22, 34), knees=(40, 62), grip=.45, head=2, t=.4)); LOOK = crew('look', loose([(.30, .28, -.05), (.34, .22, .02)], bend=(10, 20), knees=(38, 50), head=-26, apart=14, t=.7)); FLYING = crew('flying', loose([(.12, .37, -.40), (.12, .37, -.40)], bend=(12, 20), knees=(24, 36), grip=.75, head=8, apart=7, wander=.3, t=.3))

def still(name, pose, keep):
    """Someone in the spacewalk suit, or only some of what they wear."""
    w = bpy.context.window_manager.windows[0]; w.scene = B['scene'](); pose.show(); bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get()
    made = [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in B['RIG'].children if o.type == 'MESH' and keep(o)]; w.scene = scene(); c = library(name); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in made]; return c
HEAD = set(bpy.data.collections['Spacewalk head'].objects); LEAVING = still('leaving', B['drift'](), lambda o: True); SUIT = still('suit', B['stand'](), lambda o: o not in B['JET'] and o not in HEAD); PACK = still('jet pack', B['stand'](), lambda o: o in B['JET'])
bpy.context.window_manager.windows[0].scene = scene()

INSIDE = {}
def begin(name):
    """Starts a room. It's in the scene while it's built, because cuts need that."""
    INSIDE[name] = library(name + ' inside'); scene().collection.children.link(INTO)
PORT, POCKET, COVERS = .53, .265, .94  # A port's opening, the room a hatch slides into, and how big the large ship's hatch is made to cover a port.
AHEAD_, BACK, UP_, DOWN_ = V((0, 1, 0)), V((0, -1, 0)), V((0, 0, 1)), V((0, 0, -1))
def faces(at, out):
    """A round place whose z points into the room, away from out."""
    return T(V(at)) @ V(out).to_track_quat('Z', 'Y').to_matrix().to_4x4() @ turned('X', 180)
def door(q, way, open_, travel=1.20): copy(R['HATCH_'], T(V(way) * travel * open_) @ q @ T((0, 0, .036)) @ Matrix.Scale(COVERS, 4))
def rim(q, hole=PORT, wide=.19, name='Hatch rim'):
    """The dark ring round an opening, with its bolts."""
    lathe(name, [(hole, -.12), (hole, .018), (hole + .015, .03), (hole + wide - .02, .03), (hole + wide, .018), (hole + wide, 0)], rack_dark, 96, place=q); lathe(name + ' band', [(hole + wide + .002, .002), (hole + wide + .017, .002), (hole + wide + .017, .018), (hole + wide + .002, .018)], poppy, 96, place=q, closed=True)
    for k in range(20): lathe('Rim bolt', [(.011, .03), (.011, .038), (.0005, .04)], steel, 6, place=q @ turned('Z', 18 * k + 9) @ T((hole + wide * .68, 0, 0)))
def neck(y, far=None):
    """The padded way in from a port to the room's end wall. It's a bit narrower than the hull's port ring, so that never shows through."""
    a, b = (0, y) if far is None else (y, far); lathe('Neck', [(PORT - .008, a), (PORT - .008, b)], padded, 96, place=along()); k = a + .33 if far is None else b - .40; lathe('Neck lamp', [(PORT - .004, k), (PORT - .022, k), (PORT - .022, k + .07), (PORT - .004, k + .07)], soft_glow, 64, place=along(), closed=True)
def end_wall(y, way, open_, slide=UP_, wide=2.04):
    """A round wall across the room with a port in it. way is where the port leads."""
    q = faces((0, y, 0), way); lathe('Bulkhead', [(PORT + .02, 0), (wide, 0), (wide, -.05), (PORT + .02, -.05)], rack_white, 96, place=q, closed=True); rim(q)
    if slide is not None: door(q, slide, open_); [rod('Hatch track', V((x, y, 0)) - V(way) * .012 + V(slide) * .64, V((x, y, 0)) - V(way) * .012 + V(slide) * 1.72, .012, steel, 10) for x in (-.50, .50)]
    return q
def hull(y0, y1, holes=(), r=2.02):
    """The dark shell behind everything. holes are places with z pointing out, and how wide each is."""
    o = lathe('Hull', [(r, y0), (r + .03, y0), (r + .03, y1), (r, y1)], seam, 96, place=along(), closed=True)
    if holes: carve(o, [lathe('Hole', [(w, -.5), (w, .5)], seam, 48, place=q, caps=True) for q, w in holes])
def things_on(y, way, spots):
    """Bags strapped to an end wall."""
    for x, z, w, h, m in spots: bag(frame((x, y, z), way), (w, .22, h), m, 1)

def lab_room(name, long, slots, rails, screens, seed, open_):
    """Racks on all four sides. A window's bay takes a rack's place."""
    begin(name); n = len(slots['left']); y0, y1 = long / 2 - n * WIDE_ / 2, long / 2 + n * WIDE_ / 2; a, b = y0 - POCKET, y1 + POCKET; mid = lambda i: y0 + WIDE_ * (i + .5); holes = []
    for side_, kinds in slots.items():
        for i, kind in enumerate(kinds):
            p = wall(side_, mid(i)); rack(p, kind, 3 * i + seed + {'left': 1, 'right': 5, 'top': 9, 'floor': 14}[side_])
            if kind == 'window': holes.append((p @ T((0, GLASS_AT, 0)) @ turned('X', -90), .23))
        if side_ != 'top': [block('End panel', (POCKET - .01, .03, TALL), rack_white, place=wall(side_, y), at=(0, .02, 0), r=.006) for y in (a + POCKET / 2, b - POCKET / 2)]  # Over the gap the hatch slides into.
    corners(a, b, n)
    for y in [y0 + WIDE_ * i for i in range(n + 1)]:
        for side_ in WAYS: block('Rack post', (.03, .05, TALL), steel if side_ in ('left', 'right') else rack_gray, place=wall(side_, y), at=(0, .02, 0), r=.004)
    for side_, i, z, wide_ in rails: grab(wall(side_, y0 + WIDE_ * i) @ T((0, -.004, z)), wide_)
    for side_, i, show, turn_ in screens:
        x = -1 if side_ == 'left' else 1; y = mid(i); reach_arm((x * 1.06, y + .10, .15), (x * .74, y + .02, .07)); laptop(T((x * .70, y, .04)) @ turned('Z', turn_) @ turned('X', 8), show); hang([(x * 1.05, y - .5, .35), (x * .86, y - .4, .08), (x * .76, y - .14, .02), (x * .72, y, .05)], .009, wire if x < 0 else teal)
    hull(a, b, holes); neck(a); neck(b, long); end_wall(a, BACK, open_[0]); end_wall(b, AHEAD_, open_[1])
    things_on(b - .01, AHEAD_, ((-.86, -.80, .32, .36, canvas_), (.86, -.82, .32, .34, bag_gray))); return y0, y1, b

y0, y1, b = lab_room('long lab', 9.6, {'left': ['gear', 'bench', 'window', 'plants', 'window', 'gear', 'stow'], 'right': ['galley', 'gear', 'window', 'glovebox', 'window', 'gear', 'bunk'],
    'top': ['panel', 'stow', 'doors', 'gear', 'panel', 'stow', 'doors'], 'floor': ['doors', 'panel', 'stow', 'doors', 'gear', 'panel', 'doors']},
    (('left', 1.5, .92, 1.6), ('left', 5.1, .92, 1.7), ('right', 2.9, .92, 1.8), ('right', 6.1, -.92, 1.4), ('left', 3.5, -.92, 1.8), ('floor', 2.6, .92, 1.5), ('floor', 5.4, -.92, 1.6), ('top', 3.9, .92, 1.7)), (('left', 3, 'cabin', 62), ('right', 5, 'attitude', -68), ('right', 1, 'timeline', -60)), 0, (1, 0))
hang([(-1.05, y0 + .5, .60), (-.86, y0 + .8, .34), (-.90, y0 + 1.3, .40), (-1.04, y0 + 1.6, .72)], .010, poppy); hang([(-1.05, y0 + 3.3, .7), (-.60, y0 + 3.6, .90), (.1, y0 + 3.8, .95), (.95, y0 + 4.1, .72)], .013, silver)
p = T((-.62, y0 + 5.1, .80)) @ turned('X', -90) @ turned('Y', 14); bag(p, (.46, .30, .34), bag_gray, 1); tether((-.62, y0 + 5.0, 1.05), (-.60, y0 + 5.0, .95))
def loose_camera(at, on_):
    q = T(at) @ turned('Z', 30) @ turned('X', 20); block('Camera', (.13, .09, .10), rack_dark, place=q, r=.012); lathe('Lens', [(.042, 0), (.042, .10), (.048, .105), (.048, .14), (.040, .14), (.036, .10), (.0005, .10)], rubber_, 32, place=q @ T((0, -.04, 0)) @ turned('X', 90)); tether(V(at) + V((.02, .05, .04)), on_, web)
loose_camera((.52, y0 + 1.95, .58), (.98, y0 + 2.15, .92))
for a_, k in ((90, 0), (97, 1)): block('Checklist', (.17, .012, .23), paper, place=T((-.98, y0 + 5.55 + .22 * k, .42)) @ turned('Z', a_) @ turned('X', 4 + 5 * k), r=.002)
lathe('Fire bottle', [(.0005, 0), (.065, .01), (.07, .05), (.07, .36), (.045, .42), (.02, .44), (.02, .49), (.0005, .49)], red_, 32, place=T((.90, y0 + 5.7, .30)))
for x, z, r, m1, m2 in ((-.78, .82, .075, teal, yellow), (-.94, .66, .06, poppy, paper), (-.62, .93, .06, yellow, rack_dark), (.60, .96, .065, paper, teal)): q = T((x, b - .002, z)) @ turned('X', 90); lathe('Crew badge', [(r, 0), (r, .004), (r * .82, .005)], m1, 40, place=q); lathe('Crew badge', [(r * .82, .005), (.0005, .005)], m2, 40, place=q); prism('Badge star', [(r * (.62 if k % 2 == 0 else .26) * math.sin(math.pi * k / 4), r * (.62 if k % 2 == 0 else .26) * math.cos(math.pi * k / 4)) for k in range(8)], -.008, 0, m1, place=T((x, b - .002, z)))  # The crews that have been here.
toy = T((.34, y0 + .62, .62)) @ turned('X', 38) @ turned('Y', 32); lathe('Toy rocket', [(.0005, 0), (.030, .0), (.036, .04), (.036, .13), (.028, .18), (.0005, .215)], paper, 32, place=toy); lathe('Toy nose', [(.0305, .170), (.022, .195), (.0005, .220)], poppy, 32, place=toy); [prism('Toy fin', [(.030, .0), (.066, -.02), (.066, .02), (.034, .065)], -.004, .004, poppy, place=toy @ turned('Z', 120 * k)) for k in range(3)]; tether((.40, y0 + .60, 1.06), toy @ V((0, 0, .21)))

y0, y1, b = lab_room('short lab', 7.0, {'left': ['window', 'bench', 'gear', 'window'], 'right': ['window', 'plants', 'glovebox', 'window'], 'top': ['stow', 'doors', 'panel', 'gear'], 'floor': ['panel', 'doors', 'stow', 'doors']},
    (('left', 2.5, .92, 1.5), ('right', 1.6, .92, 1.5), ('floor', 1.6, .92, 1.5), ('top', 2.5, -.92, 1.5)), (('left', 2, 'orbit', 62), ('right', 2, 'cabin', -66)), 2, (1, 0))
loose_camera((-.50, y0 + .45, .45), (-.98, y0 + .60, .90)); hang([(1.05, y0 + 1.1, .74), (.86, y0 + 1.5, .60), (.84, y0 + 2.1, .66), (1.05, y0 + 2.5, .80)], .012)
lathe('Fire bottle', [(.0005, 0), (.065, .01), (.07, .05), (.07, .36), (.045, .42), (.02, .44), (.02, .49), (.0005, .49)], red_, 32, place=T((-.90, y0 + 2.9, .30)))

# The node: a way out on every side. Its side hatches slide along behind the walls, toward the end whose own hatch goes another way.
begin('node'); MID, N0, N1, HOLE, DEEP = 2.5, .935, 4.065, .62, 1.40
SIDES = {'left': (AHEAD_, 1, N0, N1), 'right': (BACK, 1, N0, N1), 'top': (BACK, 0, N0, N1 - POCKET), 'floor': (AHEAD_, 1, N0 + POCKET, N1)}
for side_, (slide, open_, a, b) in SIDES.items():
    p = wall(side_, MID); s_ = 1 if (p.to_3x3() @ V((1, 0, 0))).y > 0 else -1; x0, x1 = sorted((s_ * (a - MID), s_ * (b - MID))); out = V(WAYS[side_][0])
    carve(block('Node wall', (x1 - x0, .06, TALL + .02), rack_white, place=p, at=((x0 + x1) / 2, .03, 0)), [lathe('Hole', [(HOLE, -.3), (HOLE, .3)], rack_white, 96, place=p @ turned('X', 90), caps=True)]); q = p @ turned('X', 90)
    lathe('Node rim', [(HOLE + .11, -.004), (HOLE + .10, .035), (HOLE + .02, .045), (HOLE - .01, .03), (HOLE - .01, -.10)], rack_dark, 96, place=q); lathe('Node rim band', [(HOLE + .112, 0), (HOLE + .127, 0), (HOLE + .127, .014), (HOLE + .112, .014)], poppy, 96, place=q, closed=True)
    for k in range(24): lathe('Node bolt', [(.011, .043), (.011, .050), (.0005, .052)], steel, 6, place=q @ turned('Z', 15 * k) @ T((HOLE + .06, 0, 0)))
    f = faces(V((0, MID, 0)) + out * DEEP, out); lathe('Port wall', [(PORT + .02, 0), (.95, 0), (.95, -.04), (PORT + .02, -.04)], rack_gray, 96, place=f, closed=True); rim(f, PORT, .10); door(f, slide, open_); lathe('Neck', [(PORT - .008, 0), (PORT - .008, DEEP - SIDE)], padded, 96, place=f); lathe('Neck lamp', [(PORT - .004, -.50), (PORT - .022, -.50), (PORT - .022, -.57), (PORT - .004, -.57)], soft_glow, 64, place=f, closed=True)
    for e, x_ in ((-1, x0), (1, x1)):  # Padding, bags and screens in what is left beside the opening.
        c0, c1 = e * (HOLE + .16), x_ - e * .03; wide_ = abs(c1 - c0); m_ = (c0 + c1) / 2
        for z in (-.45, .45): block('Pad', (wide_, .05, .86), padded, place=p, at=(m_, -.018, z), r=.022)
        if side_ in ('left', 'right'): bag(p @ T((m_, -.03, -.42)), (min(.56, wide_ - .1), .20, .46), (canvas_, bag_blue, bag_gray)[tone(int(e > 0), len(side_)) % 3]); u = p @ T((m_, -.045, .40)); prism('Screen edge', round_rect(.46, .32, .015), -.02, .02, rack_dark, place=u); pane('Screen', .42, .28, SHOWN[('orbit', 'cabin', 'attitude')[tone(len(side_), int(e > 0)) % 3]], u, -.0205)
    if side_ in ('top', 'floor'): [grab(wall(side_, MID + y) @ T((0, -.03, 0)) @ turned('Y', 90), 1.0) for y in (-.95, .95)]
    else: [grab(wall(side_, MID) @ T((0, -.004, z)), 1.1) for z in (-.84, .84)]
corners(N0, N1, 3); hull(N0, N1, [(frame((0, MID, 0), *WAYS[w]) @ turned('X', -90) @ T((0, 0, 2.0)), .56) for w in WAYS]); neck(N0); neck(N1, 5.0); end_wall(N0, BACK, 0, DOWN_); end_wall(N1, AHEAD_, 1, UP_)

# The big window: a small padded room that ends in glass.
begin('window'); WALL, GLASS_Y = 1.20, 1.62
lathe('Neck', [(PORT - .008, 0), (PORT - .008, .48)], padded, 96, place=along()); lathe('Neck lamp', [(PORT - .004, .33), (PORT - .022, .33), (PORT - .022, .40), (PORT - .004, .40)], soft_glow, 64, place=along(), closed=True)
lathe('Window cone', [(PORT, .47), (.58, .49), (1.13, .86), (WALL, .95), (WALL, 1.36), (WALL + .015, 1.38), (WALL + .015, GLASS_Y)], padded, 128, place=along()); lathe('Hull', [(.62, .30), (1.38, .74), (1.38, 1.50)], seam, 96, place=along())
q = along(0, .47) ; lathe('Hatch rim', [(PORT - .01, -.06), (PORT - .01, .03), (PORT + .02, .05), (PORT + .10, .07), (PORT + .12, .05)], rack_dark, 96, place=q); lathe('Hatch rim band', [(PORT + .122, .055), (PORT + .136, .065), (PORT + .136, .080), (PORT + .122, .075)], poppy, 96, place=q, closed=True)
for k in range(8):
    a = math.radians(45 * k); c, s_ = math.cos(a), math.sin(a); sweep('Window seam', [along() @ V((r * c, r * s_, z)) for r, z in ((.66, .55), (1.12, .86), (WALL - .006, .96), (WALL - .006, 1.35))], round_rect(.035, .022, .006), rack_dark, up=(c, 0, -s_))
    a += math.radians(22.5); out = V((math.cos(a), 0, -math.sin(a))); p = frame(out * .855 + V((0, .675, 0)), out * .56 - V((0, .83, 0)), out * .83 + V((0, .56, 0)))  # A cushion in each eighth of the slope.
    o = prism('Window cushion', [tuple(x) for x in rounded([(-.19, -.20), (.19, -.20), (.35, .20), (-.35, .20)], .05, 5)], -.05, .03, (bag_blue, canvas_)[k % 2], place=p); b_ = o.modifiers.new('Round', 'BEVEL'); b_.width = .022; b_.segments = 4; b_.limit_method = 'ANGLE'
ring_ = lambda r, y: [(r * math.cos(math.radians(3 * k)), y, r * math.sin(math.radians(3 * k))) for k in range(120)]
sweep('Window lamp', ring_(WALL - .012, 1.16), round_rect(.030, .018, .006), soft_glow, up=(0, 1, 0), closed=True); sweep('Window rail', ring_(1.10, 1.44), circle(.014, 12), poppy, up=(0, 1, 0), closed=True)
for k in range(8): a = math.radians(45 * k + 22.5); rod('Window rail foot', (1.10 * math.cos(a), 1.44, 1.10 * math.sin(a)), (1.22 * math.cos(a), 1.44, 1.22 * math.sin(a)), .010, steel, 10)
dome(along(0, GLASS_Y), 1.25, 1.05, False)
# The arm's controls, round one side of the glass: three screens, a panel of switches, the left hand's knob that moves the arm and the right hand's stick that turns it.
# Whoever flies it stands up into the window. From them x is right, y is ahead and z is up, out through the glass.
FLIES = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); EYE_AT = V((0, .02, 1.80))
def round_(a, r, z): return V((r * math.sin(math.radians(a)), r * math.cos(math.radians(a)), z))
def facing_eye(at): return FLIES @ frame(at, V(at) - EYE_AT)
def arm_screen(a, show):
    at = round_(a, .93, 1.27); p = facing_eye(at); prism('Screen back', round_rect(.40, .25, .02), .012, .050, rack_gray, place=p); prism('Screen edge', round_rect(.475, .330, .022), -.010, .014, rack_dark, place=p @ T((0, 0, -.012))); pane('Arm screen', .435, .262, SHOWN[show], p @ T((0, 0, .006)), -.0108)
    for k in range(7): block('Screen key', (.036, .008, .014), (rack_gray, poppy)[k == 6], place=p @ T((-.168 + .056 * k, -.012, -.152)), r=.003)
    for x in (-.12, .12): b = p @ V((x, .045, -.05)); c = FLIES @ round_(a + math.degrees(x / .93), 1.02, 1.03); rod('Screen arm', b, c, .011, steel, 12)
arc = lambda r, z, a, n=40: [FLIES @ round_(-a + 2 * a * k / n, r, z) for k in range(n + 1)]
sweep('Console tube', arc(1.02, 1.03, 66), circle(.019, 16), rack_gray, up=(0, 1, 0))
for a in (-64, -22, 22, 64): rod('Console foot', FLIES @ round_(a, 1.02, 1.03), FLIES @ round_(a, 1.19, 1.03), .015, steel, 14); lathe('Console foot plate', [(.045, 0), (.045, .012), (.036, .018), (.0005, .018)], rack_dark, 28, place=T(FLIES @ round_(a, 1.196, 1.03)) @ (FLIES.to_3x3() @ -round_(a, 1, 0)).to_track_quat('Z', 'Y').to_matrix().to_4x4()); lathe('Console joint', [(.0005, -.032), (.028, -.032), (.028, .032), (.0005, .032)], rack_dark, 24, place=T(FLIES @ round_(a, 1.02, 1.03)) @ turned('X', -90))
for a, n in ((-37, 'arm-hand'), (0, 'arm'), (37, 'arm-elbow')): arm_screen(a, n)
p = facing_eye((0, .80, 1.00)); prism('Panel', round_rect(.52, .190, .016), -.012, .050, rack_gray, place=p); prism('Panel face', round_rect(.50, .170, .012), -.016, -.010, rack_dark, place=p)
for x in (-.20, .20): rod('Panel arm', p @ V((x, .045, .03)), FLIES @ round_(x * 62, 1.02, 1.03), .012, steel, 12)
for i in range(7):  # A light and a switch for each joint.
    q = p @ T((-.222 + .040 * i, -.016, .035)) @ turned('X', 90); lathe('Switch', [(.010, 0), (.010, .005), (.0045, .007), (.0045, .026), (.0005, .029)], steel, 12, place=q); prism('Switch light', round_rect(.016, .007, .002), -.0185, -.015, (green_lamp, soft_glow)[i == 3], place=p @ T((-.222 + .040 * i, 0, .066)))
for i, x in enumerate((-.205, -.125, -.045)):
    q = p @ T((x, -.016, -.038)) @ turned('X', 90); lathe('Knob', [(.030, 0), (.030, .004), (.021, .006), (.019, .026), (.016, .029), (.0005, .029)], (rack_gray, white, rack_gray)[i], 28, place=q); block('Knob mark', (.004, .016, .003), poppy, place=q @ turned('Z', 50 - 55 * i), at=(0, .010, .029))
for i in range(6): block('Panel key', (.030, .010, .024), (soft_glow, rack_gray, rack_gray, rack_gray, green_lamp, rack_gray)[i], place=p @ T((.083 + .040 * (i % 3), -.018, .046 - .034 * (i // 3))), r=.004)
q = p @ T((.215, -.016, -.010)) @ turned('X', 90); lathe('Stop plate', [(.0005, .002), (.036, .002), (.036, 0)], yellow, 36, place=q); lathe('Stop', [(.014, 0), (.014, .016), (.026, .018), (.027, .026), (.020, .032), (.0005, .034)], red_, 32, place=q); sweep('Stop guard', rounded([(-.040, -.022, 0), (-.040, -.022, .044), (.040, -.022, .044), (.040, -.022, 0)], .008, 4, False), circle(.0035, 8), steel, up=(0, 1, 0), place=q)
block('Panel key', (.085, .010, .018), poppy, place=p @ T((.12, -.018, -.055)), r=.004)
HANDS = [V((x, .50, 1.06)) for x in (-.30, .30)]
for h in HANDS:
    k = 1 if h.x > 0 else -1; q = FLIES @ T(h); a, b, c = round_(40 * k, 1.02, 1.03), V((.50 * k, .62, .965)), h + V((0, .0, -.075)); [rod('Control arm', FLIES @ x, FLIES @ y, .017, rack_gray, 16) for x, y in ((a, b), (b, c))]
    for x in (a, b): lathe('Control joint', [(.0005, -.030), (.027, -.030), (.030, -.026), (.030, .026), (.027, .030), (.0005, .030)], rack_dark, 24, place=FLIES @ T(x))
    block('Control box', (.125, .125, .080), rack_gray, place=q, at=(0, 0, -.060), r=.012); block('Control lid', (.105, .105, .010), rack_dark, place=q, at=(0, 0, -.019), r=.004); lathe('Control boot', [(.040, -.016), (.038, -.006), (.030, 0), (.032, .006), (.023, .012), (.024, .018), (.014, .024)], rubber_, 32, place=q); prism('Control light', round_rect(.05, .007, .002), -.0655, -.060, soft_glow, place=q @ T((0, 0, -.060)))
q = FLIES @ T(HANDS[0]); rod('Knob stalk', (0, 0, .02), (0, 0, .055), .010, steel, 16, q); block('Move knob', (.062, .062, .040), rubber_, place=q, at=(0, 0, .072), r=.012); [block('Move mark', (.006 if k % 2 else .020, .020 if k % 2 else .006, .003), poppy, place=q @ turned('Z', 90 * k), at=(0, .021, .0925), r=.001) for k in (0, 2)]
q = FLIES @ T(HANDS[1]) @ turned('X', 8); sweep('Turn stick', curve([(0, 0, .018), (0, .002, .05), (0, .004, .085), (0, -.002, .125)], 8), rounded(round_rect(.034, .046, .014), .006, 3), rubber_, up=(0, 1, 0), place=q); block('Turn stick top', (.044, .056, .034), rubber_, place=q, at=(0, .002, .137), r=.012)
lathe('Thumb button', [(.009, 0), (.009, .006), (.0005, .008)], poppy, 20, place=q @ T((-.006, -.012, .154))); lathe('Thumb hat', [(.007, 0), (.005, .008), (.008, .011), (.0005, .013)], steel, 16, place=q @ T((.009, .010, .154))); block('Trigger', (.014, .014, .032), poppy, place=q, at=(0, .032, .104), r=.005)
for k in (-1, 1): h = HANDS[(k + 1) // 2]; hang([FLIES @ (h + V((.05 * k, .05, -.08))), FLIES @ V((.56 * k, .66, .84)), FLIES @ round_(44 * k, 1.05, .93), FLIES @ round_(44 * k, 1.17, 1.02)], .008)
p = frame((-1.00, 1.14, .42), (-.92, 0, .38), (0, 1, 0)); reach_arm(p @ V((0, .15, .10)), p @ V((0, .01, .10))); laptop(p @ T((0, -.10, 0)) @ turned('X', 8), 'orbit'); loose_camera((.66, 1.30, .52), (1.10, 1.44, .30))

# The living room: thick cloth held up by air, with a table in the middle, beds round the wall and a window on each side.
begin('living room'); LONG, BIG, CX, PANE, LOOKS = 6.2, 2.72, 3.1, .30, (9, 171)
def fat(z): e = z / LONG; return .95 + (BIG - .95) * max(0., 1 - abs(2 * e - 1) ** 3.2) ** .5
def hw(a, x, r=0.):
    """A place on the round wall, a degrees up from +y, x along the room."""
    a = math.radians(a); d = V((0, math.cos(a), math.sin(a))); return V((x, 0, 0)) + d * (fat(x) * .955 - r), d
nz, nx, lobes = 60, 240, 20; v = []
for j in range(nz + 1):
    for i in range(nx): a = 2 * math.pi * i / nx; z = LONG * j / nz; k = fat(z) * (.985 - .030 * abs(math.sin(a * lobes / 2)) ** .55); v.append((z, k * math.cos(a), k * math.sin(a)))
def seen(f): m = sum((V(v[i]) for i in f), V()) / 4; return any((m - hw(a, CX)[0]).length < PANE + .12 for a in LOOKS)  # The cloth leaves a hole for each window.
thing('Home cloth', v, [f for j in range(nz) for i in range(nx) for f in [(j * nx + i, j * nx + (i + 1) % nx, (j + 1) * nx + (i + 1) % nx, (j + 1) * nx + i)] if not seen(f)], padded, smooth=80)
for k in range(lobes): a = 360 * k / lobes; sweep('Home strap', [hw(a, LONG * e / 40, .012)[0] for e in range(2, 39)], round_rect(.075, .012, .004, 2), web if k % 5 == 0 else bag_gray, up=hw(a, 5)[1])
for x in (1.7, 4.5): sweep('Home hoop', [hw(5 * k, x, .03)[0] for k in range(72)], round_rect(.05, .05, .012), steel, closed=True, up=(1, 0, 0))
for a in (52, 128): sweep('Home lamp', [hw(a, 1.75 + 2.7 * e / 20, .06)[0] for e in range(21)], round_rect(.09, .03, .01), strip, up=hw(a, 5)[1]); sweep('Home lamp box', [hw(a, 1.72 + 2.76 * e / 20, .035)[0] for e in range(21)], round_rect(.15, .03, .01), rack_white, up=hw(a, 5)[1])
FLOOR = -1.55; half_ = math.sqrt((BIG * .95) ** 2 - FLOOR ** 2) - .05; block('Home floor', (3.4, half_ * 2, .05), rack_gray, at=(CX, 0, FLOOR - .03), r=.01); [block('Floor joint', (.012, half_ * 2, .004), seam, at=(CX + x, 0, FLOOR)) for x in (-1.1, 0, 1.1)]; [block('Floor joint', (3.4, .012, .004), seam, at=(CX, y, FLOOR)) for y in (-1.05, 0, 1.05)]
table = T((CX, 0, FLOOR)); lathe('Table leg', [(.20, 0), (.18, .03), (.07, .07), (.07, .88), (.22, .93), (.0005, .93)], steel, 40, place=table); prism('Table top', round_rect(1.75, 1.05, .30, 8), 0, .035, wood, place=table @ T((0, 0, .935)) @ turned('X', 90)); sweep('Table edge', [table @ V((x, y, .95)) for x, y in round_rect(1.80, 1.10, .32, 8)], circle(.014, 10), poppy, closed=True); [rod('Foot rail', table @ V((-.75, y, .16)), table @ V((.75, y, .16)), .016, poppy, 12) for y in (-.62, .62)]; [rod('Foot rail leg', table @ V((x, y, 0)), table @ V((x, y, .16)), .012, steel, 10) for x in (-.7, 0, .7) for y in (-.62, .62)]
top_ = table @ T((0, 0, .972)); [block('Meal tray', (.34, .24, .015), rack_gray, place=top_ @ T((x, y, 0)) @ turned('Z', r), r=.006) for x, y, r in ((-.5, -.30, 4), (.45, -.32, -6), (-.42, .30, 176), (.52, .28, 184))]
for i, (x, y) in enumerate(((-.56, -.30), (-.42, -.28), (.40, -.32), (.54, -.30), (-.46, .31), (.50, .29), (.05, .02), (.14, -.03))): block('Food', (.11, .14, .035), silver_pouch if i % 3 else yellow, place=top_ @ T((x, y, .03)) @ turned('Z', 20 * i), r=.012)
laptop(top_ @ T((-.05, .30, .0)) @ turned('Z', 168), 'orbit'); lathe('Drink', [(.0005, 0), (.035, .0), (.04, .02), (.04, .11), (.012, .14), (.012, .17), (.0005, .17)], teal, 24, place=T((CX + .35, -.25, -.16)) @ turned('X', 32)); block('Floating food', (.11, .03, .14), silver_pouch, place=T((CX - .30, -.20, -.10)) @ turned('Z', 30) @ turned('Y', 24), r=.012)
def bed(a, x, m_, seed):
    """A sleeping corner on the wall: a padded box, open on the room's side."""
    c_, d = hw(a, x, .04); q = frame(c_, d, (0, 0, 1) if abs(d.z) < .9 else (0, 1, 0))
    for e in (-1, 1): block('Bed side', (.04, .62, 1.95), rack_white, place=q, at=(e * .42, -.26, 0), r=.015); block('Bed end', (.84, .62, .04), rack_white, place=q, at=(0, -.26, e * .96), r=.015)
    block('Bed back', (.80, .04, 1.9), padded, place=q, at=(0, -.02, 0), r=.015); block('Sleeping bag', (.58, .20, 1.40), m_, place=q, at=(-.04, -.14, -.12), r=.09); block('Pillow', (.38, .12, .24), canvas_, place=q, at=(-.04, -.13, .68), r=.05); block('Bed lamp', (.05, .10, .24), soft_glow, place=q, at=(.385, -.30, .62), r=.01); [sweep('Bed strap', [q @ V((-.36, -.04, z)), q @ V((-.32, -.25, z)), q @ V((.24, -.25, z)), q @ V((.30, -.04, z))], round_rect(.04, .006, .002, 2), web, up=(0, 0, 1)) for z in (-.5, .1)]
    [block('Photo', (.003, .10, .13), (paper, teal, yellow, poppy)[(k + seed) % 4], place=q @ T((-.396, -.22 - .13 * (k % 2), .35 + .17 * (k // 2))) @ turned('X', 5 * (k - 1))) for k in range(4)]; sweep('Curtain rail', [q @ V((-.42, -.56, .90)), q @ V((.42, -.56, .90))], circle(.010, 8), steel, up=(0, 0, 1)); w_ = .15; sheet_ = [(-.42 + w_ * 1.6 * k / 24, -.56 + .022 * math.sin(k * 1.35)) for k in range(25)]; thing('Curtain', [q @ V((x_, y_, z)) for z in (-.90, .90) for x_, y_ in sheet_], [(k, k + 1, k + 26, k + 25) for k in range(24)], m_, smooth=80)
for a, x, m_, seed in ((8, CX - 1.02, bag_blue, 0), (8, CX + 1.02, teal, 1), (172, CX - 1.02, teal, 2), (172, CX + 1.02, bag_blue, 3)): bed(a, x, m_, seed)
for a, x, size, m_ in ((78, 2.3, (.7, .34, .5), canvas_), (100, 2.5, (.6, .30, .5), bag_gray), (84, 3.9, (.7, .36, .5), canvas_), (103, 4.0, (.55, .3, .45), bag_blue), (75, 3.1, (.5, .28, .42), bag_gray)):
    c_, d = hw(a, x, .02); q = frame(c_, d, (0, 1, 0)); bag(q, size, m_, 1)
    for i in range(6): u = (i / 5 - .5) * (size[0] + .08); sweep('Net', rounded([q @ V((u, 0, -size[2] * .62)), q @ V((u, -size[1] - .02, -size[2] * .55)), q @ V((u, -size[1] - .02, size[2] * .55)), q @ V((u, 0, size[2] * .62))], .10, 5, False), circle(.005, 6), web, up=q.to_3x3() @ V((1, 0, 0)))
    for i in range(5): u = (i / 4 - .5) * (size[2] + .08); sweep('Net', rounded([q @ V((-size[0] * .58, 0, u)), q @ V((-size[0] * .54, -size[1] - .022, u)), q @ V((size[0] * .54, -size[1] - .022, u)), q @ V((size[0] * .58, 0, u))], .10, 5, False), circle(.005, 6), web, up=q.to_3x3() @ V((0, 0, 1)))
for k in range(9): a = 40 + 100 * k / 8; b_ = a + 100 / 8; p0, p1 = hw(a, 5.0, .10)[0], hw(b_, 5.0, .10)[0]; hang([p0, (p0 + p1) / 2 - hw((a + b_) / 2, 5.0)[1] * .07, p1], .004); prism('Pennant', [(-.055, 0), (.055, 0), (0, -.13)], -.002, .002, (poppy, paper, teal, yellow)[k % 4], place=frame((p0 + p1) / 2 - hw((a + b_) / 2, 5.0)[1] * .07, (1, 0, 0)))
bike = T((4.35, 1.30, FLOOR)) @ turned('Z', 200); block('Bike frame', (.10, .85, .10), rack_white, place=bike, at=(0, 0, .30), r=.02); lathe('Bike wheel', [(.24, -.045), (.26, -.03), (.26, .03), (.24, .045), (.0005, .045)], rack_dark, 48, place=bike @ T((.0, -.30, .36)) @ turned('Y', 90)); lathe('Bike wheel cap', [(.12, .046), (.10, .056), (.0005, .056)], poppy, 32, place=bike @ T((0, -.30, .36)) @ turned('Y', 90)); rod('Bike post', bike @ V((0, .28, .30)), bike @ V((0, .34, .92)), .028, steel, 16); block('Bike seat', (.20, .30, .07), rubber_, place=bike, at=(0, .34, .95), r=.03); rod('Bike stem', bike @ V((0, -.34, .45)), bike @ V((0, -.44, 1.12)), .028, steel, 16); rod('Bike bar', bike @ V((-.24, -.40, 1.12)), bike @ V((.24, -.40, 1.12)), .016, poppy, 14); laptop(bike @ T((0, -.50, 1.16)), 'attitude'); [block('Bike foot', (.5, .08, .05), rack_dark, place=bike, at=(0, y, .025), r=.01) for y in (-.36, .36)]; [rod('Bike strut', bike @ V((0, y, .05)), bike @ V((0, y, .30)), .03, rack_white, 14) for y in (-.36, .36)]
for a in LOOKS:
    c_, d = hw(a, CX, 0); q = faces(c_, d); r = PANE; lathe('End ring', [(r + .26, -.02), (r + .22, .05), (r + .06, .07), (r, .04), (r, -.26)], rack_white, 96, place=q); lathe('End rim', [(r + .11, .062), (r + .10, .092), (r + .02, .092), (r - .005, .06), (r - .005, -.06)], rack_dark, 96, place=q); lathe('End rim band', [(r + .115, .06), (r + .130, .06), (r + .130, .075), (r + .115, .075)], poppy, 96, place=q, closed=True)
    [lathe('Rim bolt', [(.010, .092), (.010, .100), (.0005, .102)], steel, 6, place=q @ turned('Z', 22.5 * k) @ T((r + .055, 0, 0))) for k in range(16)]; lathe('End glass', [(r, -.24), (.0005, -.24)], glass_, 64, place=q)
for x, out, open_ in ((0, V((-1, 0, 0)), 1), (LONG, V((1, 0, 0)), 1)):
    q = faces((x, 0, 0), out); lathe('End ring', [(1.06, .02), (.98, .20), (.74, .24), (PORT, .24), (PORT, -.30)], rack_white, 96, place=q); q = q @ T((0, 0, .24)); rim(q); door(q, UP_, open_)
    [rod('Hatch track', q @ V((0, 0, .012)) + V((0, y, .60)), q @ V((0, 0, .012)) + V((0, y, 1.55)), .014, steel, 10) for y in (-.50, .50)]; lathe('Neck lamp', [(PORT - .002, -.34), (PORT - .02, -.34), (PORT - .02, -.41), (PORT - .002, -.41)], soft_glow, 64, place=q, closed=True)
LAID = T((0, .30, 0)) @ turned('Z', 90)  # It was drawn with x along it.
for o in INTO.objects: o.matrix_basis = LAID @ o.matrix_basis

# The airlock: the side room. The whole room lets its air out. A wide hatch in its floor goes outside, and everything for a spacewalk hangs on the walls.
begin('side room'); A0, A1, ROUND, LOW_, HIGH_, OUT_Y, OUT_R, SHUT, SEAL, ASIDE = .95, 5.05, 1.60, -1.22, 1.28, 2.05, .78, -1.40, -1.47, 1.66
GEAR = INTO; R['INTO'] = library('cushions')
for half in (0, 180):
    for row, a in enumerate((-35.6, -1.7, 32.3)):
        for k in range(4): R['pad'](half - a if half else a, 16.3, A0 + .05 + 1.005 * k, A0 + 1.03 + 1.005 * k, ROUND, .055)
for o in list(R['INTO'].objects): o.data.materials.clear(); o.data.materials.append(padded); R['INTO'].objects.unlink(o); GEAR.objects.link(o); o.matrix_basis = along() @ o.matrix_basis
INTO = GEAR; hull(A0, A1, [(T((0, OUT_Y, -1.6)), OUT_R + .12), (T((0, 2.9, 1.6)), .23)], 1.62)
half_ = math.sqrt(ROUND ** 2 - LOW_ ** 2); carve(block('Floor', (half_ * 2, A1 - A0, .03), rack_gray, at=(0, (A0 + A1) / 2, LOW_ - .015)), [lathe('Hole', [(OUT_R + .02, -.2), (OUT_R + .02, .2)], rack_gray, 96, place=T((0, OUT_Y, LOW_)), caps=True)]); [block('Floor joint', (half_ * 2, .012, .004), seam, at=(0, y, LOW_)) for y in (3.10, 4.05)]; [block('Floor joint', (.012, 2.0, .004), seam, at=(x, 4.05, LOW_)) for x in (-.5, .5)]
q = T((0, OUT_Y, LOW_)); rim(q, OUT_R + .005, .13, 'Way out rim'); lathe('Way out slot', [(OUT_R + .11, LOW_ - .03), (OUT_R + .11, SEAL)], rack_dark, 96, place=T((0, OUT_Y, 0))); lathe('Shut ring', [(OUT_R, 0), (OUT_R + .09, 0), (OUT_R + .09, -.04), (OUT_R, -.04)], steel, 96, place=T((0, OUT_Y, SEAL)), closed=True); lathe('Way out', [(OUT_R, SEAL - .04), (OUT_R, -1.80)], rack_white, 96, place=T((0, OUT_Y, 0))); lathe('Way out lamp', [(OUT_R - .002, -1.56), (OUT_R - .02, -1.56), (OUT_R - .02, -1.61), (OUT_R - .002, -1.61)], soft_glow, 96, place=T((0, OUT_Y, 0)), closed=True); lathe('Way out lip', [(OUT_R - .004, -1.74), (OUT_R - .004, -1.80)], poppy, 96, place=T((0, OUT_Y, 0)))
def wide_hatch(q):
    """The hatch to space. It's flat, so it can slide under the floor."""
    r = OUT_R + .05; lathe('Wide hatch', [(r, .0), (r, .05), (r - .03, .06), (r - .07, .06), (r - .09, .03), (.24, .03), (.22, .06), (.17, .06), (.16, .03), (.0005, .03)], rack_white, 128, place=q); lathe('Wide hatch glass', [(.16, .045), (.0005, .045)], seam, 40, place=q)
    for k in range(12): u = q @ turned('Z', 30 * k); block('Wide hatch rib', (.50, .035, .03), rack_gray, place=u, at=(.49, 0, .045), r=.006); block('Wide hatch dog', (.07, .05, .035), steel, place=u @ turned('Z', 15), at=(r - .06, 0, .07), r=.008)
    for k in (0, 180): sweep('Wide hatch pull', [q @ turned('Z', k) @ V(x) for x in rounded([(.40, -.13, .03), (.40, -.13, .095), (.40, .13, .095), (.40, .13, .03)], .03, 6, False)], circle(.012, 12), poppy, up=(1, 0, 0))
wide_hatch(T((0, OUT_Y + ASIDE, SHUT)))
top_ = math.sqrt(ROUND ** 2 - HIGH_ ** 2); carve(block('Ceiling', (top_ * 2, A1 - A0, .03), rack_white, at=(0, (A0 + A1) / 2, HIGH_ + .015)), [lathe('Hole', [(.30, -.2), (.30, .2)], rack_white, 64, place=T((0, 2.9, HIGH_)), caps=True)])
u = faces((0, 2.9, HIGH_), UP_); lathe('Window way', [(.30, -.03), (.22, -.36)], padded, 64, place=u); lathe('Window rim', [(.39, 0), (.38, .03), (.31, .03), (.295, .01), (.295, -.05)], rack_dark, 64, place=u); lathe('Window band', [(.392, .002), (.405, .002), (.405, .016), (.392, .016)], poppy, 64, place=u, closed=True); lathe('Window glass', [(.222, -.35), (.0005, -.35)], glass_, 48, place=u)
for x in (-.72, .72): block('Lamp box', (.20, A1 - A0 - .3, .05), rack_dark, at=(x, 3.0, HIGH_ - .015), r=.012); [block('Lamp', (.12, .82, .012), strip, at=(x, 3.0 + .92 * k, HIGH_ - .045), r=.004) for k in (-1.5, -.5, .5, 1.5)]
neck(A0); neck(A1, 6.0)
for y, way in ((A0, BACK), (A1, AHEAD_)):  # These two swing up under the ceiling when they open.
    end_wall(y, way, 0, None, 1.64); q = faces((0, y, 0), way); copy(R['HATCH_'], q @ T((0, 0, .036)) @ Matrix.Scale(COVERS, 4)); [block('Hinge', (.06, .10, .16), steel, at=(x, y - way.y * .06, .66), r=.01) for x in (-.16, .16)]; rod('Hinge pin', (-.24, y - way.y * .10, .665), (.24, y - way.y * .10, .665), .018, steel)
# The air panel is the large ship's.
PANEL = library('air panel'); P_ = R['P'].inverted()
MOVES = {}  # What moves or lights up on it.
for n_ in ('room', 'air hand', 'valve lever', 'signal go', 'signal stop'):
    for o in bpy.data.collections['Airlock ' + n_].objects:
        c = [o.matrix_basis @ V(k) for k in o.bound_box]; c = sum(c, V()) / 8
        if o.name.split('.')[0] not in ('Cushion', 'Room rib', 'Suit hose', 'Hose hook', 'Air pipe') and c.x < -.85 and abs(c.y) < .45: k = o.copy(); PANEL.objects.link(k); k.matrix_basis = P_ @ o.matrix_basis; MOVES.update({k.name: n_} if n_ != 'room' else {})
INTO = GEAR; p = frame((-1.33, OUT_Y, .12), (-1, 0, 0)); copy(PANEL, p); PANEL_AT = p; [sweep('Air pipe', [p @ V(c) for c in rounded([(x, .30, .62), (x, -.015, .62), (x, -.015, -.74), (x, .30, -.74)], .08, 8, False)], circle(.024, 16), steel, up=(0, 1, 0)) for x in (-.36, .36)]; block('Panel back', (.62, .16, .74), rack_gray, place=p, at=(0, .12, 0), r=.01)
for k, y in enumerate((3.45, 4.45)):  # Two suits, each in its frame, and two jet packs across from them.
    q = T((-1.02, y, LOW_ + .02)) @ turned('Z', 90); copy(SUIT, q); [block('Suit post', (.05, .05, 1.75), steel, place=q, at=(x, .44, .98), r=.008) for x in (-.30, .30)]; [block('Suit bar', (.66, .04, .06), rack_dark, place=q, at=(0, .42, z), r=.01) for z in (.55, 1.62)]; [block('Suit clamp', (.07, .16, .07), poppy, place=q, at=(x, .36, 1.62), r=.012) for x in (-.24, .24)]; block('Foot plate', (.52, .44, .03), rack_dark, place=q, at=(0, -.02, -.005), r=.01)
    q = T((.70, y, LOW_ - .10)) @ turned('Z', -90); copy(PACK, q)
    for x in (-.262, .262): block('Pack post', (.045, .05, 1.25), steel, place=q, at=(x, .80, 1.10), r=.008); [block('Pack clamp', (.07, .12, .07), poppy, place=q, at=(x, .75, z), r=.012) for z in (1.50, 1.12)]
p = frame((1.50, OUT_Y, 0), (1, 0, 0)); [grab(p @ T((x, -.03, .05)) @ turned('Y', 90), .95) for x in (-.62, .62)]
for k, x in enumerate((-.25, .25)):  # Tethers, coiled up, and a bag of tools.
    h = p @ T((x, -.05, .42)); block('Tether hook', (.07, .08, .05), rack_dark, place=h, at=(0, .0, .10), r=.008); sweep('Tether', [h @ V(((.11 + .004 * math.sin(3 * t)) * math.cos(t), -.03 - .009 * t / 2.1, -.05 + .15 * math.sin(t))) for t in [2 * math.pi * e / 36 + math.pi / 2 for e in range(145)]], circle(.008, 8), (poppy, yellow)[k], up=(1, 0, 0)); block('Tether clip', (.03, .02, .09), steel, place=h, at=(.11, -.06, -.20), r=.006)
bag(p @ T((0, .02, -.22)), (.62, .24, .42), bag_gray); [grab(frame((x, 4.1, HIGH_ - .01), UP_, (1, 0, 0)), 1.1) for x in (-.42, .42)]

for c in INSIDE.values(): scene().collection.children.unlink(c)

# One station, to look through: the node with a room on each side.
PLACED = {'node': Matrix()}
def put(name, to):
    """Joins a room to a port, turned so its up is as near to ours as it gets. Gives back its far port."""
    PLACED[name] = max((to @ turned('Z', a) @ along().inverted() for a in (0, 90, 180, 270)), key=lambda m: (m.to_3x3() @ UP_).z + .01 * (m.to_3x3() @ UP_).y); return PLACED[name] @ along() @ PORTS[name][-1] if len(PORTS[name]) > 1 else None
n_ = [along() @ q for q in PORTS['node']]; port_ = lambda way: max(n_, key=lambda q: (q.to_3x3() @ UP_).dot(V(way)))
put('long lab', port_((0, 1, 0))); put('short lab', put('living room', port_((1, 0, 0)))); put('side room', port_((-1, 0, 0))); put('window', port_((0, 0, -1)))
piece('rooms'); [copy(INSIDE[n], m) for n, m in PLACED.items()]
def someone(view, who, room_, m): piece('people ' + view); [copy(w, PLACED[r] @ q) for w, r, q in zip(who, room_, m)]
someone('long lab', (REACH, REST), ('long lab',) * 2, (T((-.10, 4.35, -1.02)) @ turned('Z', -88), T((.30, 7.0, -.85)) @ turned('Z', 160) @ turned('X', 14)))
someone('short lab', (REACH,), ('short lab',), (T((.05, 4.0, -1.02)) @ turned('Z', 92),))
someone('node', (LOOK,), ('window',), (T((.12, .62, .10)) @ turned('X', -90),))
someone('window', (FLYING,), ('window',), (FLIES @ T((0, 0, .06)) @ turned('Z', 180),))
piece('work outside'); w_ = PLACED['window'] @ FLIES; m_ = w_ @ T((1.5, 6.0, 4.6)) @ turned('Z', 25) @ turned('Y', 65); foot_ = w_ @ T((-4.6, 3.6, -1.2)); copy(PARTS['wing']['packed'], m_); robot_arm(foot_, reach(foot_, m_ @ on(UP, 90, .84, .70)))  # What the arm is doing out there.
someone('living room', (REST, REACH), ('living room',) * 2, [LAID.copy() @ m for m in (T((CX + .75, .78, FLOOR + .04)) @ turned('Z', 14), T((CX + .10, -.98, FLOOR + .06)) @ turned('Z', 172))])
someone('side room', (LEAVING,), ('side room',), (T((.02, OUT_Y + .05, -2.25)) @ turned('Z', 200),))

# The two parts whose outsides have changed.
piece('hulls'); copy(PARTS['living room']['open'], T((64, 0, 0)) @ turned('Z', 90) @ along()); copy(PARTS['side room']['open'], T((71.6, 0, 0)) @ turned('Z', 90) @ along() @ turned('Z', 72))

VIEWS = {  # The room, then eye and target in it, lens, brightness, shape, and the sun.
    'long lab': ('long lab', (-.30, 1.45, .30), (.12, 6.0, -.10), 15, .05, (16, 10), (-.6, -.5, .62)), 'short lab': ('short lab', (.30, 1.55, .30), (-.15, 5.2, -.12), 15, .05, (16, 10), (-.6, -.5, .62)),
    'node': ('node', (-.78, 1.58, .80), (.20, 3.05, -.70), 12, .30, (16, 10), (-.35, .2, .92)), 'lab window': ('long lab', (.62, 3.05, .22), (-1.30, 3.80, -.06), 16, .25, (16, 10), (-.6, -.5, .62)), 'window': ('window', (.88, 1.50, .40), (-.16, 1.34, -.60), 14, .45, (16, 10), (-.35, .2, .92)), 'window seat': ('window', (0, 1.80, .34), (0, 1.66, -.85), 13, .45, (16, 10), (-.35, .2, .92)), 'window controls': ('window', (-.10, 1.52, .02), (.06, 1.06, -.78), 20, .45, (16, 10), (-.35, .2, .92)),
    'living room': ('living room', (-.45, 1.20, .62), (.25, 4.6, -.45), 13, .95, (16, 10), (.85, -.4, .3)), 'living side': ('living room', (1.9, 4.9, .45), (-1.4, 2.6, -.20), 14, .95, (16, 10), (.85, -.4, .3)),
    'side room': ('side room', (.10, 1.06, .78), (-.05, 3.6, -.72), 13, .25, (16, 10), (-.35, .2, .92)), 'side back': ('side room', (-.05, 4.62, .80), (.05, 2.0, -.75), 13, .25, (16, 10), (-.35, .2, .92)), 'hulls': (None, (62.0, -14.5, 1.2), (64.3, 0, -.1), 34, .6, (16, 10), (-.55, -.70, .35))}
def shoot(view, wide=1200, samples=48):
    import os
    os.makedirs(ROOT + 'out/station', exist_ok=True); room_, eye, to, lens_, bright, (a, b), sun = VIEWS[view]; m = PLACED.get(room_, Matrix()); s.camera = camera(view, m @ V(eye), m @ V(to), lens_, math.pi if view.startswith('window') else 0); sky(sun, 3.5, bright)
    for c in bpy.data.collections:
        if c.name.startswith(KIND + 'people '): c.hide_render = c.name != KIND + 'people ' + view
    bpy.data.collections[KIND + 'rooms'].hide_render = view == 'hulls'; bpy.data.collections[KIND + 'hulls'].hide_render = view != 'hulls'
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/station/inside ' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
