"""A seat in the manner of a fighter jet's, next to the one from the small capsule, to choose from. In a seat's own place the hips are at 0 and the feet point to -y, as in seats.py.
Run it with SET="PARTS = ['people', 'room', 'deck', 'fighter']; SHOW = 'seat front,seat back'" art/on-mini.sh art/ship-cabin/build.py art/shoot.py."""
import os
from mathutils.bvhtree import BVHTree
gray = paint('seat gray', '#51565b', .45, .25, grain=.12, grain_size=900, edge=.004, wear=.35); gray2 = paint('seat light gray', '#8b9092', .42, .3, grain=.1, grain_size=900, edge=.004, wear=.3); olive = paint('seat pad', '#5f6350', .92, grain=.8, grain_size=1300, edge=0, wear=.15); olive2 = paint('seat pad edge', '#474a3d', .92, grain=.6, grain_size=1300, edge=0); belt = paint('harness', '#1b1c1f', .75, grain=.4, grain_size=2200, edge=0); alert = paint('handle', '#e0a01c', .5); black_ = paint('handle black', '#141416', .6); knob = paint('seat knob', '#d9481f', .45)
O_ = V((0, .13, .105)); UP_ = V((0, .63, .535)).normalized(); FACE_ = V((0, -UP_.z, UP_.y)); BACK_ = frame(O_, -FACE_, UP_)  # On the back's surface: x runs across, y goes into the seat and z climbs it.
def soften(o, w, n=4): b = o.modifiers.new('Edge', 'BEVEL'); b.width = w; b.segments = n; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50); return o
SIDEWAYS = turned('Z', 90)
def slab(name, outline, x0, x1, m, P): return prism(name, outline, -x1, -x0, m, place=P @ SIDEWAYS)  # An outline in (y, z), between two places across.
def pad(P, x, z0, z1, w, thick):
    """A flat cushion with a seam round it."""
    z = (z0 + z1) / 2; q = P @ BACK_ @ T((x, 0, z)); soften(prism('Pad', round_rect(w, z1 - z0, .035), 0, thick, olive, place=q), .016); sweep('Pad seam', [V((a, thick * .45, b)) for a, b in round_rect(w + .002, z1 - z0 + .002, .036)], circle(.004, 8), olive2, up=(0, 1, 0), closed=True, place=q)
insert_ = paint('soft cushion', '#6b7177', .95, grain=.9, grain_size=1100, edge=0); side_ = paint('soft side', '#3a3f45', .92, grain=.7, grain_size=1300, edge=0)
def plump(P, d0, d1, body=None, channels=2, half=1., fat=.022):
    """A thick cushion shaped to the body, from d0 to d1 along the seat's middle line. Its sides rise, and it gives way under whoever sits there."""
    nd, ns = max(12, int((d1 - d0) / .009)), 56; v, up = [], []
    for i in range(nd + 1):
        d = d0 + (d1 - d0) * i / nd; n = spine(d)[1]; narrow = 1 - .10 * max(0, min(1, (d - .70) / .12))
        for j in range(ns + 1):
            q = (-1 + 2 * j / ns) * half; e = min((d - d0), (d1 - d), (half - abs(q)) * .30) / .040; e = max(0, min(1, e)); lift = fat - .034 * (1 - math.sqrt(1 - (1 - e) ** 2))
            if abs(q) < .56: c = (d - d0) / (d1 - d0) * channels % 1; lift -= .012 * (1 - min(1, min(c, 1 - c) * (d1 - d0) / channels / .022) ** .5)
            lift -= .010 * (1 - min(1, abs(abs(q) - .58) / .03) ** .5); p = seat(d, q, lift); p.x *= narrow; v.append(p); up.append(n)
    if body:
        W = ns + 1; down = [0.] * len(v)
        for i, (p, n) in enumerate(zip(v, up)):
            h = body.ray_cast(p - n * .10, n, .106)
            if h[0]: down[i] = max(0, .1045 - h[3])
        for _ in range(3): down = [max(d, .5 * d + .125 * sum(down[j] if 0 <= j < len(down) else 0 for j in (i - 1, i + 1, i - W, i + W))) for i, d in enumerate(down)]
        v = [p - n * d for p, n, d in zip(v, up, down)]
    f = [(i * (ns + 1) + j, i * (ns + 1) + j + 1, (i + 1) * (ns + 1) + j + 1, (i + 1) * (ns + 1) + j) for i in range(nd) for j in range(ns)]
    o = thing('Soft cushion', v, f, [side_, insert_], of=[int(abs(-1 + 2 * (j + .5) / ns) * half < .58) for i in range(nd) for j in range(ns)], smooth=70, place=P)
    if o.data.polygons[len(f) // 2].normal.dot(up[len(up) // 2]) < 0: o.data.flip_normals()
    m = o.modifiers.new('Thick', 'SOLIDIFY'); m.thickness = .045; m.offset = -1; b = o.modifiers.new('Edge', 'BEVEL'); b.width = .012; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(60)
def fighter(P, floor, stick, body=None, soft=False, lying=None):
    """P is the seat's own place and floor the deck under it. soft gives it thick shaped cushions. body is what the straps go round and lying what presses into the cushions."""
    B = P @ BACK_
    if soft:
        for d0, d1, n, half in ((.015, .225, 2, .80), (.250, .800, 7, .97), (.822, LONG - .015, 7, .97)): plump(P, d0, d1, lying, n, half)
        a, b = CALF; n_ = V((0, -(b - a).z, (b - a).y)).normalized(); n_ = n_ if n_.y < 0 else -n_; q = P @ frame((a + b) / 2, -n_, a - b)  # Behind the calves.
        for k in (-1, 1): soften(prism('Calf pad', round_rect(.19, .215, .05), .0, .045, insert_, place=q @ T((k * .115, 0, 0))), .018); rod('Calf arm', q @ V((k * .12, .05, .02)), P @ V((k * .20, -.36, -.02)), .013, metal)
        soften(prism('Calf plate', round_rect(.40, .20, .03), .040, .058, gray, place=q), .004)
    else:
        for z0, z1, w in ((.015, .195, .43), (.205, .385, .43), (.395, .555, .40)): pad(P, 0, z0, z1, w, .055)
    soften(prism('Back plate', [(-.235, -.03), (.235, -.03), (.235, .40), (.205, .58), (-.205, .58), (-.235, .40)], .050, .085, gray, place=B), .006)
    for k in (-1, 1) if not soft else ():  # The back's edges, folded forward.
        soften(prism('Back edge', rounded([(-.02, -.03), (.09, -.03), (.09, .56), (.03, .56), (-.02, .38)], [.02, .01, .01, .03, .06], 5), -.006, .006, gray2, place=B @ T((k * .240, 0, 0)) @ turned('Z', 90) @ Matrix.Diagonal((1, 1, 1, 1))), .003)
    # The head box: a pad for the helmet, a bolster on each side, and the big box above it.
    if not soft: soften(prism('Head pad', round_rect(.25, .25, .04), .004, .06, olive, place=B @ T((0, 0, .715))), .016)
    soften(prism('Head box', rounded([(-.19, .575), (.19, .575), (.205, .90), (.165, .985), (-.165, .985), (-.205, .90)], .02, 4), .055, .20, gray, place=B), .010)
    for k in (-1, 1): soften(block('Head side', (.026, .13, .27), gray2, place=B, at=(k * (.225 if soft else .205), .050, .735)), .010); soft or soften(block('Head side pad', (.018, .10, .22), olive, place=B, at=(k * .186, .045, .735)), .007)
    block('Head cap', (.30, .10, .030), gray2, place=B, at=(0, .12, .992), r=.008); prism('Head label', round_rect(.15, .040, .004), .052, .06, plain_label, place=B @ T((0, 0, .905)))
    # Rails up the back, down to the deck.
    for k in (-1, 1):
        foot_ = B @ V((k * .15, .155, 0)); d = (B.to_3x3() @ V((0, 0, 1))).normalized(); t0 = -(foot_.z - floor.translation.z - .05) / d.z; block('Rail', (.052, .070, 1.02 - t0), gray2, place=B, at=(k * .15, .155, (1.02 + t0) / 2), r=.006); block('Rail groove', (.020, .074, .98 - t0), frame_dark, place=B, at=(k * .15, .155, (1.0 + t0) / 2))
        for z in (-.05, .12, .30, .48, .66, .84): block('Rail shoe', (.075, .050, .055), dark_metal, place=B, at=(k * .15, .112, z), r=.005); lathe('Shoe bolt', [(.010, 0), (.010, .006), (.0005, .007)], metal, 10, place=B @ T((k * .19, .112, z)) @ turned('Y', k * 90))
        e = floor @ V((k * .19, .62, .09)); t_ = B @ V((k * .15, .19, .46)); rod('Damper', e, t_, .018, metal); rod('Damper body', e, e.lerp(t_, .5), .031, dark_metal)
        block('Seat rail', (.07, 1.30, .05), dark_metal, place=floor, at=(k * .19, .08, .026), r=.008); e = floor @ V((k * .19, -.42, .05)); rod('Front leg', e, P @ V((k * .19, -.31, -.12)), .022, metal); block('Front foot', (.08, .10, .05), dark_metal, place=floor, at=(k * .19, -.42, .06), r=.008)
    for z in (-.05, .22, .46): block('Cross bar', (.30, .035, .045), gray, place=B, at=(0, .150, z), r=.005)
    lathe('Belt reel', [(.0005, -.07), (.045, -.07), (.045, .07), (.0005, .07)], dark_metal, 28, place=B @ T((0, .115, .36)) @ turned('Y', 90)); lathe('Catapult tube', [(.0005, -.16), (.034, -.16), (.034, .50), (.026, .52), (.0005, .52)], metal, 28, place=B @ T((0, .175, 0)))
    # The bucket.
    ds = [LONG - .53 + .50 * k / 24 for k in range(25)]; seat_pts = [spine(d) for d in ds]
    for a, b in ((0, 11), (12, 24)) if not soft else (): soften(sweep('Seat pad', [p - n * .040 for p, n in seat_pts[a:b + 1]], round_rect(.455, .072, .024), olive, up=[n for p, n in seat_pts[a:b + 1]], place=P), .010)
    under = [p - n * .082 for p, n in seat_pts]; box = [(p.y, p.z) for p in under] + [(-.38, -.13), (-.33, -.17), (.02, -.19), (.13, -.12)]
    slab('Seat box', box, -.225, .225, gray, P); block('Kit pack', (.36, .10, .09), olive2, place=P, at=(0, -.385, -.06), r=.02); [block('Kit strap', (.03, .106, .096), belt, place=P, at=(x, -.385, -.06), r=.02) for x in (-.10, .10)]
    side = rounded([(-.42, -.02), (-.43, .14), (-.33, .185), (.02, .165), (.16, .25), (.27, .22), (.22, .03), (.10, -.17), (-.32, -.15)], [.03, .04, .05, .08, .04, .04, .06, .05, .05], 6)
    for k in (-1, 1):
        c0 = k * .262; slab('Bucket side', side, c0 - .007, c0 + .007, gray2, P)
        for y, z, r in ((-.33, -.06, .028), (-.23, -.075, .036), (-.12, -.085, .040), (.0, -.085, .036)): lathe('Lightening hole', [(r + .008, 0), (r + .006, .004), (r, .004), (r - .002, .001), (.0005, .001)], black_, 28, place=P @ T((c0 + k * .0072, y, z)) @ turned('Y', k * 90))
        for y, z in ((-.40, .02), (-.40, .11), (-.30, .16), (.0, .145), (.20, .20), (.17, .02), (.07, -.13), (-.30, -.125)): lathe('Bucket rivet', [(.007, 0), (.007, .003), (.0005, .005)], metal, 8, place=P @ T((c0 + k * .007, y, z)) @ turned('Y', k * 90))
        console = rounded([(-.36, .10), (-.36, .262), (-.31, .272), (.10, .184), (.12, .10), (-.05, .06)], [.02, .02, .02, .02, .02, .05], 4); x0, x1 = sorted((k * .274, k * .364)); slab('Console', console, x0, x1, gray, P)
        soften(sweep('Arm pad', [V((k * .319, y, z + .006)) for y, z in ((-.16, .241), (-.05, .217), (.09, .187))], round_rect(.080, .022, .009), olive, place=P), .003)
        for i in range(3): lathe('Console knob', [(.011, 0), (.010, .014), (.0005, .015)], (knob, frame_dark, metal)[i], 14, place=P @ T((k * .365, -.27 + .06 * i, .20 - .012 * i)) @ turned('Y', k * 90))
        prism('Console label', round_rect(.12, .022, .003), 0, .003, plain_label, place=P @ T((k * .3645, -.06, .15)) @ turned('Z', 90 if k > 0 else -90) @ turned('Y', 12 * k))
        # A striped loop to pull on, at the front of the bucket.
        loop = rounded([(k * .285, -.415, .03), (k * .315, -.475, .06), (k * .315, -.475, .16), (k * .285, -.40, .15)], [0, .03, .03, 0], 8, False); n = len(loop) - 1
        if soft: sweep('Grab handle', loop, circle(.012, 12), knob, up=(1, 0, 0), place=P)
        for i in range(7) if not soft else (): a, b = round(n * i / 7), round(n * (i + 1) / 7); sweep('Pull loop', loop[a:b + 1], circle(.011, 12), alert if i % 2 == 0 else black_, up=(1, 0, 0), place=P)
    # Feet: a plate with a heel stop on two arms from the bucket.
    sole = FEET - FOOT_OUT * .1105; q = P @ frame(sole + FOOT_UP * .052 - FOOT_OUT * .009, FOOT_OUT, FOOT_UP); soften(prism('Foot plate', round_rect(.46, .28, .03), -.022, .002, gray, place=q @ T((0, 0, -.015))), .003); prism('Heel stop', round_rect(.44, .022, .008), -.022, .022, gray2, place=q @ T((0, 0, -.152)))
    for i in range(6): prism('Foot grip', round_rect(.40, .014, .005), .0, .0085, frame_dark, place=q @ T((0, 0, -.085 + .034 * i)))
    for k in (-1, 1): bar_ = [P @ V((k * .235, -.30, -.10)), q @ V((k * .20, .03, -.05))]; rod('Foot arm', *bar_, .017, metal)
    # Four straps with a round buckle, and a fifth between the legs, wider than on the other seat.
    for k in (-1, 1):
        ribbon('Shoulder strap', [(.40, k * .115, .003), (.50, k * .112), (.62, k * .100), (.75, k * .058), (BUCKLE_AT - .02, k * .024, .006)], .026, belt, .010 + .02 * soft * (not body), place=P, over=body); ribbon('Lap strap', [(BUCKLE_AT + .13, k * .245, .004), (BUCKLE_AT + .11, k * .20), (BUCKLE_AT + .05, k * .11), (BUCKLE_AT + .005, k * .03, .006)], .026, belt, .010 + .02 * soft * (not body), place=P, over=body)
        if not body: a, m = spine(.58); block('Strap slider', (.064, .012, .034), metal, place=P @ frame(a + V((k * .104, 0, 0)) + m * .014, m, spine(.48)[0] - spine(.68)[0]), r=.003)
    if not body: ribbon('Middle strap', [(BUCKLE_AT + .015, 0, .006), (.94, 0, .003), (1.03, 0), (1.14, 0)], .024, belt, .010 + .02 * soft, place=P)
    p, n = spine(BUCKLE_AT); lift = .02 + .02 * soft if not body else max((h[0] - p).dot(n) for t in range(16) for h in [body.ray_cast(p + V((.037 * math.cos(t * .4), 0, 0)) + n * .7, -n, .7)] if h[0]) + .023
    q = P @ frame(p + n * lift, n) @ turned('X', -90); lathe('Buckle', [(.0005, -.004), (.042, -.004), (.043, .008), (.036, .014), (.0005, .015)], metal, 40, place=q); lathe('Buckle knob', [(.024, .014), (.022, .022), (.0005, .023)], knob, 28, place=q)
    if stick:
        a = V((stick * STICK.x, STICK.y, STICK.z)); lathe('Stick boot', [(.030, -.012), (.026, .006), (.015, .016), (.011, .022)], frame_dark, 24, place=P @ T(a)); sweep('Stick', curve([a + V((0, 0, .02)), a + V((0, 0, .05)), a + V((0, 0, .090))], 6), circle(.0104, 16), frame_dark, up=(1, 0, 0), place=P); lathe('Stick button', [(.008, 0), (.008, .006), (.0005, .008)], knob, 16, place=P @ T(a + V((0, 0, .090))))
plain_label = paint('seat label', '#d8d5c8', .6, edge=0)

i_ = 1; stick_ = SEATS[i_][3]; crew_one = library('someone')
for o in crew_all[i_ * each:(i_ + 1) * each]: q = o.copy(); q.parent = None; crew_one.objects.link(q); q.matrix_world = SMALL[i_].inverted() @ o.matrix_world
resting = tree_of(STICKS[i_], bool(stick_)); CALF = []
for z_ in (.105, -.035):  # Where the back of the legs is, a little below the knee and above the ankle.
    hits = [h[0].y for k in (-1, 1) for x in (.05, .08, .11, .14, .17) for e in (-.06, -.03, 0, .03, .06) for h in [resting.ray_cast(V((k * x, -.45, z_ + e)), V((0, -1, 0)), .9)] if h[0]]; CALF.append(V((0, max(hits) + .010, z_)))
print('FIT the calves are at', [tuple(round(c, 3) for c in p) for p in CALF])
AWAY = 60; piece('seat choices'); spots = [T((AWAY + x, 0, 0)) for x in (-1.95, -.70, .70, 1.95)]; own = [f @ T((0, 0, .76)) @ turned('X', TILT) for f in spots]
copy(CREWED[i_], own[0]); seat_base(own[0], spots[0])
gray, gray2, olive, olive2 = paint('seat white', '#e6e4de', .4, grain=.08, grain_size=900, edge=.004, wear=.25, coat=.2), paint('seat dark', '#3d4248', .45, .2, grain=.12, grain_size=900, edge=.004, wear=.3), paint('seat slate pad', '#4d5258', .92, grain=.8, grain_size=1300, edge=0), knob  # The ship's colors.
fighter(own[1], spots[1], stick_); fighter(own[2], spots[2], stick_, BODIES[i_], True, resting); copy(crew_one, own[2]); fighter(own[3], spots[3], stick_, None, True)
# Does the person touch anything hard?
scene().view_layers[0].update(); g_ = bpy.context.evaluated_depsgraph_get(); near = [o for o in bpy.data.collections[KIND + 'seat choices'].objects if o.type == 'MESH' and .1 < (o.matrix_world @ (sum((V(c) for c in o.bound_box), V()) / 8)).x - AWAY < 1.3]
def tree(objects, M=UP):
    v, f = [], []
    for o in objects: m = o.evaluated_get(g_).to_mesh() if M is UP else o.data; k = len(v); W = M @ o.matrix_world; v.extend(W @ x.co for x in m.vertices); f.extend(tuple(k + i for i in p.vertices) for p in m.polygons)
    return BVHTree.FromPolygons(v, f)
who = tree(crew_one.objects, own[2])
for name in sorted({o.name.split('.')[0] for o in near}):
    n = len(who.overlap(tree([o for o in near if o.name.split('.')[0] == name])))
    if n: print('FIT person and', name, 'cross,', n, 'faces')
floor_ = paint('studio', '#8f9698', .8, edge=0); thing('Studio', [(AWAY - 30, -30, 0), (AWAY + 30, -30, 0), (AWAY + 30, 6, 0), (AWAY - 30, 6, 0), (AWAY - 30, 12, 14), (AWAY + 30, 12, 14)], [(0, 1, 2, 3), (3, 2, 5, 4)], floor_, smooth=0)
def lamp(at_, to, size, power): L = bpy.data.lights.new('Studio lamp', 'AREA'); L.energy = power; L.size = size; o = bpy.data.objects.new('Studio lamp', L); INTO.objects.link(o); o.location = at_; o.rotation_euler = (V(to) - V(at_)).to_track_quat('-Z', 'Y').to_euler()
lamp((AWAY - 4, -4.5, 4.5), (AWAY, 0, .8), 2.5, 420); lamp((AWAY + 5, -2, 3), (AWAY, 0, .8), 3, 160); lamp((AWAY + 1, 4, 5), (AWAY, 0, .8), 3, 420)
s_ = scene(); c_ = s_.cycles; w_ = s_.world = bpy.data.worlds.new('Ship studio'); w_.use_nodes = True; b_ = next(n for n in w_.node_tree.nodes if n.type == 'BACKGROUND'); b_.inputs[0].default_value = linear('#b9c3ca'); b_.inputs[1].default_value = .35; bpy.data.objects['Cabin sun'].hide_render = True
VIEWS = {'seat front': ((AWAY - 1.9, -5.6, 1.75), (AWAY, -.05, .78), 40), 'seat back': ((AWAY + 2.6, 4.9, 2.1), (AWAY, 0, .80), 38), 'seat near': ((AWAY + .15, -2.5, 1.55), (AWAY + 1.55, -.05, .82), 38), 'seat side': ((AWAY + 6.2, -.9, 1.1), (AWAY + 1.9, .05, .80), 62)}
def shoot(view, wide=1400, samples=40):
    global s
    s = s_; os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_ = VIEWS[view]; s_.camera = camera(view, eye, to, lens_); c_.samples = samples; s_.view_settings.exposure = .55; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * 10 // 16, 100; s_.render.filepath = ROOT + 'out/ship-cabin/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
