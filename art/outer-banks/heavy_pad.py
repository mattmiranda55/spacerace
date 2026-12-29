"""The heavy lifter's raised pad and red tower, light enough for the game. Their look was settled in art/tower. export.py runs this after parts.py.
z = 0 is where the booster's skirt rests, the tower stands on the +x side, and the fire goes out both ways along y. HeavyPadModel.cs moves the pieces, and LaunchPad.cs has the pad's sizes too."""
GROUND, DECK_Z, HOLE_R = -16.0, -.7, 8.2; LIP_Z, FLAT = GROUND + 1.2, math.cos(math.radians(22.5)); LOW, HIGH = 25.0 * FLAT, 13.0 * FLAT  # How far out the middle of a side is, at its foot and its top.
TUNNEL, ROOF_Z = 6.7, GROUND + 10.3  # Half as wide as the tunnel, and how high it is.
X_T, HALF_T, BAY, FOOT_Z = 23.5, 4.5, 8.0, GROUND + 20; TOP_Z = FOOT_Z + 12 * BAY
CREW_Z, LOW_Z = 79.3, -12.2; CREW_K = int((CREW_Z - FOOT_Z) // BAY)  # Where the crew's lift stops, and the stretch of the tower that the walkway to the ship leaves from. art/tower/walkway.py has what's there.
ARM_LONG, PIVOT, APART, FUEL_REACH = 21.0, 16.0, 6.0, 18.6
pale = mottle(mat('Pale concrete', '#B9B5AA', .85), '#ABA79B', '#C5C1B7', .3, 12, .10); mount_gray = mottle(mat('Mount gray', '#7A7F84', .5, .3), '#70757A', '#858A8F', 1.2, 8, .02); grating = mottle(mat('Deck grating', '#5A5F64', .6, .4), '#4F5458', '#666B70', 4, 6, .08)
MADE['Pale concrete'].update(stone=(.3, 1, .5, 0))
pipe_blue = mottle(mat('Water blue', '#4D7F96', .45), '#46768C', '#5588A0', 1.0, 8, .02); flood = mat('Flood lamp', '#FFF3DF', glow=3); beacon = mat('Red beacon', '#FF3322', glow=5); shaft_glass = mat('Shaft glass', '#10191F', .08)

def bar(b, p, q, w, m, h=None):
    """A square girder. h is its height when that differs from its width."""
    p, q = Vector(p), Vector(q); d = (q - p).normalized(); u = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized() * w / 2; v = u.cross(d).normalized() * (h or w) / 2
    b.hull([e + i * u + j * v for e in (p, q) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)
def brick_at(b, x, y, z, w, d, h, m): b.box((x, y, z - h / 2), (w, d, h), m)  # The middle and the size.
def sleeve(b, x, y, z0, z1, wide, gap, m):
    """A square tube with both ends open, for the lift to go through. It's only seen from outside."""
    i, first = len(b.v), len(b.f); b.v += [(x + sx * w, y + sy * w, z) for w in (wide / 2, gap / 2) for z in (z0, z1) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for k in range(4): q = (k + 1) % 4; b.face((i + k, i + q, i + 4 + q, i + 4 + k), m); b.face((i + 4 + k, i + 4 + q, i + 12 + q, i + 12 + k), m); b.face((i + 8 + k, i + 8 + q, i + q, i + k), m)
    b.sure.update(range(first, len(b.f)))
def prism(b, outline, t0, t1, m, place):
    """A flat shape given thickness. place takes x, y and how far through it is."""
    n = len(outline); b.hull([place(x, y, t) for t in (t0, t1) for x, y in outline], [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)], m)
def rail(b, p, q, tall=1.15):
    """Posts and two bars between two points on a floor."""
    p, q, up = Vector(p), Vector(q), Vector((0, 0, tall)); n = max(1, round((q - p).length / 1.8))
    for k in range(n + 1): e = p.lerp(q, k / n); b.beam(e, e + up, .04, mount_gray, 4)
    for e in (.5, 1): b.beam(p + up * e, q + up * e, .04, mount_gray, 4)
def faced(b, pts, m, out):
    """One flat face that looks the way out points."""
    pts = [Vector(p) for p in pts]; n = sum(((pts[k] - pts[0]).cross(pts[k + 1] - pts[0]) for k in range(1, len(pts) - 1)), Vector()); i = len(b.v); b.v += [tuple(p) for p in pts]; idx = range(i, i + len(pts)); b.sure.add(len(b.f)); b.face(tuple(idx if n.dot(Vector(out)) > 0 else reversed(idx)), m)
def round_z(k): t = math.radians(45 * k); return lambda x, y, z: Vector((x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t), z))
def slope(z): return LOW + (HIGH - LOW) * (max(z, LIP_Z) - LIP_Z) / (DECK_Z - LIP_Z)
def on_pad_side(k, z0):
    """A place on side k: x round it, y up the slope, up out of it. Side 0 faces the tower."""
    q = round_z(k); s = Vector((HIGH - LOW, 0, DECK_Z - LIP_Z)).normalized(); n = Vector((s.z, 0, -s.x)); c = Vector((slope(z0), 0, z0))
    def at(x, y, up): e = c + s * y + n * up; return q(e.x, x, e.z)
    return at

def raised_pad(b):
    tan = math.tan(math.radians(22.5)); half = lambda z: slope(z) * tan
    for k in range(8):
        q = round_z(k); out = q(1, 0, .5) - q(0, 0, 0); at = lambda y, z: q(slope(z), y, z); flat = q(1, 0, 0) - q(0, 0, 0)
        if k not in (2, 6):
            faced(b, [q(LOW, e * half(LIP_Z), z) for e, z in ((-1, GROUND - 1), (1, GROUND - 1), (1, LIP_Z), (-1, LIP_Z))], pale, flat); faced(b, [at(-half(LIP_Z), LIP_Z), at(half(LIP_Z), LIP_Z), at(half(DECK_Z), DECK_Z), at(-half(DECK_Z), DECK_Z)], pale, out)
        else:  # The tunnel comes out here.
            for e in (-1, 1): faced(b, [q(LOW, e * y, z) for y, z in ((TUNNEL, GROUND - 1), (half(LIP_Z), GROUND - 1), (half(LIP_Z), LIP_Z), (TUNNEL, LIP_Z))], pale, flat); faced(b, [at(e * TUNNEL, LIP_Z), at(e * half(LIP_Z), LIP_Z), at(e * half(ROOF_Z), ROOF_Z), at(e * TUNNEL, ROOF_Z)], pale, out)
            faced(b, [at(-half(ROOF_Z), ROOF_Z), at(half(ROOF_Z), ROOF_Z), at(half(DECK_Z), DECK_Z), at(-half(DECK_Z), DECK_Z)], pale, out)
            way = [(-TUNNEL, GROUND), (-TUNNEL, LIP_Z), (-TUNNEL, ROOF_Z), (TUNNEL, ROOF_Z), (TUNNEL, LIP_Z), (TUNNEL, GROUND)]
            for (y0, z0), (y1, z1) in zip(way, way[1:]): bar(b, q(slope(z0) + .05, y0, z0), q(slope(z1) + .05, y1, z1), .7, mount_gray)
            for e in (-1, 1): prism(b, [(LOW - .5, GROUND - 1), (LOW + 11, GROUND - 1), (LOW + 11, GROUND + .8), (LOW - .5, GROUND + 3.4)], TUNNEL + .1, TUNNEL + 1.1, pale, lambda x, z, t: q(x, e * t, z))
        # Lines between the concrete panels.
        for z in (-11.4, -7.8, -4.2):
            for y0, y1 in [(-half(z), half(z))] if k not in (2, 6) or z > ROOF_Z else [(-half(z), -TUNNEL - .4), (TUNNEL + .4, half(z))]: bar(b, q(slope(z), y0, z), q(slope(z), y1, z), .07, dark, .05)
        for e in (-.5, 0, .5): z = LIP_Z if k not in (2, 6) else ROOF_Z + .5; bar(b, at(half(z) * e, z), at(half(DECK_Z) * e, DECK_Z), .07, dark, .05)
        w = 12.45 * FLAT; h = w * tan; gaps = [(-h, h)] if k != 4 else [(-h, -1.4), (1.4, h)]
        for y0, y1 in gaps: rail(b, q(w, y0, DECK_Z + .1), q(w, y1, DECK_Z + .1))
    n = 96; ring = lambda r, z: [(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z) for k in range(n)]
    def eight(r, z): r8 = lambda t: r * FLAT / math.cos((t + math.pi / 8) % (math.pi / 4) - math.pi / 8); return [(r8(2 * math.pi * k / n) * math.cos(2 * math.pi * k / n), r8(2 * math.pi * k / n) * math.sin(2 * math.pi * k / n), z) for k in range(n)]
    def band(lo, hi, m, out):
        for k in range(n): j = (k + 1) % n; t = 2 * math.pi * (k + .5) / n; faced(b, [lo[k], lo[j], hi[j], hi[k]], m, (0, 0, 1) if out == 0 else (out * math.cos(t), out * math.sin(t), 0))
    edge_, step_ = HOLE_R + 1.2, HOLE_R - .02
    band(ring(edge_, DECK_Z), eight(13.0, DECK_Z), pale, 0); band(ring(edge_, DECK_Z + .10), eight(12.6, DECK_Z + .10), grating, 0); band(eight(12.6, DECK_Z), eight(12.6, DECK_Z + .10), grating, 1)
    band(ring(step_, DECK_Z + .12), ring(edge_, DECK_Z + .12), plain_steel, 0); band(ring(step_, ROOF_Z), ring(step_, DECK_Z + .12), dark_steel, -1)
    # Inside the tunnel. The hole is wider than the tunnel, so it leaves a ledge on each side.
    far_, m = slope(ROOF_Z), dark
    for e in (-1, 1): faced(b, [(e * TUNNEL, y, z) for y, z in ((-LOW, GROUND), (LOW, GROUND), (LOW, LIP_Z), (far_, ROOF_Z), (-far_, ROOF_Z), (-LOW, LIP_Z))], m, (-e, 0, 0))
    cut = lambda x: math.sqrt(max(HOLE_R ** 2 - x * x, 0)); xs = [-TUNNEL + 2 * TUNNEL * k / 24 for k in range(25)]; ledge = [TUNNEL + (HOLE_R - TUNNEL) * (k / 8) for k in range(9)]
    for x0, x1 in zip(xs, xs[1:]):
        for e in (-1, 1): faced(b, [(x0, e * cut(x0), ROOF_Z), (x1, e * cut(x1), ROOF_Z), (x1, e * far_, ROOF_Z), (x0, e * far_, ROOF_Z)], m, (0, 0, -1))
    for x0, x1 in zip(ledge, ledge[1:]):
        for e in (-1, 1): faced(b, [(e * x0, -cut(x0), ROOF_Z), (e * x1, -cut(x1), ROOF_Z), (e * x1, cut(x1), ROOF_Z), (e * x0, cut(x0), ROOF_Z)], m, (0, 0, 1))
    prism(b, [(-9.5, GROUND), (9.5, GROUND), (1.2, GROUND + 6.6), (-1.2, GROUND + 6.6)], -TUNNEL + .02, TUNNEL - .02, dark_steel, lambda y, z, t: (t, y, z))
    b.lathe([(11.0 + .24 * math.cos(t), DECK_Z + .62 + .24 * math.sin(t)) for t in (2 * math.pi * k / 8 for k in range(9))], 64, pipe_blue, cap=False)
    for k in range(32): t = 2 * math.pi * (k + .5) / 32; e = lambda r, z: (r * math.cos(t), r * math.sin(t), DECK_Z + z); b.beam(e(11.0, .62), e(10.35, .78), .10, plain_steel, 6); b.beam(e(10.35, .78), e(10.15, .83), .12, plain_steel, 6, .19)
    for k in range(8): t = math.radians(45 * k + 22.5); e = lambda r, y, z: (r * math.cos(t) - y * math.sin(t), r * math.sin(t) + y * math.cos(t), z); b.box(e(9.9, 0, DECK_Z + .05), (2.6, 1.7, .5), mount_gray, t); b.beam(e(9.7, -.8, 0), e(9.7, .8, 0), .24, plain_steel, 12)
    q = round_z(1)
    for e in (-1.5, 1.5):  # Two pipes bring the water up the side by the tower. They come out of the ground.
        way = [q(x, y, z) for x, y, z in ((41, e, GROUND - 1), (41, e, GROUND + .2), (40.3, e, GROUND + .9), (LOW + 2.2, e, GROUND + .9), (LOW + .9, e, GROUND + 1.5), (HIGH + 1.4, e, DECK_Z + .2), (HIGH + .3, e, DECK_Z + .85), (10.9, e * .6, DECK_Z + .85))]
        for p, r in zip(way, way[1:]): b.beam(p, r, .55, pipe_blue, 16)
        for p in way[1:-1]: b.ball(p, .55, pipe_blue, 16, 8)
        for x in (30, 36): b.beam(q(x - .16, e, GROUND + .9), q(x + .16, e, GROUND + .9), .76, plain_steel, 16); bar(b, q(x, e, GROUND - .3), q(x, e, GROUND + .5), .6, pale, 1.4)
        for t in (.2, .5, .8): z = LIP_Z + (DECK_Z - LIP_Z) * t; bar(b, q(slope(z) + .35, e - .75, z + .3), q(slope(z) + .35, e + .75, z + .3), .5, mount_gray, 1.0)
    # Stairs up the side that faces away from the tower. The first three are in front of the pad's foot, down to the ground.
    q = round_z(4); n = 44; up = lambda u, y: q(LOW + .5 - (LOW - HIGH + .5) * u, y, GROUND + 1 + (DECK_Z - GROUND - 1) * u)
    for k in range(-3, n): brick_at(b, *up((k + .5) / n, 0), .62, 2.5, .34, pale)
    for e in (-1.35, 1.35):
        p, r = up(-.068, e), up(1, e); bar(b, p, r, .22, mount_gray, .5)
        for k in range(13): u = p.lerp(r, k / 12); b.beam(u, u + Vector((0, 0, 1.2)), .04, mount_gray, 4)
        for z in (.65, 1.2): b.beam(p + Vector((0, 0, z)), r + Vector((0, 0, z)), .04, mount_gray, 4)
    saturn(b, on_pad_side(3, -6.2), 5.0); words(b, 'SPACE RACE', 0, 0, 1.9, navy, at=on_pad_side(3, -11.9), step=5)

def corners(x0, x1, y): return [(x1, y), (x0, y), (x0, -y), (x1, -y)]
def bay(b, low, high, z0, z1, w, stairs=True, way=None):
    """One stretch of the tower between four corners below and four above, with a plate at every joint. way is a side left open to walk through, 2 for -y."""
    m = poppy
    for k in range(4):
        p, r, p1, r1 = (Vector((X_T + x, y, z)) for (x, y), z in ((low[k], z0), (low[(k + 1) % 4], z0), (high[k], z1), (high[(k + 1) % 4], z1))); bar(b, p, p1, w, m); bar(b, p1, r1, w * .62, m)
        if k == way:  # Braces under the floor and in the top corners.
            up = Vector((0, 0, CREW_Z - z0 - .35)); low_ = (p + r) / 2 + up; bar(b, p + up, r + up, w * .45, m); bar(b, p, low_, w * .36, m); bar(b, r, low_, w * .36, m); brick_at(b, *p, w * 1.28, w * 1.28, 1.0, m)
            for u, v, e in ((p, p1, r1), (r, r1, p1)): bar(b, u.lerp(v, .55), v.lerp(e, .20), w * .36, m)
            continue
        bar(b, p, r1, w * .36, m); bar(b, r, p1, w * .36, m)
        out = Vector((0, 0, 1)).cross(r - p).normalized() * -1; along = (r - p).normalized(); mid = p.lerp(r1, (r - p).length / ((r - p).length + (r1 - p1).length)); put = lambda c, s: lambda x, z, t: c + along * (x * s) + out * t + Vector((0, 0, z))
        prism(b, [(-.62, -.42), (-.42, -.62), (.42, -.62), (.62, -.42), (.62, .42), (.42, .62), (-.42, .62), (-.62, .42)], -w * .25, w * .25, m, put(mid, 1)); brick_at(b, *p, w * 1.28, w * 1.28, 1.0, m)
        for c, s in ((p1, 1), (r1, -1)): prism(b, [(0, .1), (s * 1.7, .1), (s * 1.7, -.35), (s * .5, -1.7), (0, -1.7)], -w * .34, w * .34, m, put(c, 1))
    if not stairs: return
    for j, s in ((0, 1), (1, -1)):
        z, up, n = z0 + j * (z1 - z0) / 2, (z1 - z0) / 2, 16
        for x in (2.35, 3.45): bar(b, (X_T + x, -s * 2.7, z), (X_T + x, s * 2.7, z + up), .09, mount_gray, .28); b.beam((X_T + x, -s * 2.7, z + 1.05), (X_T + x, s * 2.7, z + up + 1.05), .04, mount_gray, 4)
        for k in range(n): u = (k + .5) / n; brick_at(b, X_T + 2.9, -s * 2.7 + s * 5.4 * u, z + up * u, 1.05, .30, .05, grating)
        brick_at(b, X_T + 2.9, s * 3.3, z + up, 1.3, 1.3, .08, grating)
def gantry(b):
    square, knee, splay = corners(-HALF_T, HALF_T, HALF_T), corners(-HALF_T, 6.4, 6.0), corners(-HALF_T, 9.0, 8.2)
    bay(b, splay, knee, GROUND, GROUND + 10, .92, False); bay(b, knee, square, GROUND + 10, FOOT_Z, .82, False)
    for k in range(12): bay(b, square, square, FOOT_Z + BAY * k, FOOT_Z + BAY * (k + 1), .72, way=2 if k == CREW_K else None)
    for x, y in splay: high = GROUND + (7.6 if x < 0 else 1.3); b.lathe([(2.6, GROUND - 1), (2.6, high - .8), (2.0, high - .1)], 4, pale, (X_T + x, y, 0), False, math.pi / 4); brick_at(b, X_T + x, y, high, 2.1, 2.1, .2, plain_steel)
    sx = X_T - .9
    sleeve(b, sx, 0, LOW_Z + 3.0, CREW_Z - .10, 2.9, 2.75, lift_cream)
    for z0, z1 in ((GROUND - 1, LOW_Z - .10), (CREW_Z + 3.0, TOP_Z)): brick_at(b, sx, 0, (z0 + z1) / 2, 2.9, 2.9, z1 - z0, lift_cream)
    for z in [GROUND + 4 + 4 * k for k in range(27)]: any(e - .1 < z < e + 3 for e in (LOW_Z, CREW_Z)) or sleeve(b, sx, 0, z - .07, z + .07, 3.0, 2.88, mount_gray)
    for s in (-1, 1):
        for k in [k for k in range(12) if s > 0 or k != CREW_K]: brick_at(b, sx, s * 1.46, FOOT_Z + 4 + 8 * k, .9, .05, 1.7, shaft_glass)
    for z in (FOOT_Z, FOOT_Z + 24, FOOT_Z + 48, FOOT_Z + 72):  # A walkway on the sides and back. The front stays clear for the carriage.
        e, w = HALF_T + 1.9, HALF_T + .35; back = X_T + (w + e) / 2
        for s in (-1, 1): brick_at(b, X_T + .9, s * (w + e) / 2, z, 2 * e - 1.8, e - w, .14, grating); brick_at(b, X_T + .9, s * e, z + .05, 2 * e - 1.8, .10, .34, poppy)
        brick_at(b, back, 0, z, e - w, 2 * w, .14, grating); brick_at(b, X_T + e, 0, z + .05, .10, 2 * e, .34, poppy); p = [(X_T - HALF_T - .1, -e, z), (X_T + e, -e, z), (X_T + e, e, z), (X_T - HALF_T - .1, e, z)]
        for a, c in zip(p, p[1:]): rail(b, a, c)
        for s in (-1, 1):
            for x in (-3.6, 0, 3.6): bar(b, (X_T + x, s * HALF_T, z - 1.7), (X_T + x, s * (e - .1), z - .1), .16, poppy)
            brick_at(b, X_T - HALF_T + .2, s * (e + .2), z + 1.5, .5, .9, .7, mount_gray); brick_at(b, X_T - HALF_T - .07, s * (e + .2), z + 1.5, .06, .76, .56, flood)
    e = HALF_T + 1.85; brick_at(b, X_T, 0, TOP_Z + .3, 2 * e, 2 * e, .22, grating)
    for s in (-1, 1):
        brick_at(b, X_T, s * e, TOP_Z + .35, 2 * e + .1, .14, .5, poppy); brick_at(b, X_T + s * e, 0, TOP_Z + .35, .14, 2 * e + .1, .5, poppy); r = e - .1; z = TOP_Z + .4; rail(b, (X_T - r, s * r, z), (X_T + r, s * r, z)); rail(b, (X_T + s * r, -r, z), (X_T + s * r, r, z))
        for t in (-1, 1): p = (X_T + s * e * .976, t * e * .976, z); b.beam(p, (*p[:2], z + 1.2), .05, mount_gray, 5); b.lathe([(.16, 1.2), (.16, 1.4), (.13, 1.68), (.01, 1.75)], 10, beacon, p)
        # The rails that the carriage climbs.
        bar(b, (X_T - HALF_T - .62, s * HALF_T, 2.0), (X_T - HALF_T - .62, s * HALF_T, TOP_Z - .5), .34, plain_steel); bar(b, (X_T - 2.0, s * 3.0, GROUND + 2), (X_T - 2.0, s * 3.0, TOP_Z - 1), .30, pipe_blue if s > 0 else plain_steel)
        for k in range(0, int((TOP_Z - 5) / 2), 2): brick_at(b, X_T - HALF_T - .42, s * HALF_T, 3 + 2 * k, .24, .8, .24, mount_gray)
        z = 60.6 + 1.4 * s; prism(b, [(X_T - 2.4, -HALF_T), (X_T - .6, -HALF_T), (X_T - 1.0, -7.6), (X_T - 2.0, -7.6)], z - .16, z + .16, poppy, lambda x, y, t: (x, y, t))
    brick_at(b, X_T - HALF_T - .5, 0, TOP_Z - .55, 1.7, 6.4, 1.3, mount_gray)

def carriage(b):
    """The frame that climbs the tower. The arms' rails are at its z = 0."""
    x = 17.7
    for s in (-1, 1):
        bar(b, (x, s * 6.3, 3.4), (x, s * 6.3, -9.6), .95, mount_gray)
        for z in (2.6, -8.8):
            brick_at(b, x + .6, s * 5.3, z, 1.9, 1.5, 1.5, mount_gray)
            for e in (-.5, .5): b.beam((x + .25, s * 4.2, z + e), (x + .25, s * 4.8, z + e), .44, plain_steel, 14)
        for z in (-1.05, -5.4):
            for e in (.75, -.75): prism(b, [(x + .3, s * 6.8), (x + .3, s * 5.0), (PIVOT - .7, s * (APART - .75)), (PIVOT - .7, s * (APART + .75))], z + e - .22, z + e + .22, mount_gray, lambda u, v, t: (u, v, t))
        b.beam((PIVOT, s * APART, 0), (PIVOT, s * APART, -6.5), .34, plain_steel, 12); brick_at(b, x - .5, s * 1.3, -3.2, 1.0, 1.0, 1.2, mount_gray)
    for z in (2.9, -3.2, -9.1): bar(b, (x, -6.3, z), (x, 6.3, z), .75, mount_gray)
    for p, q in ((2.9, -3.2), (-3.2, -9.1)): bar(b, (x, -5.9, p), (x, 5.9, q), .32, mount_gray); bar(b, (x, 5.9, p), (x, -5.9, q), .32, mount_gray)
    brick_at(b, x - .95, 0, 3.35, 1.3, 11.0, .08, grating); rail(b, (x - 1.55, -5.5, 3.4), (x - 1.55, 5.5, 3.4))
    for y in (-2.6, -2.2, 2.2, 2.6): brick_at(b, x, y, 3.5, .4, .3, .7, plain_steel)
def catch_arm(b):
    """One arm from its hinge, reaching along -x."""
    m, L, n = lift_cream, ARM_LONG, 7; under = [-(5.6 - 4.1 * k / n) for k in range(n + 1)]; along = [-L * k / n for k in range(n + 1)]; bar(b, (.2, 0, under[0]), (-L, 0, under[-1]), .52, m)
    for y in (-.42, .42): bar(b, (.2, y, -1.05), (-L, y, -1.05), .42, m)
    for k in range(n + 1):
        bar(b, (along[k], -.42, -1.05), (along[k], .42, -1.05), .24, m); brick_at(b, along[k], 0, under[k], .9, .60, .7, m)
        for y in (-.42, .42):
            bar(b, (along[k], y, -1.05), (along[k], 0, under[k]), .24, m)
            if k < n: bar(b, (along[k], y, -1.05), (along[k + 1], 0, under[k + 1]), .20, m)
    x0, x1 = -7.5, -L; mid = (x0 + x1) / 2; brick_at(b, mid, 0, -.21, x0 - x1, .92, .26, plain_steel); brick_at(b, mid, 0, -.04, x0 - x1 - .3, .70, .08, black)
    for k in range(12):  # Springs that take the weight as the pins come down.
        for y in (-.24, .24): x = x0 - .6 - (x0 - x1 - 1.2) * k / 11; b.lathe([(.13, -.86), (.13, -.62), (.20, -.62), (.20, -.34)], 8, mount_gray, (x, y, 0), cap=False)
    for x in (x0, x1): brick_at(b, x, 0, .12, .34, 1.3, 1.0, poppy)
    brick_at(b, -L - .2, 0, -1.2, .9, 1.7, 1.5, poppy); brick_at(b, -L - .66, 0, -1.0, .06, .8, .4, flood); brick_at(b, -4.6, 0, -.80, 7.1, .60, .05, grating)
    for x in (-2.0, -4.6): brick_at(b, x, 0, -1.05, .5, 1.32, .46, poppy)
    for z in (-1.05, -5.4): b.beam((0, 0, z - .5), (0, 0, z + .5), .78, mount_gray, 20)
    b.box((-4.5, 0, -3.5), (.6, .6, .6), mount_gray)
def fuel_arm(b):
    """A covered boom with hoses, from its hinge along -x."""
    end = -FUEL_REACH + 1.5
    for y in (-.8, .8):
        for z in (-1.1, 1.1): bar(b, (0, y, z), (end, y, z), .20, poppy)
    for k in range(9):
        x, w = -2.1 * k, max(-2.1 * (k + 1), end); bar(b, (x, -.8, -1.1), (x, .8, -1.1), .14, poppy)
        for y in (-.8, .8): bar(b, (x, y, -1.1), (x, y, 1.1), .14, poppy); bar(b, (x, y, -1.1 if k % 2 else 1.1), (w, y, 1.1 if k % 2 else -1.1), .12, poppy)
    for y, z, r, m in ((-.4, -.75, .20, plain_steel), (.1, -.75, .20, plain_steel), (.5, -.80, .13, pipe_blue), (-.1, -.30, .14, plain_steel)): b.beam((0, y, z), (end, y, z), r, m, 10)
    x = -FUEL_REACH + .95; brick_at(b, x, 0, 0, 1.9, 2.1, 2.7, lift_cream); brick_at(b, x, 0, .8, 1.94, 2.14, .3, poppy); brick_at(b, -FUEL_REACH - .05, 0, 0, .3, 1.6, 2.1, black); b.beam((0, 0, -1.6), (0, 0, 1.6), .34, mount_gray, 14)
def clamp(b):
    """One of eight that hold the skirt down. Its pin is at the middle and the rocket is on the -x side."""
    prism(b, [(x - 9.7, z) for x, z in ((7.22, .15), (7.9, .15), (8.5, -.5), (10.4, -.5), (10.4, .3), (8.4, 2.4), (7.22, 2.4))], -.42, .42, poppy, lambda x, z, t: (x, t, z))
    for y in (-.62, .62): b.beam((1.0, y, -.3), (-.7, y, 1.4), .12, plain_steel, 8)
def apron(b):
    """The flat ground round the pad, and what the fire has done to it."""
    b.lathe([(43, GROUND - 1), (43, GROUND + .06), (42.6, GROUND + .14)], 8, conc, smooth=False, turn=math.pi / 8)
    for s in (-1, 1): prism(b, [(-TUNNEL, s * 2), (TUNNEL, s * 2), (TUNNEL, s * (LOW + 2)), (TUNNEL + 3, s * 36), (-TUNNEL - 3, s * 36), (-TUNNEL, s * (LOW + 2))], GROUND, GROUND + .17, dark, lambda x, y, t: (x, y, t))
    for k in range(8):
        t = math.pi / 4 * k; p = (40 * math.cos(t), 40 * math.sin(t))
        if k not in (2, 4, 6): b.beam((*p, GROUND), (*p, GROUND + 9), .13, lift_cream, 8, .08); b.lathe([(.2, 9), (.8, 9.2), (.8, 9.35), (.2, 9.7)], 16, poppy, (*p, GROUND)); b.lathe([(.65, 9.1), (.65, 9.19)], 12, flood, (*p, GROUND))

def make_heavy_pad(scene):
    made = []
    for name, make in (('Raised pad', raised_pad), ('Apron', apron), ('Gantry', gantry), ('Carriage', carriage), ('Catch arm', catch_arm), ('Fuel arm', fuel_arm), ('Clamp', clamp),
                       ('Swing ram', lambda b: b.beam((0, 0, 0), (6, 0, 0), .24, plain_steel, 12)), ('Swing rod', lambda b: b.beam((0, 0, 0), (-6, 0, 0), .14, bare_steel, 10)), ('Lift cable', lambda b: b.beam((0, 0, 0), (0, 0, 1), .055, black, 5))):
        b = Build(scene, name); make(b); made.append(b.done())
    print('heavy pad triangles', {o.name: sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made}); return made
