"""Suited crew. They're here to show the cabin's size, so nobody has a face: the visors are gold."""
from mathutils.bvhtree import BVHTree
suit = paint('suit', '#e6e3db', .82, grain=.5, grain_size=900, edge=0, wear=.35)
boot = paint('boot', '#2a2c30', .55, grain=.3, grain_size=700, edge=0)
helmet = paint('helmet', '#eeece6', .22, coat=.6, edge=0)
visor = paint('visor', '#e0a23c', .06, 1., coat=1., edge=0)

def lump(parts):
    """Soft tubes joined into one skin. Each part is (from, to, radius, radius), or a list of points with radii."""
    v, f = [], []
    for a, b, ra, rb in parts:
        a, b = V(a), V(b); d = (b - a); n = max(2, int(d.length / .03)); d = d.normalized() if d.length > 1e-6 else V((0, 0, 1)); x = d.orthogonal().normalized(); y = d.cross(x); at = len(v); S = 20
        ring = [(a - d * ra * math.cos(q), ra * math.sin(q)) for q in [math.pi / 2 * k / 6 for k in range(1, 7)]] + [(a.lerp(b, k / n), ra + (rb - ra) * k / n) for k in range(1, n)] + [(b + d * rb * math.cos(q), rb * math.sin(q)) for q in [math.pi / 2 * k / 6 for k in range(6, 0, -1)]]
        for c, r in ring: v += [c + (x * math.cos(2 * math.pi * k / S) + y * math.sin(2 * math.pi * k / S)) * r for k in range(S)]
        f += [(at + j * S + k, at + j * S + (k + 1) % S, at + (j + 1) * S + (k + 1) % S, at + (j + 1) * S + k) for j in range(len(ring) - 1) for k in range(S)] + [tuple(at + k for k in reversed(range(S))), tuple(at + (len(ring) - 1) * S + k for k in range(S))]
    return v, f
def skin(name, parts, m, place, voxel=.010, smooth=8, folds=0.):
    o = facing(thing(name, *lump(parts), m, smooth=0)); r = o.modifiers.new('Skin', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True
    q = o.modifiers.new('Soft', 'SMOOTH'); q.iterations = smooth; q.factor = .5
    if folds:
        x = bpy.data.textures.get('Cabin folds') or bpy.data.textures.new('Cabin folds', 'CLOUDS'); x.noise_scale = .045; x.noise_depth = 1; w = o.modifiers.new('Folds', 'DISPLACE'); w.texture = x; w.strength = folds; w.mid_level = .5; w.texture_coords = 'LOCAL'
    scene().view_layers[0].update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; o.matrix_world = place; return o

def on(d, n, x=0.): p, up = spine(d); return p + up * n + V((x, 0, 0))
HIP, KNEE, ANKLE = [lambda k: on(.96, .115, k * .095), lambda k: V((k * .125, -.50, .225)), lambda k: V((k * .135, -.905, -.035))]
SHOULDER, ELBOW, WRIST = [lambda k, lap: on(.42, .125, k * .195), lambda k, lap: V((k * .290, .150, .285)) if k == lap else V((k * .315, .085, .300)), lambda k, lap: V((k * .150, -.090, .325)) if k == lap else V((k * .325, -.170, .345))]
def ring(name, a, b, t, r, wide, m, place):
    """A band round a limb, t of the way from a to b."""
    d = (b - a).normalized(); lathe(name, [(r - .006, -wide / 2), (r, -wide / 2 + .003), (r, wide / 2 - .003), (r - .006, wide / 2)], m, 40, place=place @ Matrix.Translation(a.lerp(b, t)) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())

def body_parts(lap=0):
    out = [(on(.44, .125, -.12), on(.44, .125, .12), .105, .105), (on(.52, .135, -.075), on(.52, .135, .075), .130, .130), (on(.68, .130, -.055), on(.68, .130, .055), .125, .125), (on(.86, .125, -.065), on(.86, .125, .065), .125, .125), (on(.96, .12, -.08), on(.96, .12, .08), .115, .115), (on(.44, .125), on(.33, .125), .085, .080)]
    for k in (-1, 1): out += [(HIP(k), KNEE(k), .098, .076), (KNEE(k), KNEE(k).lerp(ANKLE(k), .46), .074, .060), (SHOULDER(k, lap), ELBOW(k, lap), .074, .058), (ELBOW(k, lap), ELBOW(k, lap).lerp(WRIST(k, lap), .85), .058, .047)]
    return out
def rider(place, lap):
    """lap is the side whose hand rests on a leg. The other one is on the arm rest."""
    P = place; skin('Suit', body_parts(lap), suit, P, folds=.024)
    for k in (-1, 1):
        a, b = KNEE(k), ANKLE(k); mid = a.lerp(b, .50); toe = b + V((0, -.115, .115)); heel = b + V((0, -.030, -.018)); skin('Boot', [(mid, b, .072, .056), (b, heel, .054, .046), (heel, b + V((0, -.085, .070)), .045, .044), (b + V((0, -.06, .04)), toe, .046, .038)], boot, P, .007, 6)
        t = (toe - heel).normalized(); sweep('Sole', curve([heel - t * .030 + V((0, -.030, -.034)), heel + V((0, -.032, -.034)), heel.lerp(toe, .5) + V((0, -.032, -.030)), toe + V((0, -.030, -.026)), toe + t * .030 + V((0, -.020, -.014))], 6), round_rect(.088, .020, .008), rubber, up=(0, .7, .7), place=P)
        ring('Boot top', a, b, .45, .079, .024, piping, P); ring('Boot strap', a, b, .80, .066, .020, strap, P)
        e, w = ELBOW(k, lap), WRIST(k, lap); ring('Cuff', e, w, .80, .056, .024, steel, P); d = (w - e).normalized()
        hand = w + V((-k * .012, -.045, -.010)); fingers = [(hand + V((x, -.035, .012)), hand + V((x * 1.05 - k * .004, -.075, -.018)), .0125, .011) for x in (-.027, -.009, .009, .027)]
        skin('Glove', [(e.lerp(w, .82), w, .044, .038), (w, hand, .036, .036), (hand + V((-.016, 0, 0)), hand + V((.016, -.03, .006)), .030, .026), (hand + V((-k * .025, .0, 0)), hand + V((-k * .052, -.045, -.004)), .015, .012)] + fingers, boot, P, .005, 4)
        s, e = SHOULDER(k, lap), ELBOW(k, lap); ring('Arm band', s, e, .50, .0765, .022, piping, P)
    # The helmet: its face looks the way the seat faces.
    c, up = on(.145, .150), spine(.2)[1]; top = (spine(0)[0] - spine(.25)[0]).normalized(); H = P @ frame(c, -up, top)
    n, S = 32, 64; e = V((.148, .165, .172)); at = lambda a, t, r=1.: V((e.x * r * math.cos(t) * math.sin(a), -e.y * r * math.cos(t) * math.cos(a), e.z * r * math.sin(t)))
    v = [at(2 * math.pi * k / S, -math.pi / 2 + math.pi * (j + .001) / (n + .002)) for j in range(n + 1) for k in range(S)]; thing('Helmet', v, [(j * S + k, j * S + (k + 1) % S, (j + 1) * S + (k + 1) % S, (j + 1) * S + k) for j in range(n) for k in range(S)], helmet, place=H, smooth=80)
    edge = [(1.02 * math.copysign(abs(math.cos(t)) ** .72, math.cos(t)), -.06 + .60 * math.copysign(abs(math.sin(t)) ** .78, math.sin(t))) for t in [2 * math.pi * k / 72 for k in range(72)]]
    v = [at(0, -.06, 1.022)] + [at(a * q, -.06 + (t + .06) * q, 1.022) for q in [k / 14 for k in range(1, 15)] for a, t in edge]; m = len(edge)
    thing('Visor', v, [(0, 1 + k, 1 + (k + 1) % m) for k in range(m)] + [(1 + j * m + k, 1 + (j + 1) * m + k, 1 + (j + 1) * m + (k + 1) % m, 1 + j * m + (k + 1) % m) for j in range(13) for k in range(m)], visor, place=H, smooth=80)
    p = [at(a, t, 1.02) for a, t in edge]; sweep('Visor rim', p, round_rect(.013, .012, .004), boot, up=[V((q.x / e.x ** 2, q.y / e.y ** 2, q.z / e.z ** 2)).normalized() for q in p], closed=True, place=H)
    for k in (-1, 1): lathe('Visor hinge', [(.026, .0), (.026, .010), (.021, .015), (.0005, .015)], steel, 32, place=H @ Matrix.Translation((k * .143, .010, -.01)) @ Matrix.Rotation(k * math.pi / 2, 4, 'Y'))
    a, b = on(.33, .125), on(.24, .135); ring('Neck ring', a, b, .1, .108, .030, brass, P); ring('Neck seal', a, b, .55, .100, .035, boot, P)
    # A small panel and two hoses on the chest.
    d, up = .60, spine(.60)[1]; hit = BODY.ray_cast(on(d, .7), -up, .7)[0]; q = P @ frame(hit, -up, spine(.4)[0] - spine(.8)[0]); b = prism('Chest panel', round_rect(.105, .070, .012), -.014, .02, wing, place=q)
    for k, m in ((-1, steel), (0, orange), (1, steel)): lathe('Chest dial', [(.011, .012), (.011, .018), (.008, .021), (.0005, .021)], m, 24, place=q @ Matrix.Translation((k * .030, 0, .008)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))

piece('crew'); o = skin('Suit', body_parts(), suit, Matrix(), folds=.012); BODY = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons]); piece('crew')
for i in CREW: x, y, turn, stick = SEATS[i]; rider(Matrix.Translation((x, y, .74)) @ Matrix.Rotation(math.radians(-turn), 4, 'Z'), -1 if x > 0 else 1)
