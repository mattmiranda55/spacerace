"""Four seats in a row, their footrests, straps and struts. In a seat's own place the hips are at 0 and the feet point to -y."""
cloth = paint('black cloth', '#2b2d31', .9, grain=.7, grain_size=1500, edge=0)
slate = paint('slate cloth', '#565b61', .9, grain=.8, grain_size=1300, edge=0)
piping = paint('piping', '#c9572a', .7, edge=0)
strap = paint('strap', '#17181b', .75, grain=.4, grain_size=2200, edge=0)
shellwhite = paint('seat shell', '#efeeea', .28, coat=.4)
weave = carbon('carbon')
wing = paint('wing', '#33373d', .5, grain=.2, grain_size=1400, edge=.005)

LINE = curve([(0, y, z) for y, z in ((.76, .64), (.62, .52), (.45, .375), (.28, .235), (.13, .105), (.02, .02), (-.10, -.008), (-.24, .03), (-.40, .095))], 12)
RUN = [0.]
for a, b in zip(LINE, LINE[1:]): RUN.append(RUN[-1] + (b - a).length)
LONG = RUN[-1]

def spine(d):
    """A place on the seat's middle line, d meters from the top of the head, and which way the seat faces there."""
    d = max(0, min(LONG - 1e-6, d)); i = next(k for k in range(1, len(RUN)) if RUN[k] > d) - 1
    def way(k): t = LINE[min(len(LINE) - 1, k + 1)] - LINE[max(0, k - 1)]; return V((0, t.z, -t.y)).normalized()
    t = (d - RUN[i]) / (RUN[i + 1] - RUN[i]); return LINE[i].lerp(LINE[i + 1], t), way(i).lerp(way(i + 1), t).normalized()

def along(table, d):
    for (a, p), (b, q) in zip(table, table[1:]):
        if d <= b: t = max(0, (d - a) / (b - a)); t = t * t * (3 - 2 * t); return p + (q - p) * t
    return table[-1][1]
WIDE_AT = [(0, .125), (.05, .155), (.17, .165), (.25, .245), (.42, .255), (.62, .225), (.85, .25), (1.15, .25), (LONG - .05, .245), (LONG, .225)]
HIGH_AT = [(0, .035), (.10, .075), (.19, .07), (.27, .10), (.36, .125), (.55, .07), (.75, .10), (.90, .17), (1.10, .16), (1.30, .09), (LONG, .06)]

def seat(d, s, lift=0.):
    """A place on the seat's surface. s runs from -1 on one edge to 1 on the other."""
    p, up = spine(d); w, h = along(WIDE_AT, d), along(HIGH_AT, d); a = abs(s); k = max(0, (a - .6) / .4)
    x = w * (a / .6 * .84 if a < .6 else .84 + .16 * math.sin(k * math.pi / 2)) + .22 * h * k; n = .018 * min(a / .6, 1) ** 2 + h * k ** 1.35
    return p + V((math.copysign(x, s), 0, 0)) + up * (n + lift)

ROWS, COLS = 230, 48
def sheet(lift, quilt=False, short=0.):
    v = []
    for i in range(ROWS + 1):
        d = short + (LONG - 2 * short) * i / ROWS
        for j in range(COLS + 1):
            s = -1 + 2 * j / COLS; q = 0.
            if quilt:
                a = abs(s); q = .012 * math.exp(-((d - .10) / .075) ** 4) * max(0, 1 - (a / .75) ** 4)
                if a < .58 and d > .26: e = (d - .26) % .062; e = min(e, .062 - e); q += .011 * (min(e / .024, 1) ** .5 - 1) + .006
                e = abs(a - .58); q += .006 * (min(e / .035, 1) ** .5 - 1)
            v.append(seat(d, s * (1 - short), lift + q))
    f = [(i * (COLS + 1) + j, i * (COLS + 1) + j + 1, (i + 1) * (COLS + 1) + j + 1, (i + 1) * (COLS + 1) + j) for i in range(ROWS) for j in range(COLS)]
    return v, f

def ribbon(name, stops, w=.021, m=None, lift=.010, place=None, over=None):
    """A strap lying on the seat. stops are (d, sideways in meters). over is a body it goes round."""
    p, u = [], []
    for d, x, *more in [tuple(q) for q in curve([(a, b, c[0] if c else 0) for a, b, *c in stops], 10)]:
        w0 = along(WIDE_AT, d) * .84; s = x / w0 * .6 if abs(x) < w0 else math.copysign(min(1, .6 + (abs(x) - w0) * 2.2), x)
        a, b, c = seat(d, s), seat(d, s + .02), seat(d + .01, s); n = (b - a).cross(c - a).normalized(); n = n if n.dot(spine(d)[1]) > 0 else -n
        up = lift + (more[0] if more else 0)
        if over: n = spine(d)[1]; hit = [over.ray_cast(a + V((e, 0, 0)) + n * .7, -n, .7)[0] for e in (-w * .7, 0, w * .7)]; up = max([up] + [(h - a).dot(n) + .004 for h in hit if h])
        p.append((a, n, up)); u.append(n)
    if over:
        for _ in range(4): p = [(a, n, max(up, (p[max(i - 1, 0)][2] + p[min(i + 1, len(p) - 1)][2]) / 2)) for i, (a, n, up) in enumerate(p)]
    p = [a + n * up for a, n, up in p]
    return sweep(name, p, round_rect(w * 2, .0035, .0015, 2), m or strap, up=u, place=place)

def one_seat(place, stick, number, body=None):
    P = place
    def solid(name, lift, m, thick, quilt=False, short=0., round_by=.007):
        if name in SHARED: o = bpy.data.objects.new(name, SHARED[name]); INTO.objects.link(o)
        else:
            v, f = sheet(lift, quilt, short); inner = [int(quilt and i * LONG / ROWS > .27 and i * LONG / ROWS < LONG - .05 and abs(-1 + 2 * (j + .5) / COLS) < .58) for i in range(ROWS) for j in range(COLS)]
            o = thing(name, v, f, [m, slate] if quilt else m, of=inner if quilt else None, smooth=60); SHARED[name] = o.data
            if o.data.polygons[0].normal.dot(spine(0)[1]) < 0: o.data.flip_normals()
        t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = thick; t.offset = -1
        b = o.modifiers.new('Edge', 'BEVEL'); b.width = round_by; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(60); o.matrix_world = P; return o
    solid('Seat cushion', .0, cloth, .034, True)
    solid('Seat shell', -.036, shellwhite, .016, short=.012, round_by=.005)
    under = [p - n * .062 for p, n in (spine(LONG - .02 - (LONG - .55) * k / 16) for k in range(17))]
    belly = [(p.y, p.z) for p in under] + [tuple(p) for p in rounded([(under[-1].y - .01, under[-1].z - .03), (.17, -.03), (-.02, -.150), (-.30, -.125), (under[0].y - .01, under[0].z - .10)], [0, .10, .08, .08, .03], 6)]
    b = prism('Seat belly', [(a[0], a[1]) for a in belly], -.205, .205, shellwhite, place=P @ Matrix.Rotation(math.pi / 2, 4, 'Z')).modifiers.new('Edge', 'BEVEL'); b.width = .03; b.segments = 5; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(60)
    for k in (-1, 1): sweep('Piping', [seat(.27 + (LONG - .32) * i / 70, k * .58, .001) for i in range(71)], circle(.0032, 8), piping, up=[spine(.27 + (LONG - .32) * i / 70)[1] for i in range(71)], place=P)
    p, n = spine(.115); mark(str(number), P @ frame(p + n * .0165, -n, spine(.0)[0] - spine(.2)[0]), .055, slate)
    # Tall sides at the hips, where the arms rest.
    side = rounded([(-.36, .07), (-.40, .215), (-.33, .275), (-.13, .235), (.03, .175), (.02, .06), (-.16, .0)], [.03, .03, .03, .04, .03, .04, .06], 6)
    for k in (-1, 1):
        q = P @ Matrix.Translation((k * .292, 0, 0)) @ Matrix.Rotation(math.radians(k * 9), 4, 'Y') @ Matrix.Rotation(math.pi / 2, 4, 'Z')
        prism('Hip side', [(a[0], a[1]) for a in side], -.004 - .018 * (k > 0), .004 + .018 * (k < 0), shellwhite, place=q); mid = V((-.185, .13)); prism('Hip lining', [(mid.x + (a[0] - mid.x) * .93, mid.y + (a[1] - mid.y) * .93) for a in side], -.011, .011, wing, place=q @ Matrix.Translation((0, k * .009, 0)))
        top = [V((k * (.292 + .155 * z), y, z + .008)) for y, z in ((-.325, .275), (-.13, .235), (.02, .178))]
        sweep('Arm pad', curve(top, 6), round_rect(.052, .022, .010), cloth, place=P)
        # The footrest is bolted to the seat here.
        block('Footrest bracket', (.018, .15, .062), wing, place=P @ Matrix.Translation((k * .292, -.27, .012)) @ Matrix.Rotation(math.radians(-12), 4, 'X'), r=.006)
        for y in (-.31, -.23): lathe('Bolt', [(.0005, .008), (.009, .007), (.011, .0)], steel, 16, place=P @ Matrix.Translation((k * .3015, y, .012 + (-.27 - y) * .2)) @ Matrix.Rotation(k * math.pi / 2, 4, 'Y'))
    loop = rounded([(-.272, -.22, .02), (-.30, -1.0, -.17), (.30, -1.0, -.17), (.272, -.22, .02)], [0, .11, .11, 0], 14, False)
    sweep('Footrest', loop, round_rect(.062, .026, .010), weave, place=P)
    pad = [(x, -1.0, -.17 + .0135) for x in (-.19, 0, .19)]; sweep('Foot grip', pad, round_rect(.05, .006, .002), rubber, place=P)
    # Straps, and the plate they come out of.
    p, n = spine(.315); q = P @ frame(p + n * .008, n, spine(.2)[0] - spine(.4)[0])
    prism('Strap plate', round_rect(.235, .034, .013), -.006, .008, steel, place=q)
    for k in (-1, 1): prism('Strap slot', round_rect(.05, .011, .005), .0, .0092, darker, place=q @ Matrix.Translation((k * .066, 0, 0)))
    for k in (-1, 1):
        ribbon('Shoulder strap', [(.318, k * .066, .003), (.42, k * .066), (.58, k * .062), (.72, k * .046), (.80, k * .022, .006)], place=P, over=body)
        ribbon('Lap strap', [(.92, k * .268, .004), (.90, k * .21), (.86, k * .12), (.825, k * .03, .006)], place=P, over=body)
        for d, x in ((.50, .065),) if not body else ():
            a, m = spine(d); block('Strap slider', (.054, .010, .030), steel, place=P @ frame(a + V((k * x, 0, 0)) + m * .013, m, spine(d - .1)[0] - spine(d + .1)[0]), r=.003)
    if not body: ribbon('Middle strap', [(.835, 0, .006), (.93, 0, .003), (1.03, 0), (1.12, 0)], place=P); ribbon('Pull tab', [(1.12, 0, .001), (1.17, 0, .001)], .012, orange, place=P)
    p, n = spine(.82); q = P @ frame(p + n * (.02 if not body else (body.ray_cast(p + n * .7, -n, .7)[0] - p).dot(n) + .012), n) @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    lathe('Buckle', [(.0005, -.004), (.036, -.004), (.037, .006), (.033, .011), (.0005, .012)], steel, 40, place=q)
    lathe('Buckle button', [(.022, .011), (.021, .0155), (.0005, .0165)], orange, 32, place=q)
    if stick:
        a = V((stick * .335, -.30, .285)); lathe('Stick boot', [(.030, 0), (.028, .008), (.018, .022), (.012, .03)], rubber, 24, place=P @ Matrix.Translation(a))
        sweep('Stick', curve([a + V((0, 0, .02)), a + V((0, -.004, .06)), a + V((0, -.012, .115))], 6), circle(.014, 16), rubber, up=(1, 0, 0), place=P)
        lathe('Stick button', [(.008, 0), (.008, .006), (.0005, .008)], orange, 16, place=P @ Matrix.Translation(a + V((0, -.013, .115))))

def foot(at, out):
    """Where struts meet the wall."""
    q = frame(at, out) @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    lathe('Strut foot', [(.052, .012), (.052, -.006), (.046, -.012), (.022, -.014), (.0005, -.014)], steel, 40, place=q)
    for k in range(5): a = 2 * math.pi * k / 5; lathe('Bolt', [(.006, -.010), (.006, -.017), (.0005, -.018)], darker, 6, place=q @ Matrix.Translation((.037 * math.cos(a), .037 * math.sin(a), 0)))
def struts(place, feet):
    """feet are ((x, y, z) on the seat, place on the wall)."""
    for tops, end in feet:
        at = end.translation; n = -end.col[1].xyz; foot(at, end.col[1].xyz)
        for k, t in enumerate(tops):
            a = place @ V(t); b = at + n * .045 + V((.020 * (k * 2 - 1), 0, 0)); rod('Strut', a, b, .0145, steel); rod('Strut sleeve', a.lerp(b, .55), a.lerp(b, .80), .019, shellwhite)
            lathe('Strut joint', [(.0005, -.022), (.013, -.018), (.022, 0), (.013, .018), (.0005, .022)], steel, 20, place=Matrix.Translation(b)); rod('Strut pin', b, at, .011, steel)

SHARED = {}
if 'CREW' not in globals(): CREW = ()
FLOOR = lambda x, y: Matrix.Translation((x, y, .013)) @ frame((0, 0, 0), (0, 0, -1), (0, 1, 0))
SEATS = [(-1.0, .0, 5, 0), (-.335, .24, 0, -1), (.335, .24, 0, 1), (1.0, .0, -5, 0)]
