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
def saturn(b, f, a, z, size):
    """The company's mark: a planet with a tilted ring."""
    p = at_96(a, z, f); first = len(b.f)
    def disc(x, y, r, up, m):
        i = len(b.v); b.v += [p(x + r * q * math.cos(t), y + r * q * math.sin(t), up) for q in (1, .7, .35) for t in (2 * math.pi * k / 40 for k in range(40))]; b.face(tuple(range(i + 80, i + 120)), m)
        for j in (0, 40):
            for k in range(40): b.face((i + j + k, i + j + (k + 1) % 40, i + j + 40 + (k + 1) % 40, i + j + 40 + k), m)
    def ring(t, e): x, y = size * .60 * e * math.cos(t), size * .19 * e * math.sin(t); return x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42)
    disc(0, 0, size * .32, .016, navy)
    # The ring passes behind the planet at the top, so it's left open there.
    for wide, up, m in ((.17, .022, lift_cream), (.075, .028, navy)): i = len(b.v); b.v += [p(*ring(turned(128 + 284 * k / 60), e), up) for k in range(61) for e in (1 - wide, 1 + wide)]; [b.face((i + 2 * k, i + 2 * k + 1, i + 2 * k + 3, i + 2 * k + 2), m) for k in range(60)]
    disc(*ring(-.75, 1), size * .062, .034, navy); b.sure.update(range(first, len(b.f)))
def bells_96(b, id, mouth_z, tall, roof, throat, segs):
    """Every engine of a part: a ribbed bell, its chamber and a boot where it goes through the plate."""
    e = SIZES[id]['engine']; r = e['mouth']
    for ring in e['rings']:
        for k in range(ring['count']):
            a = turned(ring.get('turn', 0) + 360 * k / ring['count']); x, y = ring['out'] * math.cos(a), ring['out'] * math.sin(a); curve = [(r * (throat + (1 - throat) * math.sin(t * math.pi / 2) ** .85), mouth_z + tall * (1 - t)) for t in (j / 8 for j in range(9))][::-1]
            b.lathe([(r * .97, mouth_z), (r + .02, mouth_z + .02), (r + .02, mouth_z + .09)] + [(q, z) for q, z in curve[1:]], segs, big_bell, (x, y, 0), cap=False, sure=True); b.lathe([(q * .97, z + .005) for q, z in curve[::-1]], segs, inside, (x, y, 0), cap=False, sure=True)
            for j in range(2, 8): q, z = curve[j]; b.lathe([(q - .01, z - .035), (q + .035, z), (q - .01, z + .035)], segs, big_bell, (x, y, 0), cap=False)
            top = mouth_z + tall; b.lathe([(r * throat, top - .02), (r * throat * 1.35, top + (roof - top) * .3), (r * throat * 1.35, top + (roof - top) * .6), (r * .5, roof - .28), (r * .55, roof - .02)], 20, metal, (x, y, 0), cap=False)
            for t in (.5, 3.4): c = turned(47 * k) + t; b.beam((x + r * .42 * math.cos(c), y + r * .42 * math.sin(c), top + (roof - top) * .1), (x + r * .42 * math.cos(c), y + r * .42 * math.sin(c), roof), .16, metal, 10)

UNDER = 3.4  # The booster's skirt starts this high above its engines' mouths.
def cluster_96(b, L):
    f = shape_of('cluster_sl_96'); plate_z = UNDER + .9; shell_96(b, f, L, [(L, plain_steel)], (), UNDER, floor=False); b.lathe([(f(UNDER) - .22, plate_z), (f(UNDER) - .22, UNDER), (f(UNDER), UNDER)], HS, dark_steel, cap=False, sure=True, smooth=False); b.lathe([(f(UNDER) - .22, plate_z), (.001, plate_z)], HS, heat, cap=False, smooth=False)
    for k in range(90): p = at_96(4 * k, UNDER + 1.75, f); b.hull([p(x, y, up) for up in (-.02, .10) for x, y in ((-.08, -1.35), (.08, -1.35), (.08, 1.35), (-.08, 1.35))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
    bells_96(b, 'cluster_sl_96', 0, 3.1, plate_z, .27, 32); hoop_96(b, f, L - .12, .10, .014, plain_steel)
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
    for a in (0, 180):
        # The tower's arms close under these.
        z = 11.5; r = f(z) + .3; c, s = math.cos(turned(a)), math.sin(turned(a)); at = lambda x, y, up: ((r + x) * c - y * s, (r + x) * s + y * c, z + up)
        for x0, x1, w, m in ((-.5, .36, .62, plain_steel), (.3, 1.5, .46, plain_steel), (1.48, 1.82, .70, plain_steel), (1.80, 1.87, .55, poppy)): b.beam(at(x0, 0, 0), at(x1, 0, 0), w, m, 28)
        for y in (-.45, .45): i = [at(x, y + t, up) for t in (-.06, .06) for x, up in ((-.4, .5), (.55, .5), (.1, -1.9), (-.4, -1.9))]; b.hull(i, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], plain_steel)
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
    f = shape_of('engine_vac_96'); deep, w = 3.5, R96 - .14; shell_96(b, f, L, [(2.6, plain_steel), (L, lift_cream)], (2.6,), floor=False); seam_96(b, f, 2.6)
    b.lathe([(R96, GAP), (w - .06, GAP), (w - .06, .12), (w, .12), (w, deep + .35), (R96 * .8, deep + .12), (R96 * .5, deep), (.001, deep)][::-1], HS, dark_steel, cap=False)
    for k in range(48): a = 2 * math.pi * k / 48; b.beam(((w - .03) * math.cos(a), (w - .03) * math.sin(a), .15), ((w - .03) * math.cos(a), (w - .03) * math.sin(a), deep), .07, dark_steel, 4)
    for z in (1.0, 2.1): b.lathe([(w, z - .05), (w - .16, z - .04), (w - .16, z + .04), (w, z + .05)], 96, dark_steel, cap=False)
    bells_96(b, 'engine_vac_96', .41, 2.52, deep, .15, 40); jets(b, f, [(a, 4.9) for a in (-110.625, -69.375, 48.75, 131.25)]); duct(b, f, 4.4, L - GAP, -30, .45, .2, (True, False)); duct(b, f, 4.4, L - GAP, -150, .45, .2, (True, False))
def cargo_bay_96(b, L):
    f = shape_of('cargo_bay_96'); shell_96(b, f, L, [(L, lift_cream)], (L - .06,)); z0, z1 = .2, 11.2
    for a in (-127.5, -52.5): p = at_96(a, (z0 + z1) / 2, f); plate(b, p, .10, z1 - z0 + .1, .012, plain_steel, .01); plate(b, p, .03, z1 - z0, .016, inside, .005)
    for z in (z0, z1):
        for k in range(5): p = at_96(-120 + 15 * k, z, f); plate(b, p, turned(15) * R96 + .01, .10, .012, plain_steel, .001); plate(b, p, turned(15) * R96 + .01, .03, .016, inside, .001)
    saturn(b, f, -90, 5.7, 3.1)
    for a in (-30, -150): duct(b, f, GAP, 12.0, a, .45, .2, (False, True))
    for a in (20, 160): hatch_96(b, f, a, 4.2, .9, 1.3)
def tank_short_96(b, L): f = shape_of('tank_short_96'); shell_96(b, f, L, [(L, poppy)], ()); seam_96(b, f, .08)
def tank_medium_96(b, L):
    f = shape_of('tank_medium_96'); shell_96(b, f, L, [(L, lift_cream)], (L / 2,)); seam_96(b, f, L / 2); hoop_96(b, f, .02, .10, .014, plain_steel)
    for a in (-30, -150): duct(b, f, GAP, L - GAP, a, .45, .2, (False, False))
def crew_deck_96(b, L):
    f = shape_of('crew_deck_96'); shell_96(b, f, L, [(L, lift_cream)], (4.0,)); seam_96(b, f, 4.0)
    for z in (2.1, 6.9): porthole(b, f, -90, z, .62)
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

HEAVY = {'cluster_sl_96': cluster_96, 'tank_booster_96': tank_booster_96, 'tank_shoulder_96': tank_shoulder_96, 'booster_head_96': booster_head_96, 'hot_ring_96': hot_ring_96, 'engine_vac_96': engine_vac_96, 'cargo_bay_96': cargo_bay_96, 'tank_short_96': tank_short_96, 'tank_medium_96': tank_medium_96, 'crew_deck_96': crew_deck_96, 'nose_96': nose_96, 'fin_96': steer_96('fin_96', .52, 1.5), 'wing_96': steer_96('wing_96', .52, 1.9), 'nose_fin_96': steer_96('nose_fin_96', .52, 1.0)}
HEAVY_EXTRAS = [('booster_head_96 petal', petal, 0)]
