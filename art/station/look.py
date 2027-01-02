"""Pictures of the station's parts: packed, open, in the rockets, and joined. SET="SHOW = 'packed,open,noses,bay,small,big'" art/on-mini.sh art/station/look.py art/shoot.py."""
SUIT = {'ROOT': ROOT, '__name__': 'spacewalk'}; exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), SUIT); SUIT['drift']().show(); FLOATING = SUIT['frozen'](); SUIT['stand']().show(); UPRIGHT = SUIT['frozen']()
for name_ in ('parts', 'pieces'): exec(compile(open(ROOT + 'art/station/' + name_ + '.py').read(), name_ + '.py', 'exec'), globals())
bpy.context.window_manager.windows[0].scene = scene(); person = library('floating person'); [INTO.objects.link(bpy.data.objects.new(n_, m_)) for n_, m_ in FLOATING]; rider = library('standing person'); [INTO.objects.link(bpy.data.objects.new(n_, m_)) for n_, m_ in UPRIGHT]

def row(name, what, gap=1.0):
    """Parts next to each other, as (part, state, turn)."""
    piece(name); x = 0
    for n, state, turn in what:
        q = [turned('Z', turn) @ o.matrix_basis @ v.co for o in PARTS[n][state].objects if o.type == 'MESH' for v in o.data.vertices]; lo, hi = min(v.x for v in q), max(v.x for v in q); copy(PARTS[n][state], T((x - lo, 0, 0)) @ turned('Z', turn)); x += hi - lo + gap
    return x - gap
LONG = row('packed', [(n, 'packed', t) for n, t in (('node', 20), ('window', 20), ('short lab', 30), ('long lab', 30), ('side room', 60), ('living room', 0), ('truss', 25), ('wing', 15), ('radiator', 15), ('arm', 60))]); copy(person, T((LONG - 6.2, -1.5, 5.2)) @ turned('Z', 200))
OPENED = row('open', [('living room', 'packed', 0), ('living room', 'open', 0), ('radiator', 'packed', 15), ('radiator', 'open', 25), ('arm', 'packed', 60), ('arm', 'open', 12), ('wing', 'packed', 10), ('wing', 'open', 10)]); copy(person, T((8.2, -2.6, 9.0)) @ turned('Z', 160))

# The arm: packed, reaching, a hand about to close on a post, and someone riding on it.
def foot_plate(q):
    """What someone rides on. The hand holds it by the post underneath."""
    grip(q); u = q @ OVER; prism('Foot plate', round_rect(.62, .46, .07), 0, .035, gray, place=u @ turned('X', 90) @ T((0, -.035, 0)))
    for x in (-.14, .14): block('Foot pad', (.15, .34, .012), frame_, place=u, at=(x, 0, .040), r=.005); sweep('Foot strap', rounded([(x - .085, -.05, .03), (x - .085, -.05, .17), (x + .085, -.05, .17), (x + .085, -.05, .03)], .05, 6, False), round_rect(.05, .010, .004, 2), poppy, up=(0, 1, 0), place=u)
piece('arm'); copy(PARTS['arm']['packed'], turned('Z', 65)); copy(PARTS['arm']['open'], T((4.2, 0, 0))); copy(person, T((-2.6, -.6, 2.0)) @ turned('Z', 160))
at_ = T((24, 0, 0)); copy(PARTS['arm']['open'], at_); m_ = at_ @ arm_hand(ARM_POSTS[0], REACHING) @ T((0, 0, .42)) @ OVER; copy(PARTS['wing']['packed'], m_ @ on(UP, 90, .84, .70).inverted())
HELD = at_ @ arm_hand(ARM_POSTS[0], REACHING)
up_ = T((40, 0, 0)); copy(BARE, up_); q_ = up_ @ T((6.6, -.6, 7.2)) @ turned('Y', 14) @ turned('Z', 25); foot_plate(q_ @ OVER); copy(rider, q_ @ T((0, 0, .046))); robot_arm(up_ @ ARM_POSTS[0], reach(up_ @ ARM_POSTS[0], q_ @ OVER)); RODE = q_.translation.copy()

lining = paint('nose lining', '#7d2a1d', .6); composite = paint('nose skin', '#1b1c1f', .42, grain=.1); bay_wall = paint('bay wall', '#cfc8b8', .8, grain=.3); deck = paint('deck', '#4d5155', .6, .3)
def half(name, outline, a0, a1, m, q):
    """An outline of (radius, height) swept part of the way round."""
    n, k = len(outline), 96; v = [(r * math.cos(t), r * math.sin(t), z) for t in [math.radians(a0 + (a1 - a0) * i / k) for i in range(k + 1)] for r, z in outline]
    return facing(thing(name, v, [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(k) for j in range(n)] + [tuple(range(n)), tuple(k * n + j for j in range(n))], m, place=q, smooth=30))
def nose(q, name):
    """The medium rocket's nose, cut in half, with a part in it."""
    zs = [-1.4, 0, 2, 4, 6.9] + [6.9 + 5.69 * (1 - (1 - k / 24) ** 2) for k in range(1, 25)]; wide_ = lambda z: nose_room(z) + .11
    half('Nose skin', [(wide_(z), z) for z in zs] + [(max(wide_(z) - .05, .0005), z - .02) for z in reversed(zs)], 0, 180, composite, q); half('Nose lining', [(max(wide_(z) - .055, .001), z - .01) for z in zs] + [(max(nose_room(z), .0005), z - .05) for z in reversed(zs)], 0, 180, lining, q)
    lathe('Release ring', [(.0005, -.45), (2.3, -.45), (2.3, 0), (2.0, 0), (1.95, -.10), (.0005, -.10)], deck, 128, place=q); stand(q, 1.95); copy(PARTS[name]['packed'], q @ T((0, 0, CONE)) @ turned('Z', 25))
piece('noses'); NOSED = ('short lab', 'node', 'living room', 'side room', 'truss', 'arm'); [nose(T((7.0 * k, 0, 0)), n) for k, n in enumerate(NOSED)]
def bay_with(name, q):
    """The large ship's bay, seen through its open door."""
    half('Bay wall', [(4.62, 0), (4.62, 12.55), (4.80, 12.55), (4.80, 0)], -52.5, 232.5, bay_wall, q)
    for z0, z1 in ((0, .15), (11.15, 12.55)): half('Bay wall', [(4.62, z0), (4.62, z1), (4.80, z1), (4.80, z0)], 232.5, 307.5, bay_wall, q)
    lathe('Bay floor', [(.0005, -.2), (4.80, -.2), (4.80, 0), (.0005, 0)], deck, 128, place=q)
    for k in range(20): a = -52.5 + 15 * k; r = 4.56; rod('Bay rib', (r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), 0), (r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), 12.5), .05, alu, 10, q)
    for x in (-.24, .24): rod('Ladder side', (x, .40, 0), (x, .40, 12.5), .028, poppy, 16, q)
    for k in range(41): rod('Ladder step', (-.24, .40, .30 * (k + 1)), (.24, .40, .30 * (k + 1)), .017, alu, 10, q)
    at_ = q @ T((0, fits(name)[4], 0)); stand(at_, 1.5); copy(PARTS[name]['packed'], at_ @ T((0, 0, CONE)) @ turned('Z', TURNS.get(name, 0)))
piece('bay'); bay_with('long lab', UP); bay_with('truss', T((11, 0, 0))); copy(person, T((-3.2, -5.6, 3.2)) @ turned('Z', 150))

# Two stations, to show that the parts go together. Players can put them together any other way.
AHEAD = turned('X', 90)  # The first part's port looks back along -y, where the small capsule docks.
def first(name): m = along(); copy(PARTS[name]['open'], m); return [m @ p for p in PORTS[name]]
SUN_SMALL, SUN_BIG = (-.62, -.50, .62), (-.55, -.50, .68)
def to_sun(p, sun): return max(range(0, 360, 5), key=lambda a: -(p @ turned('Z', a)).to_3x3().col[1].dot(V(sun)))  # How far to turn a wing so its cells face the sun.
def port_to(ports, way): return max(ports, key=lambda p: (p.to_3x3() @ V((0, 0, 1))).dot(V(way)))
piece('small'); n_ = first('node'); joined('short lab', port_to(n_, (0, 1, 0))); joined('window', port_to(n_, (0, 0, -1))); joined('living room', port_to(n_, (0, 0, 1)))
for w in (-1, 1): p = port_to(n_, (w, 0, 0)); joined('wing', p, spin=to_sun(p, SUN_SMALL))
visitor()
piece('big'); n_ = first('node'); joined('living room', joined('long lab', port_to(n_, (0, 1, 0)))[1]); joined('window', port_to(n_, (0, 0, -1))); joined('short lab', port_to(n_, (1, 0, 0))); joined('side room', port_to(n_, (-1, 0, 0)))
t_ = None
for spin_ in (0, 90):  # The truss lies across the station, whichever way its port is turned.
    m_ = port_to(n_, (0, 0, 1)) @ turned('Z', spin_) @ FLIP @ PORTS['truss'][7].inverted()
    if t_ is None and abs((m_.to_3x3() @ V((0, 0, 1))).x) > .9: t_ = joined('truss', port_to(n_, (0, 0, 1)), 7, spin_)
ARM_AT = port_to(t_, (0, 0, 1)) @ turned('Z', 100); copy(BARE, ARM_AT); [joined('radiator', p, spin=0 if p.to_3x3().col[0].z ** 2 < .5 else 90) for p in t_[2:6] if (p.to_3x3() @ V((0, 0, 1))).y > .9]
for w in (-1, 1):
    end_ = port_to(t_[:2], (w, 0, 0)); spin_ = next(a for a in (0, 90, 180, 270) if (end_ @ turned('Z', a) @ FLIP @ PORTS['truss'][0].inverted() @ PORTS['truss'][6]).to_3x3().col[2].z > .9); e_ = joined('truss', end_, 0, spin_)
    for p in e_[2:6]:
        if p.translation.x < 0 and p.translation.x > -9 and (p.to_3x3() @ V((0, 0, 1))).y < 0: NEXT = p; continue  # The arm is bringing this one.
        joined('wing', p, spin=to_sun(p, SUN_BIG))
m_ = max((NEXT @ T((0, 0, 2.3)) @ turned('Z', a) for a in (0, 90, 180, 270)), key=lambda m: (m @ on(UP, 90, .84, .70)).col[2].z); copy(PARTS['wing']['packed'], m_); BRINGS = reach(ARM_AT @ ARM_POSTS[0], m_ @ on(UP, 90, .84, .70))
robot_arm(ARM_AT @ ARM_POSTS[0], BRINGS); visitor()

def sees(foot, a, near):
    """Where a camera on the arm is, and a point it looks at: the one on the far hand, or the one by the elbow."""
    h = arm_hand(foot, a); c = h @ OVER @ turned('Z', 90) @ T((.345, 0, .18)); u = h @ OVER @ turned('Z', a[6]) @ T((0, 0, WRIST)) @ yaw_(-a[5]) @ T((0, 0, NECK)) @ turned('X', a[4]) @ T((BESIDE - .48, 0, BOOM - .62))
    return (c.translation, c @ V((-.345, 0, -.42))) if near else (u.translation, h.translation)
BY_ARM = (ARM_AT @ ARM_POSTS[0], BRINGS)
SHOWN = ('packed', 'open', 'arm', 'noses', 'bay', 'small', 'big'); FRONT = (-.45, -.75, .55)
VIEWS = {  # Eye, target, lens, shape of the picture, and the sun.
    'packed': ((LONG / 2 - 4, -62, 12), (LONG / 2, 0, 4.9), 50, (24, 8), FRONT), 'open': ((OPENED / 2 - 3, -60, 13), (OPENED / 2, 0, 8.6), 50, (20, 11), FRONT),
    'arm': ((5.2, -26, 7.5), (5.6, 0, 4.4), 50, (16, 10), FRONT), 'arm hand': (HELD.translation + V((1.9, -2.9, .10)), HELD.translation + V((.1, 0, -.04)), 42, (16, 10), FRONT), 'arm rider': (RODE + V((2.2, -6.2, 1.2)), RODE + V((-1.3, 0, .0)), 30, (16, 10), FRONT),
    'noses': ((17.5, -60, 9), (17.5, 0, 5.3), 47, (24, 9), FRONT), 'bay': ((5.5, -34, 8.5), (5.5, 0, 6.1), 46, (16, 10), (-.20, -.90, .35)),
    'small': ((-22, -18, 12), (0, 4.4, 1.8), 27, (16, 10), SUN_SMALL), 'big': ((-34, -33, 27), (.5, 3.2, 1.2), 36, (16, 10), SUN_BIG), 'big arm': ((-17, -17, 13), (-4.0, -1.8, 5.2), 34, (16, 10), SUN_BIG), 'arm sees hand': (*sees(at_ @ ARM_POSTS[0], REACHING, True), 20, (16, 10), FRONT), 'big sees elbow': (*sees(*BY_ARM, False), 20, (16, 10), SUN_BIG), 'big under': ((-27, -24, -13), (-1.0, 6.0, .2), 30, (16, 10), (-.68, -.55, -.05))}
fill = bpy.data.objects.new('Station fill', bpy.data.lights.new('Station fill', 'SUN')); s.collection.objects.link(fill); fill.data.energy = .55; fill.data.angle = math.radians(120); fill.data.color = linear('#bcd6f5')[:3]; fill.rotation_euler = V((0, 0, -1)).to_track_quat('Z', 'Y').to_euler()  # Light that comes back up from Earth.
def shoot(view, wide=1200, samples=48):
    import os
    os.makedirs(ROOT + 'out/station', exist_ok=True); eye, to, lens_, (a, b), sun = VIEWS[view]; s.camera = camera(view, eye, to, lens_); sky(sun)
    for n in SHOWN: bpy.data.collections[KIND + n].hide_render = n != view.split()[0]
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/station/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
