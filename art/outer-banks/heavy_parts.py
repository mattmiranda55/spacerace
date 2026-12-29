"""The heavy lifter's parts, light enough for the game. Their look was settled in art/rockets/large. parts.py runs this."""
R96 = SIZES['hot_ring_96']['diameter'] / 2; HS = 128  # The ship's radius, and how many sides the big round shapes have.
lift_cream = worn(mottle(mat('Lifter cream', '#E9E5D8', .42), '#E2DDCF', '#EFEBE0', .9, 8, .02, (1, 1, .25)), .12); poppy = worn(mottle(mat('Lifter red', '#B8321F', .42), '#AC2C1A', '#C03924', 1.1, 8, .02, (1, 1, .3)), .12)
plain_steel = worn(mottle(mat('Lifter steel', '#B7BABD', .36, .86), '#A8ABAE', '#C6C9CC', 1.6, 8, .02, (1, 1, .16)), .12); bare_steel = worn(mottle(mat('Lifter bright steel', '#C3C6C9', .30, .86), '#B2B5B8', '#D3D6D9', 1.2, 8, .02, (1, 1, .16)), .10); dark_steel = mat('Lifter dark steel', '#55585C', .45, .7); scorched = mottle(mat('Scorched shield', '#4A4540', .62, .45), '#3E3A36', '#6D5A48', 1.6, 8, .03); big_bell = mat('Lifter bell', '#77787A', .34, .8); ship_glass = mat('Lifter window', '#0C1420', .08)

def shape_of(id):
    """How wide a part is at a height, as a radius."""
    s = SIZES[id]; pts = s.get('shape') or [[0, s['diameter']], [s['length'], s['diameter']]]
    def f(z):
        for (z0, d0), (z1, d1) in zip(pts, pts[1:]):
            if z <= z1: return (d0 + (d1 - d0) * max(z - z0, 0) / (z1 - z0)) / 2
        return pts[-1][1] / 2
    f.at = [p[0] for p in pts]; return f
def at_96(a, z, f):
    """A place on a side that may lean: x round it, y up, z out. a is in degrees."""
    a = turned(a); r = f(z); return lambda x, y, up: ((f(z + y) + up) * math.cos(a + x / r), (f(z + y) + up) * math.sin(a + x / r), z + y)
def shell_96(b, f, L, courses, seams=(), z0=GAP, floor=True, roof=True):
    """The outside of a part, in stretches of paint that end at the heights given."""
    low = z0; dirt = grimy(*seams)
    for high, m in courses:
        high = min(high, L - GAP); cuts = sorted({low, high, *[z for z in f.at if low < z < high], *[z for s in seams for z in (s - .3, s, s + .05) if low < z < high]}); b.lathe([(f(z), z) for z in cuts], HS, m, cap=False, sure=True, grime=dirt); low = high
    if floor: b.lathe([(.001, z0), (f(z0), z0)][::-1], HS, dark_steel, cap=False, sure=True, smooth=False)
    if roof: b.lathe([(f(L), L - GAP), (.001, L - GAP)], HS, dark_steel, cap=False, sure=True, smooth=False)
def hoop_96(b, f, z, tall, lift, m): b.lathe([(f(z) - .01, z), (f(z) + lift, z + .01), (f(z + tall) + lift, z + tall - .01), (f(z + tall) - .01, z + tall)], HS, m, cap=False, sure=True)
def seam_96(b, f, z, count=66):
    """A thin strap with rivets above it, where two rings of the skin meet."""
    hoop_96(b, f, z - .05, .10, .014, plain_steel)
    for k in range(count): stud(b, at_96(360 * k / count, z + .17, f), 0, 0, .035, .02, plain_steel, 4)
def duct(b, f, z0, z1, a, w=.55, h=.24, ends=(True, True)):
    """A covered channel for cables and pipes, with straps."""
    outline = [(-w / 2, -.03), (-w / 2, h * .6), (-w * .32, h), (w * .32, h), (w / 2, h * .6), (w / 2, -.03)]; zs = [z0] + [z for z in f.at if z0 < z < z1] + [z1]; n = len(zs); r = at_96(a, 0, f); at = lambda x, z, up: (lambda p: p(x * f(0) / f(z), z, up))(r)
    b.hull([at(x, z, up) for z in zs for x, up in outline], [(6 * j + k, 6 * j + k + 1, 6 * j + k + 7, 6 * j + k + 6) for j in range(n - 1) for k in range(5)] + [tuple(range(6)), tuple(range(6 * n - 6, 6 * n))], lift_cream)
    count = max(1, round((z1 - z0) / 1.6))
    for k in range(count): z = z0 + (z1 - z0) * (k + .5) / count; b.hull([at(x, z + y, up) for up in (-.02, h + .02) for x, y in ((-w * .6, -.05), (w * .6, -.05), (w * .6, .05), (-w * .6, .05))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
    for z, there in zip((z0, z1), ends):
        if there: p = at_96(a, z, f); i = len(b.v); rings = 5; b.v += [p(w * .66 * math.cos(t) * math.cos(u), w * 1.05 * math.sin(t) * math.cos(u), -.03 + (h * 1.25 + .03) * math.sin(u)) for u in (math.pi / 2 * j / rings for j in range(rings)) for t in (2 * math.pi * k / 16 for k in range(16))] + [p(0, 0, h * 1.25)]; [b.face((i + 16 * j + k, i + 16 * j + (k + 1) % 16, i + 16 * j + 16 + (k + 1) % 16, i + 16 * j + 16 + k), plain_steel, True) for j in range(rings - 1) for k in range(16)]; [b.face((i + 16 * rings - 16 + k, i + 16 * rings - 16 + (k + 1) % 16, i + 16 * rings), plain_steel, True) for k in range(16)]
def hatch_96(b, f, a, z, w, h): p = at_96(a, z, f); plate(b, p, w + .07, h + .07, .006, dark_steel, .1); plate(b, p, w, h, .03, lift_cream, .1); [stud(b, p, x * (w / 2 - .09), y * (h / 2 - .09), .03, .045, plain_steel, 5) for x in (-1, 0, 1) for y in (-1, 1)]
def jets(b, f, spots):
    """Clusters of four small steering jets, flush with the skin."""
    for a, z in spots:
        p = at_96(a, z, f); plate(b, p, 1.24, 1.0, .010, dark_steel, .02); plate(b, p, 1.12, .88, .014, black, .02)
        for x in (-.32, .32):
            for y in (-.24, .24): i = len(b.v); b.v += [p(x + r * math.cos(t), y + r * math.sin(t), up) for r, up in ((.16, .020), (.13, .022), (.12, .017)) for t in (2 * math.pi * k / 14 for k in range(14))]; [b.face((i + 14 * j + k, i + 14 * j + (k + 1) % 14, i + 14 * j + 14 + (k + 1) % 14, i + 14 * j + 14 + k), big_bell) for j in range(2) for k in range(14)]; b.face(tuple(range(i + 28, i + 42)), inside)
def porthole(b, f, a, z, r): p = at_96(a, z, f); stud(b, p, 0, 0, r * 1.4, .07, plain_steel, 28); stud(b, p, 0, 0, r * 1.12, .095, dark_steel, 28); stud(b, p, 0, 0, r * 1.2, .105, ship_glass, 28)
def saturn(b, p, size):
    """The company's mark: a planet with a tilted ring."""
    first = len(b.f)
    def disc(x, y, r, up, m):
        i = len(b.v); b.v += [p(x + r * q * math.cos(t), y + r * q * math.sin(t), up) for q in (1, .7, .35) for t in (2 * math.pi * k / 40 for k in range(40))]; b.face(tuple(range(i + 80, i + 120)), m)
        for j in (0, 40):
            for k in range(40): b.face((i + j + k, i + j + (k + 1) % 40, i + j + 40 + (k + 1) % 40, i + j + 40 + k), m)
    def ring(t, e): x, y = size * .60 * e * math.cos(t), size * .19 * e * math.sin(t); return x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42)
    disc(0, 0, size * .32, .016, navy)
    # The ring passes behind the planet at the top, so it's left open there.
    for wide, up, m in ((.17, .022, lift_cream), (.075, .028, navy)): i = len(b.v); b.v += [p(*ring(turned(128 + 284 * k / 60), e), up) for k in range(61) for e in (1 - wide, 1 + wide)]; [b.face((i + 2 * k, i + 2 * k + 1, i + 2 * k + 3, i + 2 * k + 2), m) for k in range(60)]
    disc(*ring(-.75, 1), size * .062, .034, navy); b.sure.update(range(first, len(b.f)))
UNDER = 3.4  # The booster's skirt starts this high above its engines' mouths.
def cluster_96(b, L):
    f = shape_of('cluster_sl_96'); plate_z = SIZES['cluster_sl_96']['engine']['joint']; shell_96(b, f, L, [(L, plain_steel)], (), UNDER, floor=False); b.lathe([(f(UNDER) - .22, plate_z), (f(UNDER) - .22, UNDER), (f(UNDER), UNDER)], HS, dark_steel, cap=False, sure=True, smooth=False); b.lathe([(.001, plate_z), (f(UNDER) - .22, plate_z)], HS, heat, cap=False, sure=True, smooth=False)
    for k in range(90): p = at_96(4 * k, UNDER + 1.75, f); b.hull([p(x, y, up) for up in (-.02, .10) for x, y in ((-.08, -1.35), (.08, -1.35), (.08, 1.35), (-.08, 1.35))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
    hoop_96(b, f, L - .12, .10, .014, plain_steel)
SEAMS = [.8 + 5.2 * k for k in range(1, 6)]  # Between the letters.
def tank_booster_96(b, L):
    f = shape_of('tank_booster_96'); shell_96(b, f, L, [(L, lift_cream)], SEAMS)
    for z in SEAMS: seam_96(b, f, z)
    hoop_96(b, f, .02, .10, .014, plain_steel); duct(b, f, .8, L - GAP, -45, ends=(True, False)); duct(b, f, .8, L - GAP, 135, ends=(True, False))
    for k, letter in enumerate('SPACE RACE'):
        if letter != ' ': words(b, letter, 0, 0, 2.2, navy, at=at_96(-135, L - 1.5 - 2.6 * k, f), step=.3)
    for a, z in ((-162, 3), (-12, 3), (-170, 26)): hatch_96(b, f, a, z, 1.2, 1.6)
def tank_shoulder_96(b, L):
    f = shape_of('tank_shoulder_96'); shell_96(b, f, L, [(3, lift_cream), (5.6, poppy), (L, lift_cream)], (3, 5.6)); hoop_96(b, f, .02, .10, .014, plain_steel); seam_96(b, f, 3); seam_96(b, f, 5.6); duct(b, f, GAP, L - GAP, -45, ends=(False, False)); duct(b, f, GAP, L - GAP, 135, ends=(False, False))
    flag(b, 0, 0, 1.3, at=at_96(-162, 1.5, f)); words(b, '01', 0, 0, 1.5, navy, at=at_96(-135, 7.4, f), step=.3)
    for a in (-152, -94): hatch_96(b, f, a, 7.4, 1.0, 1.0)
def pins_96(b, f, z):
    """The tower's arms close under these."""
    for a in (0, 180):
        r = f(z) + .3; c, s = math.cos(turned(a)), math.sin(turned(a)); at = lambda x, y, up: ((r + x) * c - y * s, (r + x) * s + y * c, z + up)
        for x0, x1, w, m in ((-.5, .36, .62, plain_steel), (.3, 1.5, .46, plain_steel), (1.48, 1.82, .70, plain_steel), (1.80, 1.87, .55, poppy)): b.beam(at(x0, 0, 0), at(x1, 0, 0), w, m, 28)
        for y in (-.45, .45): i = [at(x, y + t, up) for t in (-.06, .06) for x, up in ((-.4, .5), (.55, .5), (.1, -1.9), (-.4, -1.9))]; b.hull(i, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
PETALS = SIZES['booster_head_96']['gridFin']['petals']; PETAL_TALL, PETAL_HALF = 5.6, 24
def booster_head_96(b, L):
    f = shape_of('booster_head_96'); shell_96(b, f, L, [(10.2, lift_cream), (L, bare_steel)], (10.2,)); hoop_96(b, f, .02, .10, .014, plain_steel); z0, z1 = PETALS['hinge'], PETALS['hinge'] + PETAL_TALL
    for z in (10.4, 12.2): hoop_96(b, f, z, .46, .16, plain_steel)
    for k in range(60): p = at_96(6 * k, 11.53, f); b.hull([p(x, y, up) for up in (-.02, .13) for x, y in ((-.06, -.7), (.06, -.7), (.06, .7), (-.06, .7))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
    for a in (-45, 135): duct(b, f, GAP, 1.0, a, ends=(False, True))
    for k in range(PETALS['count']):
        a = PETALS['turn'] + 360 * k / PETALS['count']; i = len(b.v); n = 12; first = len(b.f)
        for z in (z0 - .06, z1 + .06): b.v += [((f(z) + .012) * math.cos(t), (f(z) + .012) * math.sin(t), z) for t in (turned(a + PETAL_HALF * 1.03 * (2 * j / n - 1)) for j in range(n + 1))]
        for j in range(n): b.face((i + j, i + j + 1, i + n + j + 2, i + n + j + 1), dark_steel, True)
        b.sure.update(range(first, len(b.f)))
        for e in (-.6, 0, .6): p = at_96(a + PETAL_HALF * e, z0, f); b.hull([p(x, y, up) for up in (-.05, .24) for x, y in ((-.27, -.24), (.27, -.24), (.27, .1), (-.27, .1))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
    pins_96(b, f, 11.5)
def petal(b, L):
    """One brake panel, standing on its hinge and facing away from the rocket, with the middle of its hinge at the middle of the model."""
    f = shape_of('booster_head_96'); z0 = PETALS['hinge']; n = 16; rows = 3; i = len(b.v); w = n + 1; first = len(b.f)
    def at(t, z, lift): r = f(z0 + z) + lift; a = turned(PETAL_HALF * t); return (r * math.sin(a), f(z0) - r * math.cos(a), z)
    for lift in (.22, .05): b.v += [at(2 * k / n - 1, PETAL_TALL * j / rows, lift) for j in range(rows + 1) for k in range(w)]
    far = w * (rows + 1)
    for j in range(rows):
        for k in range(n): q = i + j * w + k; b.face((q, q + 1, q + w + 1, q + w), lift_cream, True); b.face((far + q, far + q + w, far + q + w + 1, far + q + 1), plain_steel, True)
    rim = list(range(w)) + [j * w + n for j in range(1, rows + 1)] + [rows * w + k for k in range(n - 1, -1, -1)] + [j * w for j in range(rows - 1, 0, -1)]
    for a, c in zip(rim, rim[1:] + rim[:1]): b.face((i + a, i + far + a, i + far + c, i + c), plain_steel)
    b.sure.update(range(first, len(b.f)))
    for z in (.5, PETAL_TALL / 2, PETAL_TALL - .5):
        for k in range(8): b.beam(at(-.9 + 1.8 * k / 8, z, -.04), at(-.9 + 1.8 * (k + 1) / 8, z, -.04), .11, plain_steel, 4)
    for t in (-.8, 0, .8): b.beam(at(t, .3, -.04), at(t, PETAL_TALL - .3, -.04), .11, plain_steel, 4)
def hot_ring_96(b, L):
    """An open lattice over a shield that turns the ship's fire outward."""
    low, high, m = .28, L - .30, R96 - .15; count = 32
    for z0, z1 in ((GAP, low), (high, L - GAP)): b.lathe([(R96 - .32, z0), (R96 + .01, z0), (R96 + .01, z1), (R96 - .32, z1), (R96 - .32, z0)], HS, plain_steel, cap=False, sure=True, smooth=False)
    for k in range(count):
        for way in (-1, 1):
            p = [(m * math.cos(a), m * math.sin(a), low - .04 + (high - low + .08) * j / 3) for j in range(4) for a in [2 * math.pi / count * (k + way * 2 * j / 3)]]
            for a, c in zip(p, p[1:]): b.beam(a, c, .115, plain_steel, 4)
    shield = [(R96 - .30, .02), (R96 - .9, .10), (R96 - 1.9, .42), (R96 - 3.0, 1.02), (R96 - 3.9, 1.72), (.35, 2.15), (.001, 2.2)]; b.lathe(shield, 96, scorched, cap=False, sure=True)
def engine_vac_96(b, L):
    f = shape_of('engine_vac_96'); deep, w = SIZES['engine_vac_96']['engine']['joint'], R96 - .14; shell_96(b, f, L, [(2.6, plain_steel), (L, lift_cream)], (2.6,), floor=False); seam_96(b, f, 2.6)
    b.lathe([(R96, GAP), (w - .06, GAP), (w - .06, .12), (w, .12), (w, deep), (.001, deep)][::-1], HS, dark_steel, cap=False, sure=True, smooth=False)
    for k in range(48): a = 2 * math.pi * k / 48; b.beam(((w - .03) * math.cos(a), (w - .03) * math.sin(a), .15), ((w - .03) * math.cos(a), (w - .03) * math.sin(a), deep), .07, dark_steel, 4)
    for z in (1.0, 2.3): b.lathe([(w, z - .05), (w - .16, z - .04), (w - .16, z + .04), (w, z + .05)], 96, dark_steel, cap=False)
    jets(b, f, [(a, 4.9) for a in (-110.625, -69.375, 69.375, 110.625)]); duct(b, f, 4.4, L - GAP, -26, .45, .2, (True, False)); duct(b, f, 4.4, L - GAP, -154, .45, .2, (True, False))
def cargo_bay_96(b, L):
    f = shape_of('cargo_bay_96'); shell_96(b, f, L, [(L, lift_cream)], (L - .06,)); z0, z1 = .2, 11.2
    for a in (-127.5, -52.5): p = at_96(a, (z0 + z1) / 2, f); plate(b, p, .10, z1 - z0 + .1, .012, plain_steel, .01); plate(b, p, .03, z1 - z0, .016, inside, .005)
    for z in (z0, z1):
        for k in range(5): p = at_96(-120 + 15 * k, z, f); plate(b, p, turned(15) * R96 + .01, .10, .012, plain_steel, .001); plate(b, p, turned(15) * R96 + .01, .03, .016, inside, .001)
    saturn(b, at_96(-90, 5.7, f), 3.1)
    for a in (-26, -154): duct(b, f, GAP, 12.0, a, .45, .2, (False, True))
    for a in (20, 160): hatch_96(b, f, a, 4.2, .9, 1.3)
def tank_short_96(b, L): f = shape_of('tank_short_96'); shell_96(b, f, L, [(L, poppy)], ()); seam_96(b, f, .08)
def tank_medium_96(b, L):
    f = shape_of('tank_medium_96'); shell_96(b, f, L, [(L, lift_cream)], (L / 2,)); seam_96(b, f, L / 2); hoop_96(b, f, .02, .10, .014, plain_steel)
    for a in (-30, -150): duct(b, f, GAP, L - GAP, a, .45, .2, (False, False))
CREW_IN = 4.42  # The radius that windows and the door are measured at, on the crew section's inside wall. art/ship-cabin/room.py has the same places, half a meter lower.
SHIP_WINDOWS, SHIP_PORT, SHIP_DOOR = [(a, 4.8, 2.30, 1.42, .30) for a in (-129.375, -90, -50.625)], (-90, 2.1, 1.0, 1.0, .50), (-24.375, 1.52, 1.10, 1.96, .30)  # Their angle and middle, and how wide, tall and round they are.
def on_deck(f, a, z): a = turned(a); return lambda x, y, up: ((f(z + y) + up) * math.cos(a + x / CREW_IN), (f(z + y) + up) * math.sin(a + x / CREW_IN), z + y)
def round_edge(w, h, r, e=0, n=6):
    """A rounded outline, e bigger all round, with points along its long sides so it bends with the skin."""
    p = [(sx * (w / 2 - r) + (r + e) * math.cos(t), sy * (h / 2 - r) + (r + e) * math.sin(t)) for sx, sy, q in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)) for t in (math.pi / 2 * (q + k / n) for k in range(n + 1))]; out = []
    for c, d in zip(p, p[1:] + p[:1]): k = max(1, round((abs(d[0] - c[0])) / .19)); out += [(c[0] + (d[0] - c[0]) * i / k, c[1] + (d[1] - c[1]) * i / k) for i in range(k)]
    return out
def opening_96(b, f, a, z, w, h, r, wide=.21):
    """A riveted frame round a hole in the skin."""
    at = on_deck(f, a, z); i, first = len(b.v), len(b.f); rings = [round_edge(w, h, r, e) for e in (0, 0, .02, wide - .03, wide)]; n = len(rings[0])
    b.v += [at(x, y, up) for ring, up in zip(rings, (-.16, .025, .035, .035, -.01)) for x, y in ring]
    for j in range(4):
        for k in range(n): b.face((i + j * n + k, i + (j + 1) * n + k, i + (j + 1) * n + (k + 1) % n, i + j * n + (k + 1) % n), dark_steel, j not in (0, 3))
    b.sure.update(range(first, len(b.f)))
    for x, y in round_edge(w, h, r, .10, 3): stud(b, lambda u, v, up: at(x + u, y + v, up + .035), 0, 0, .022, .012, plain_steel, 5)
def pierced_96(b, f, L, m, seams, holes):
    """The skin with a hole behind each frame."""
    gaps = [(turned(a) - (w / 2 + .03) / CREW_IN, turned(a) + (w / 2 + .03) / CREW_IN, z - h / 2 - .03, z + h / 2 + .03) for a, z, w, h, r in holes]; dirt = grimy(*seams); zs = sorted({GAP, L - GAP, *[z for s in seams for z in (s - .3, s, s + .05)], *[z for g in gaps for z in g[2:]]})
    turns = sorted({round(2 * math.pi * k / HS - math.pi, 6) for k in range(HS)} | {round(t, 6) for g in gaps for t in g[:2]}); n = len(turns); i, first = len(b.v), len(b.f); b.v += [(f(z) * math.cos(t), f(z) * math.sin(t), z) for z in zs for t in turns]; b.grime.update({i + j * n + k: dirt(z) for j, z in enumerate(zs) for k in range(n)})
    for j, (z0, z1) in enumerate(zip(zs, zs[1:])):
        for k in range(n):
            t = (turns[k] + (turns[k + 1] if k + 1 < n else turns[0] + 2 * math.pi)) / 2; q = (k + 1) % n
            if not any(g[0] < t < g[1] and g[2] < (z0 + z1) / 2 < g[3] for g in gaps): b.face((i + j * n + k, i + j * n + q, i + (j + 1) * n + q, i + (j + 1) * n + k), m, True)
    b.sure.update(range(first, len(b.f)))
    b.lathe([(.001, GAP), (f(GAP), GAP)][::-1], HS, dark_steel, cap=False, sure=True, smooth=False); b.lathe([(f(L), L - GAP), (.001, L - GAP)], HS, dark_steel, cap=False, sure=True, smooth=False)
def crew_deck_96(b, L):
    f = shape_of('crew_deck_96'); pierced_96(b, f, L, lift_cream, (4.0,), SHIP_WINDOWS + [SHIP_PORT, SHIP_DOOR])
    for w in SHIP_WINDOWS + [SHIP_DOOR]: opening_96(b, f, *w)
    opening_96(b, f, *SHIP_PORT, wide=.28); pins_96(b, f, SIZES['crew_deck_96']['catchPins'])
def crew_panes_96(b, L):
    """The glass, by itself, because it's dark until someone can see in."""
    f = shape_of('crew_deck_96')
    for a, z, w, h, r in SHIP_WINDOWS + [SHIP_PORT]:
        at = on_deck(f, a, z); i, first, m = len(b.v), len(b.f), 14; b.v += [at((w + .1) * (k / m - .5), y, -.13) for k in range(m + 1) for y in (-h / 2 - .05, h / 2 + .05)]
        for k in range(m): b.face((i + 2 * k, i + 2 * k + 2, i + 2 * k + 3, i + 2 * k + 1), ship_glass, True)
        b.sure.update(range(first, len(b.f)))
def crew_door_96(b, L):
    """The outer door, shut. It slides sideways into the wall."""
    f = shape_of('crew_deck_96'); a, z, w, h, r = SHIP_DOOR; at = on_deck(f, a, z); w, h = w - .02, h - .02; n = 16; i, first = len(b.v), len(b.f); xs = [w * (k / n - .5) for k in range(n + 1)]
    def tall(x): e = max(0, abs(x) - (w / 2 - r)); return h / 2 - r + math.sqrt(max(0, r * r - e * e))
    b.v += [at(x, s * tall(x), up) for x in xs for up in (-.035, -.075) for s in (-1, 1)]
    for k in range(n):
        p, q = i + 4 * k, i + 4 * k + 4; b.face((p, q, q + 1, p + 1), lift_cream, True); b.face((p + 2, p + 3, q + 3, q + 2), plain_steel, True); b.face((p + 1, q + 1, q + 3, p + 3), dark_steel); b.face((p, p + 2, q + 2, q), dark_steel)
    e = i + 4 * n; b.face((i, i + 1, i + 3, i + 2), dark_steel); b.face((e, e + 2, e + 3, e + 1), dark_steel); b.sure.update(range(first, len(b.f)))
    near = lambda x, y, up: at(x, y, up - .035); stud(b, near, 0, .5, .21, .012, dark_steel, 24); stud(b, near, 0, .5, .15, .016, ship_glass, 24); p = [near(x, y - .05, up) for up in (0, .05) for x, y in ((-.17, -.035), (.17, -.035), (.17, .035), (-.17, .035))]; b.hull(p, [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], poppy)
def folding_leg_96(b, L): folding_leg_46(b, L, R96)
def nose_96(b, L):
    f = shape_of('nose_96'); shell_96(b, f, 11.2, [(11.15, lift_cream)], (1.8,), roof=False); seam_96(b, f, 1.8); b.lathe([(.66, 11.02), (.68, 11.12), (.42, 11.32), (.001, L)], 40, plain_steel, cap=False, sure=True); jets(b, f, [(a, 3.4) for a in (-146.25, -33.75, 33.75, 146.25)]); hatch_96(b, f, -90, 5.8, .8, .8)

def steer_96(name, thick, flap):
    """A fin with a rudder along its lower edge. Its root lies on the rocket's skin."""
    s = SIZES[name]; fin = s['fin']; root, L = -s['diameter'] / 2, s['length']; span, tip, top = fin['span'], fin['tipChord'], L - fin['sweep']; low = L - fin['sweep'] - tip; line = lambda x: L - fin['sweep'] * (x - root) / span
    def panel(b, pts, t, m, cut=.12):
        """A flat plate with its edges cut back."""
        mid = sum((Vector((x, 0, z)) for x, z in pts), Vector()) / len(pts); n = len(pts); thin = [(x + (mid.x - x) / max(abs(mid.x - x), .01) * cut * .5, z + (mid.z - z) / max(abs(mid.z - z), .01) * cut * .5) for x, z in pts]; rings = ((-t / 2, thin), (-t / 2 + cut, pts), (t / 2 - cut, pts), (t / 2, thin))
        b.hull([side(Vector((x, y, z))) for y, ring in rings for x, z in ring], [tuple(range(n)), tuple(reversed(range(3 * n, 4 * n)))] + [(j * n + k, (j + 1) * n + k, (j + 1) * n + (k + 1) % n, j * n + (k + 1) % n) for j in range(3) for k in range(n)], m)
    def make(b, L):
        tipx = root + span; cut = low + flap; panel(b, [(root - .12, L), (tipx, top), (tipx, cut), (root - .12, cut)], thick, poppy); panel(b, [(root + .3, cut - .09), (tipx - .02, cut - .09), (tipx - .10, low), (root + .3, low)], thick * .78, poppy)
        for p, q in (((root + .02, L), (tipx, top)), ((tipx, top + .1), (tipx, cut + .05))): b.beam(side(Vector((p[0], 0, p[1]))), side(Vector((q[0], 0, q[1]))), thick * .62, plain_steel, 8)
        t = thick * 1.0; b.hull([side(Vector((x, y, z))) for x, z, w in ((root - .15, L + .6, .7), (root + .28, L - .6, .9), (root + .42, L - 2 if L > 8 else L - 1.4, 1), (root + .42, .1, 1), (root - .15, 0, 1)) for y in (-t * w, t * w)], [(0, 2, 3, 1), (2, 4, 5, 3), (4, 6, 7, 5), (6, 8, 9, 7), (8, 0, 1, 9), (0, 8, 6, 4, 2), (1, 3, 5, 7, 9)], lift_cream)
        for e in (.18, .5, .82): x = root + .35 + (span - .35) * e; b.beam(side(Vector((x - .28, 0, cut - .05))), side(Vector((x + .28, 0, cut - .05))), thick * .46, plain_steel, 12)
        for y in (-1, 1):
            for k in range(12): x = root + .7 + (span - 1.1) * k / 11; b.beam(side(Vector((x, y * (thick / 2 - .01), cut + .45))), side(Vector((x, y * (thick / 2 + .02), cut + .45))), .05, plain_steel, 5)
    return make

HEAVY = {'cluster_sl_96': cluster_96, 'tank_booster_96': tank_booster_96, 'tank_shoulder_96': tank_shoulder_96, 'booster_head_96': booster_head_96, 'hot_ring_96': hot_ring_96, 'engine_vac_96': engine_vac_96, 'cargo_bay_96': cargo_bay_96, 'tank_short_96': tank_short_96, 'tank_medium_96': tank_medium_96, 'crew_deck_96': crew_deck_96, 'nose_96': nose_96, 'folding_leg_96': folding_leg_96, 'fin_96': steer_96('fin_96', .52, 1.5), 'wing_96': steer_96('wing_96', .52, 1.9), 'nose_fin_96': steer_96('nose_fin_96', .52, 1.0)}
HEAVY_EXTRAS = [('crew_deck_96 panes', crew_panes_96, 8), ('crew_deck_96 door', crew_door_96, 8), ('booster_head_96 petal', petal, 0), ('folding_leg_96 foot', foot_46, 0), ('folding_leg_96 strut', strut_46, 1)]
