"""The large ship's seat: a frame in the manner of a fighter jet's, with thick shaped cushions. In a seat's own place the hips are at 0 and the feet point to -y, as in the small capsule's seats.py, which this uses."""
seat_white = paint('seat white', '#e6e4de', .4, grain=.08, grain_size=900, edge=.004, wear=.25, coat=.2); seat_dark = paint('seat dark', '#3d4248', .45, .2, grain=.12, grain_size=900, edge=.004, wear=.3); slate_ = paint('seat slate pad', '#4d5258', .92, grain=.8, grain_size=1300, edge=0); knob = paint('seat knob', '#d9481f', .45); belt = paint('harness', '#1b1c1f', .75, grain=.4, grain_size=2200, edge=0); black_ = paint('handle black', '#141416', .6)
O_ = V((0, .13, .105)); UP_ = V((0, .63, .535)).normalized(); FACE_ = V((0, -UP_.z, UP_.y)); BACK_ = frame(O_, -FACE_, UP_)  # On the back's surface: x runs across, y goes into the seat and z climbs it.
def soften(o, w, n=4): b = o.modifiers.new('Edge', 'BEVEL'); b.width = w; b.segments = n; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50); return o
SIDEWAYS = turned('Z', 90)
def slab(name, outline, x0, x1, m, P): return prism(name, outline, -x1, -x0, m, place=P @ SIDEWAYS)  # An outline in (y, z), between two places across.
insert_ = paint('soft cushion', '#6b7177', .95, grain=.9, grain_size=1100, edge=0); side_ = paint('soft side', '#3a3f45', .92, grain=.7, grain_size=1300, edge=0)
ROUND = .075  # How round a cushion's corners are, in meters.
def plump(P, d0, d1, body=None, channels=2, half=1., fat=.036):
    """A thick cushion shaped to the body, from d0 to d1 along the seat's middle line. It is one closed pillow: a front and a back that meet in a round edge. Its sides rise, and it gives way under whoever sits there."""
    turn = [ROUND * (1 - math.cos(math.pi / 2 * k / 12)) for k in range(12)]; n_mid = max(8, int((d1 - d0 - 2 * ROUND) / .008)); mid = [d0 + ROUND + (d1 - d0 - 2 * ROUND) * k / n_mid for k in range(n_mid + 1)]; ds = [d0 + t for t in turn] + mid + [d1 - t for t in reversed(turn)]
    nd, ns, deep_ = len(ds) - 1, 72, .055; W = ns + 1; front, back, up, across = [], [], [], []
    def under(d, q): p = seat(d, q); p.x *= 1 - .10 * max(0, min(1, (d - .70) / .12)); return p
    for d in ds:
        n = spine(d)[1]; end_ = min(d - d0, d1 - d); full = half - (ROUND - math.sqrt(max(0, ROUND ** 2 - max(0, ROUND - end_) ** 2))) / .30
        for j in range(W):
            c = abs(j - 36); seam = min(.58, full * .8); q = math.copysign(seam * c / 22 if c <= 22 else seam + (full - seam) * (1 - (1 - (c - 22) / 14) ** 1.5), j - 36); side_in = (full - abs(q)) * .30; e = min(end_, side_in) if max(end_, side_in) > deep_ else deep_ - math.hypot(deep_ - end_, deep_ - side_in); e = max(0, min(1, e / deep_)); puff = math.sqrt(1 - (1 - e) ** 2)
            a, b = under(d + .002, q) - under(d - .002, q), under(d, q + .004) - under(d, q - .004); m = a.cross(b).normalized(); m = m if m.dot(n) > 0 else -m; out = (m + n).normalized(); lift = fat
            if c < 22: lift -= .017 * (1 - math.sin(math.pi * ((d - d0) / (d1 - d0) * channels % 1)) ** .55)
            lift += .012 * math.sin(math.pi * max(0, min(1, (abs(q) - seam) / (full - seam)))) - .014 * (1 - min(1, abs(abs(q) - seam) / .05) ** .5); rim = fat - .045
            p = under(d, q); front.append(p + out * (rim + (lift - rim) * puff)); back.append(p + out * rim - m * .028 * puff); up.append(n); across.append(c)
    if body:
        down = [0.] * len(front)
        for i, (p, n) in enumerate(zip(front, up)):
            h = body.ray_cast(p - n * .10, n, .106)
            if h[0]: down[i] = max(0, .1045 - h[3])
        for _ in range(3): down = [max(d, .5 * d + .125 * sum(down[j] if 0 <= j < len(down) else 0 for j in (i - 1, i + 1, i - W, i + W))) for i, d in enumerate(down)]
        front = [p - n * d for p, n, d in zip(front, up, down)]; back = [p - n * d for p, n, d in zip(back, up, down)]
    rim_ = lambda k: k % W in (0, ns) or k // W in (0, nd)
    v, at_back = list(front), {}
    for k, p in enumerate(back):
        if rim_(k): at_back[k] = k
        else: at_back[k] = len(v); v.append(p)
    quads = [(i * W + j, i * W + j + 1, (i + 1) * W + j + 1, (i + 1) * W + j) for i in range(nd) for j in range(ns)]; flip = (front[quads[len(quads) // 2][1]] - front[quads[len(quads) // 2][0]]).cross(front[quads[len(quads) // 2][3]] - front[quads[len(quads) // 2][0]]).dot(up[len(up) // 2]) < 0
    f = [q[::-1] if flip else q for q in quads] + [tuple(at_back[k] for k in (q if flip else q[::-1])) for q in quads]
    thing('Soft cushion', v, f, [side_, insert_], of=[int(sum(across[k] for k in q) / 4 < 22) for q in quads] + [0] * len(quads), smooth=180, place=P)
def ship_seat(P, floor, stick, body=None, lying=None):
    """P is the seat's own place and floor the deck under it. body is what the straps go round and lying what presses into the cushions."""
    B = P @ BACK_
    for d0, d1, n, half in ((.015, .225, 2, .80), (.246, .806, 5, .97), (.816, LONG - .010, 5, .97)): plump(P, d0, d1, lying, n, half)
    a, b = CALF; n_ = V((0, -(b - a).z, (b - a).y)).normalized(); n_ = n_ if n_.y < 0 else -n_; q = P @ frame((a + b) / 2, -n_, a - b)  # Behind the calves.
    for k in (-1, 1): soften(prism('Calf pad', round_rect(.19, .215, .05), .0, .045, insert_, place=q @ T((k * .115, 0, 0))), .018); rod('Calf arm', q @ V((k * .12, .05, .02)), P @ V((k * .20, -.36, -.02)), .013, metal)
    soften(prism('Calf plate', round_rect(.40, .20, .03), .040, .058, seat_white, place=q), .004)
    soften(prism('Back plate', [(-.235, -.03), (.235, -.03), (.235, .40), (.205, .58), (-.205, .58), (-.235, .40)], .050, .085, seat_white, place=B), .006)
    # The head box: a pad for the helmet, a bolster on each side, and the big box above it.
    soften(prism('Head box', rounded([(-.19, .575), (.19, .575), (.205, .90), (.165, .985), (-.165, .985), (-.205, .90)], .02, 4), .055, .20, seat_white, place=B), .010)
    for k in (-1, 1): soften(block('Head side', (.026, .13, .27), seat_dark, place=B, at=(k * .225, .050, .735)), .010);
    block('Head cap', (.30, .10, .030), seat_dark, place=B, at=(0, .12, .992), r=.008); prism('Head label', round_rect(.15, .040, .004), .052, .06, plain_label, place=B @ T((0, 0, .905)))
    # Rails up the back, down to the deck.
    for k in (-1, 1):
        foot_ = B @ V((k * .15, .155, 0)); d = (B.to_3x3() @ V((0, 0, 1))).normalized(); t0 = -(foot_.z - floor.translation.z - .05) / d.z; block('Rail', (.052, .070, 1.02 - t0), seat_dark, place=B, at=(k * .15, .155, (1.02 + t0) / 2), r=.006); block('Rail groove', (.020, .074, .98 - t0), frame_dark, place=B, at=(k * .15, .155, (1.0 + t0) / 2))
        for z in (-.05, .12, .30, .48, .66, .84): block('Rail shoe', (.075, .050, .055), dark_metal, place=B, at=(k * .15, .112, z), r=.005); lathe('Shoe bolt', [(.010, 0), (.010, .006), (.0005, .007)], metal, 10, place=B @ T((k * .19, .112, z)) @ turned('Y', k * 90))
        e = floor @ V((k * .19, .62, .09)); t_ = B @ V((k * .15, .19, .46)); rod('Damper', e, t_, .018, metal); rod('Damper body', e, e.lerp(t_, .5), .031, dark_metal)
        block('Seat rail', (.07, 1.30, .05), dark_metal, place=floor, at=(k * .19, .08, .026), r=.008); e = floor @ V((k * .19, -.42, .05)); rod('Front leg', e, P @ V((k * .19, -.31, -.12)), .022, metal); block('Front foot', (.08, .10, .05), dark_metal, place=floor, at=(k * .19, -.42, .06), r=.008)
    for z in (-.05, .22, .46): block('Cross bar', (.30, .035, .045), seat_white, place=B, at=(0, .150, z), r=.005)
    lathe('Belt reel', [(.0005, -.07), (.045, -.07), (.045, .07), (.0005, .07)], dark_metal, 28, place=B @ T((0, .115, .36)) @ turned('Y', 90)); lathe('Catapult tube', [(.0005, -.16), (.034, -.16), (.034, .50), (.026, .52), (.0005, .52)], metal, 28, place=B @ T((0, .175, 0)))
    # The bucket.
    ds = [LONG - .53 + .50 * k / 24 for k in range(25)]; seat_pts = [spine(d) for d in ds]
    under = [p - n * .082 for p, n in seat_pts]; box = [(p.y, p.z) for p in under] + [(-.38, -.13), (-.33, -.17), (.02, -.19), (.13, -.12)]
    slab('Seat box', box, -.225, .225, seat_white, P); block('Kit pack', (.36, .10, .09), knob, place=P, at=(0, -.385, -.06), r=.02); [block('Kit strap', (.03, .106, .096), belt, place=P, at=(x, -.385, -.06), r=.02) for x in (-.10, .10)]
    side = rounded([(-.42, -.02), (-.43, .14), (-.33, .185), (.02, .165), (.16, .25), (.27, .22), (.22, .03), (.10, -.17), (-.32, -.15)], [.03, .04, .05, .08, .04, .04, .06, .05, .05], 6)
    for k in (-1, 1):
        c0 = k * .262; slab('Bucket side', side, c0 - .007, c0 + .007, seat_dark, P)
        for y, z, r in ((-.33, -.06, .028), (-.23, -.075, .036), (-.12, -.085, .040), (.0, -.085, .036)): lathe('Lightening hole', [(r + .008, 0), (r + .006, .004), (r, .004), (r - .002, .001), (.0005, .001)], black_, 28, place=P @ T((c0 + k * .0072, y, z)) @ turned('Y', k * 90))
        for y, z in ((-.40, .02), (-.40, .11), (-.30, .16), (.0, .145), (.20, .20), (.17, .02), (.07, -.13), (-.30, -.125)): lathe('Bucket rivet', [(.007, 0), (.007, .003), (.0005, .005)], metal, 8, place=P @ T((c0 + k * .007, y, z)) @ turned('Y', k * 90))
        console = rounded([(-.36, .10), (-.36, .262), (-.31, .272), (.10, .184), (.12, .10), (-.05, .06)], [.02, .02, .02, .02, .02, .05], 4); x0, x1 = sorted((k * .274, k * .364)); slab('Console', console, x0, x1, seat_white, P)
        soften(sweep('Arm pad', [V((k * .319, y, z + .006)) for y, z in ((-.16, .241), (-.05, .217), (.09, .187))], round_rect(.080, .022, .009), slate_, place=P), .003)
        for i in range(3): lathe('Console knob', [(.011, 0), (.010, .014), (.0005, .015)], (knob, frame_dark, metal)[i], 14, place=P @ T((k * .365, -.27 + .06 * i, .20 - .012 * i)) @ turned('Y', k * 90))
        prism('Console label', round_rect(.12, .022, .003), 0, .003, plain_label, place=P @ T((k * .3645, -.06, .15)) @ turned('Z', 90 if k > 0 else -90) @ turned('Y', 12 * k))
        # A handle to pull yourself up by, at the front of the bucket.
        loop = rounded([(k * .285, -.415, .03), (k * .315, -.475, .06), (k * .315, -.475, .16), (k * .285, -.40, .15)], [0, .03, .03, 0], 8, False)
        sweep('Grab handle', loop, circle(.012, 12), knob, up=(1, 0, 0), place=P)
    # Feet: a plate with a heel stop on two arms from the bucket.
    sole = FEET - FOOT_OUT * .1105; q = P @ frame(sole + FOOT_UP * .052 - FOOT_OUT * .009, FOOT_OUT, FOOT_UP); soften(prism('Foot plate', round_rect(.46, .28, .03), -.022, .002, seat_white, place=q @ T((0, 0, -.015))), .003); prism('Heel stop', round_rect(.44, .022, .008), -.022, .022, seat_dark, place=q @ T((0, 0, -.152)))
    for i in range(6): prism('Foot grip', round_rect(.40, .014, .005), .0, .0085, frame_dark, place=q @ T((0, 0, -.085 + .034 * i)))
    for k in (-1, 1): bar_ = [P @ V((k * .235, -.30, -.10)), q @ V((k * .20, .03, -.05))]; rod('Foot arm', *bar_, .017, metal)
    # Four straps with a round buckle, and a fifth between the legs, wider than on the other seat.
    for k in (-1, 1):
        ribbon('Shoulder strap', [(.40, k * .115, .003), (.50, k * .112), (.62, k * .100), (.75, k * .058), (BUCKLE_AT - .02, k * .024, .006)], .026, belt, .010 + .032 * (not body), place=P, over=body); ribbon('Lap strap', [(BUCKLE_AT + .13, k * .245, .004), (BUCKLE_AT + .11, k * .20), (BUCKLE_AT + .05, k * .11), (BUCKLE_AT + .005, k * .03, .006)], .026, belt, .010 + .032 * (not body), place=P, over=body)
        if not body: a, m = spine(.58); block('Strap slider', (.064, .012, .034), metal, place=P @ frame(a + V((k * .104, 0, 0)) + m * .048, m, spine(.48)[0] - spine(.68)[0]), r=.003)
    if not body: ribbon('Middle strap', [(BUCKLE_AT + .015, 0, .006), (.94, 0, .003), (1.03, 0), (1.14, 0)], .024, belt, .042, place=P)
    p, n = spine(BUCKLE_AT); lift = .052 if not body else max((h[0] - p).dot(n) for t in range(16) for h in [body.ray_cast(p + V((.037 * math.cos(t * .4), 0, 0)) + n * .7, -n, .7)] if h[0]) + .023
    q = P @ frame(p + n * lift, n) @ turned('X', -90); lathe('Buckle', [(.0005, -.004), (.042, -.004), (.043, .008), (.036, .014), (.0005, .015)], metal, 40, place=q); lathe('Buckle knob', [(.024, .014), (.022, .022), (.0005, .023)], knob, 28, place=q)
    if stick:
        a = V((stick * STICK.x, STICK.y, STICK.z)); lathe('Stick boot', [(.030, -.012), (.026, .006), (.015, .016), (.011, .022)], frame_dark, 24, place=P @ T(a)); sweep('Stick', curve([a + V((0, 0, .02)), a + V((0, 0, .05)), a + V((0, 0, .090))], 6), circle(.0104, 16), frame_dark, up=(1, 0, 0), place=P); lathe('Stick button', [(.008, 0), (.008, .006), (.0005, .008)], knob, 16, place=P @ T(a + V((0, 0, .090))))
plain_label = paint('seat label', '#d8d5c8', .6, edge=0)


RESTING = [tree_of(STICKS[i], bool(SEATS[i][3])) for i in range(4)]; CALF = []
for z_ in (.105, -.035):  # Where the back of the legs is, a little below the knee and above the ankle.
    hits = [h[0].y for k in (-1, 1) for x in (.05, .08, .11, .14, .17) for e in (-.06, -.03, 0, .03, .06) for h in [RESTING[1].ray_cast(V((k * x, -.45, z_ + e)), V((0, -1, 0)), .9)] if h[0]]; CALF.append(V((0, max(hits) + .010, z_)))
CREW_IN = []
for i in range(4):  # The people from the small capsule's seats, without the seats.
    c = library(f'crew {i + 1}'); CREW_IN.append(c)
    for o in crew_all[i * each:(i + 1) * each]: q = o.copy(); q.parent = None; c.objects.link(q); q.matrix_world = SMALL[i].inverted() @ o.matrix_world
def seated(P, floor, i): ship_seat(P, floor, SEATS[i][3], BODIES[i], RESTING[i]); copy(CREW_IN[i], P)
