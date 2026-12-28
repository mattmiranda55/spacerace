"""The engine for every other rocket: a bell made of thin tubes with hoops round it, pipes down its side, and pumps with fat silver pipes on top. Meters, with the mouth at 0, then hung from its joint."""
tubes_ = mottle(mat('Bell tubes', '#99958D', .40, .82), '#85817A', '#ACA79D', 1.6, 8, .015, (1, 1, .4)); hoop_ = mottle(mat('Bell hoops', '#5B5852', .42, .8), '#4C4944', '#6B675F', 3, 6, .01)
silver = mottle(mat('Silver pipe', '#AEADA8', .30, .92), '#9C9B97', '#C0BEB8', 3, 8, .012); cast = mottle(mat('Cast metal', '#77746E', .46, .75), '#66635E', '#8A867F', 5, 8, .02); box_black = mat('Control box', '#202124', .5); cover_red = mat('Red cover', '#A92C1C', .42)
def bell_line(r, h, throat, n=24): return [(r * (throat + (1 - throat) * math.sin(t ** .80 * math.pi / 2) ** .90), h * (1 - t)) for t in (1 - k / n for k in range(n + 1))]
def ribbed_bell(b, r, h, throat, hoops, count):
    """count is how many tubes there are."""
    line = bell_line(r, h, throat, sides(22, 9)); f = skin_of(line); i, n = len(b.v), count * 4; deep = .013 * r
    for q, z in line:
        for k in range(n): a = 2 * math.pi * k / n; w = q + deep * (0, .8, 1, .8)[k % 4]; b.v.append((w * math.cos(a), w * math.sin(a), z))
    first = len(b.f)
    for j in range(len(line) - 1):
        for k in range(n): w = (k + 1) % n; b.face((i + j * n + k, i + j * n + w, i + (j + 1) * n + w, i + (j + 1) * n + k), tubes_, True)
    b.sure.update(range(first, len(b.f)))
    b.lathe([(q - .03 * r, z) for q, z in line[::-1]] + [(r * .97, 0)], sides(72), inside, cap=False, sure=True); b.lathe([(r * throat, h - .02 * r), (.001, h - .02 * r)], sides(32), inside, cap=False, sure=True)
    for k in range(hoops): z = h * (.12 + .80 * (k / (hoops - 1)) ** .92); w = f(z); t = .017 * r; b.lathe([(w - .004, z - t * 1.5), (w + t * 2.1, z - t), (w + t * 2.1, z + t * .5), (w - .012 * r, z + t * 1.6)], sides(84), hoop_, cap=False, sure=True, smooth=False)
    hoop(b, .035 * r, r * 1.012, .038 * r, hoop_, n=84); band(b, .07 * r, .12 * r, r, .03 * r, silver, n=84); hoop(b, h * .985, r * throat * 1.12, .055 * r, silver, n=56)
    return f
def side_pipes(b, r, h, f, ways, m, w):
    """Pipes down the outside of the bell, held by clips, that step sideways on the way."""
    for a, lo, hi, jog in ways:
        mid = (lo + hi) / 2; q = lambda a_, z, up: out(a_, f(z * h) + up * r, z * h); pipe(b, [q(a, hi, .03), q(a, hi - .02, .085), q(a, (hi + mid) / 2, .085), q(a, mid + .06, .085), q(a + jog, mid - .04, .085), q(a + jog, (lo + mid) / 2, .085), q(a + jog, lo + .02, .085), q(a + jog, lo, .02)], w * r, m, 14, 5)
        for z, t in ((hi - .1, a), (mid + .1, a), (lo + .12, a + jog)): turn_on(b, facing(q(t, z - .008, .085), q(t, z + .01, .085) - q(t, z - .01, .085)), [(w * r * 1.5, 0), (w * r * 1.5, .022 * r)], hoop_, 14, False); b.beam(q(t, z, .0), q(t, z, .085), w * r * .5, hoop_, 6)
def powerhead(b, z0, s, foot):
    """The chamber, two pumps and the pipes between them. s is its size: it's about 1.6 s tall, on a throat that is foot wide."""
    P = lambda a, r, z: out(a, r * s, z0 + z * s); L = lambda prof, m, at=(0, 0), n=48: b.lathe([(r * s, z0 + z * s) for r, z in prof], sides(n), m, (at[0] * s, at[1] * s, 0), cap=False, sure=True)
    L([(foot / s, -.03), (foot / s * .92, .06), (.17, .16), (.17, .24), (.24, .30), (.27, .40), (.27, .64), (.32, .66), (.32, .72), (.27, .74), (.27, .90), (.22, 1.02), (.12, 1.08), (.12, 1.16)], cast); hoop(b, z0 + .28 * s, .245 * s, .05 * s, silver, n=48)
    for k in range(20): a = 2 * math.pi * k / 20; b.beam((.30 * s * math.cos(a), .30 * s * math.sin(a), z0 + .635 * s), (.30 * s * math.cos(a), .30 * s * math.sin(a), z0 + .745 * s), .011 * s, silver, 6)
    # The joint it swings on.
    L([(.20, 1.16), (.20, 1.21), (.10, 1.23), (.10, 1.29)], silver); b.ball((0, 0, z0 + 1.31 * s), .115 * s, cast, sides(24), sides(12)); L([(.10, 1.36), (.24, 1.40), (.24, 1.47), (.01, 1.47)], silver)
    # Two pumps. The larger one has a red cover on its end.
    for (a, d, w, lo, hi, cap) in ((0, .60, .20, .10, .98, cover_red), (165, .53, .155, .16, .86, silver)):
        c = out(a, d, 0); at = (c.x, c.y); m = (lo + hi) / 2
        L([(w * .55, lo), (w * .9, lo + .02), (w * .95, lo + .13), (w * .68, lo + .18), (w * .68, m - .14), (w * 1.18, m - .10), (w * 1.32, m), (w * 1.18, m + .10), (w * .72, m + .14), (w * .72, hi - .20), (w * 1.05, hi - .17), (w * 1.05, hi - .04)], silver, at); L([(w * 1.0, hi - .04), (w * 1.0, hi), (w * .75, hi + .035), (.01, hi + .045)], cap, at); L([(w * .55, lo), (.01, lo)][::-1], cast, at)
        for z in (hi - .165, lo + .125): bolts(b, z0 + z * s, w * .98 * s, 14, .010 * s, .035 * s, cast, (at[0] * s, at[1] * s))
        # What the pump takes in from above: a fat pipe that bends out and up.
        t = a + 52; pipe(b, [P(a + 8, d + .02, m), P(a + 26, d + .22, m + .02), P(a + 34, d + .24, m + .22), P(a + 40, d + .10, m + .46), P(a + 48, d - .10, m + .62), P(a + 56, d - .20, 1.44)], [w * .5 * s, w * .56 * s, w * .56 * s, w * .56 * s, w * .56 * s, w * .56 * s], silver, 24, 7)
        for p, q in ((P(a + 33, d + .242, m + .17), P(a + 35, d + .235, m + .27)), (P(a + 46, d - .06, m + .585), P(a + 49, d - .12, m + .635))): flange(b, (p + q) / 2, q - p, w * .72 * s, .022 * s, cast, 10)
        # And what it sends to the chamber: round the front and in at the foot.
        pipe(b, [P(a - 8, d, m - .02), P(a - 28, d + .20, m - .06), P(a - 44, d + .16, m - .24), P(a - 58, d - .06, .16), P(a - 72, .32, .22), P(a - 76, .10, .30)], [w * .42 * s, w * .46 * s, w * .46 * s, w * .44 * s, w * .42 * s, w * .40 * s], silver, 22, 7); flange(b, (P(a - 42, d + .17, m - .21) + P(a - 46, d + .145, m - .27)) / 2, P(a - 42, d + .17, m - .21) - P(a - 46, d + .145, m - .27), w * .60 * s, .020 * s, cast, 10)
    b.ball(P(244, .56, .30), .135 * s, silver, sides(32), sides(16)); band(b, z0 + .285 * s, z0 + .315 * s, .125 * s, .02 * s, cast, tuple(P(244, .56, 0).xy)); pipe(b, [P(244, .56, .42), P(242, .55, .55), P(246, .44, .62), P(250, .26, .60)], .024 * s, silver, 12, 5); b.beam(P(244, .44, .30), P(244, .24, .34), .03 * s, cast, 8)
    # Valves and small parts bolted to the chamber, and the thin lines that tie everything together.
    for a, z, w, h, m in ((282, .44, .13, .17, cast), (300, .80, .11, .10, box_black), (258, .82, .12, .12, silver), (50, .80, .12, .11, cast), (128, .80, .13, .12, silver), (20, .42, .10, .14, box_black)):
        q = math.radians(a); p = P(a, .325, z); b.box(p, (.12 * s, w * s, h * s), m, q); turn_on(b, facing(p + Vector((0, 0, h * .5 * s)), out(a, 1, 0)), [(.040 * s, .05 * s), (.040 * s, .085 * s), (.052 * s, .09 * s), (.052 * s, .115 * s), (.02 * s, .125 * s)], silver if m != silver else cover_red, 16); turn_on(b, facing(p + Vector((0, 0, h * s)), (0, 0, 1)), [(.028 * s, -.01), (.028 * s, .03 * s), (.015 * s, .04 * s)], hoop_, 12)
    for k, (a, da, z, dz, r) in enumerate(((282, -40, .62, .22, .34), (300, 44, .92, -.30, .36), (258, -50, .95, -.12, .35), (50, 38, .92, -.45, .37), (128, 30, .93, -.2, .38), (20, -46, .57, .30, .35), (205, 48, .86, -.30, .35), (222, 60, .50, .34, .33), (310, 60, .36, .10, .40), (70, 70, .30, .06, .36))):
        pipe(b, [P(a, .27, z), P(a + da * .15, r, z + .03), P(a + da * .5, r + .04, z + dz * .4), P(a + da * .85, r, z + dz), P(a + da, .26, z + dz)], (.012 if k % 3 else .020) * s, (silver, cast, box_black)[k % 3], 10, 5)
    # The box that runs it, with cables.
    p = P(96, .47, .36); q = math.radians(96); b.box(p, (.18 * s, .40 * s, .30 * s), box_black, q)
    for k in range(4): e = P(96, .565, .42 + .0 * k) + Vector((-math.sin(q), math.cos(q), 0)) * (.045 + .10 * (k - 2)) * s; turn_on(b, facing(e, out(96, 1, 0)), [(.028 * s, 0), (.028 * s, .02 * s), (.018 * s, .03 * s)], silver if k % 2 else cover_red, 12)
    for k in range(5): pipe(b, [p + Vector((-math.sin(q), math.cos(q), 0)) * (.07 * (k - 2)) * s + Vector((0, 0, .29 * s)), P(96 + 9 * (k - 2), .46, .76 + .03 * (k % 2)), P(96 + 24 * (k - 2), .38, .84 + .03 * k), P(96 + 42 * (k - 2), .27, .80)], .011 * s, box_black if k % 2 else cast, 8, 5)
    for a, z in ((40, .58), (205, .60), (300, .62), (330, .5)): pipe(b, [P(a, .26, z), P(a + 6, .36, z + .03), P(a + 16, .38, z - .10), P(a + 22, .33, z - .26), P(a + 24, .22, z - .36)], .017 * s, cast if a % 4 else silver, 10, 5)
def ribbed_engine(b, r, h, s, throat, hoops, count, ways):
    f = ribbed_bell(b, r, h, throat, hoops, count); side_pipes(b, r, h, f, ways, silver, .021); powerhead(b, h, s, r * throat); hung(b, h + 1.47 * s)
