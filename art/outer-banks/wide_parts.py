"""The 4.6 m parts, light enough for the game. Their look was settled in art/rockets/mid. parts.py runs this."""
W, NR = SIZES['tank_long_46']['diameter'] / 2, SIZES['jaws_46']['shell']['jaws']['diameter'] / 2  # The body and the jaws nose, from the middle out.
rocket_white = worn(mottle(mat('Rocket white', '#E6E5E0', .42), '#DDDCD6', '#ECEBE6', 1.1, 8, .02, (1, 1, .25)), .14); band_white = worn(mottle(mat('Band white', '#CFCFCA', .45), '#C8C8C3', '#D6D6D1', 1.4, 8, .02), .16)
composite = worn(mottle(mat('Composite', '#17181B', .46), '#141518', '#1D1E22', 2, 8, .02), .1); titanium = worn(mottle(mat('Titanium', '#8F8B85', .42, .85), '#7F7B75', '#9D9993', 3, 8, .02), .25); heat = mottle(mat('Heat plate', '#4B4D50', .6, .2), '#424447', '#55575A', 5, 8, .03)
navy = mat('Navy letters', '#1A2747', .5); chalk = mat('Chalk letters', '#DCDBD5', .5); red_line = mat('Red line', '#C23A1C', .45); jaw_red = mat('Jaw lining', '#6E1712', .62); flag_red = mat('Flag red', '#A8203A', .5); flag_blue = mat('Flag blue', '#22305C', .5)
turned = math.radians
RACEWAYS = (turned(-146), turned(34))

def hoop(b, z, tall, lift, m, r=W): b.lathe([(r - .01, z), (r + lift, z + .006), (r + lift, z + tall - .006), (r - .01, z + tall)], 96, m, cap=False, sure=True)
def words(b, text, a, z, tall, m, r=W, lift=.014, at=None, step=.12):
    """Painted words cut into narrow strips, so they bend round a wide skin without sinking into it."""
    import bmesh
    c = bpy.data.curves.new('Letters', 'FONT'); c.body, c.font, c.size, c.resolution_u, c.align_x, c.align_y = text, FONT, tall / .7, 2, 'CENTER', 'CENTER'
    o = bpy.data.objects.new('Letters', c); me = o.to_mesh(); bm = bmesh.new(); bm.from_mesh(me); wide = max(abs(v.co.x) for v in bm.verts)
    for k in range(-int(wide / step), int(wide / step) + 1): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(k * step, 0, 0), plane_no=(1, 0, 0), dist=1e-5)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5); bm.verts.index_update(); bm.normal_update(); p = at or on(a, z, r); i, first = len(b.v), len(b.f); b.v += [p(v.co.x, v.co.y, lift) for v in bm.verts]
    for f in bm.faces: q = [v.index for v in f.verts]; b.face(tuple(i + k for k in (q if f.normal.z > 0 else reversed(q))), m)
    b.sure.update(range(first, len(b.f))); bm.free(); o.to_mesh_clear(); bpy.data.objects.remove(o); bpy.data.curves.remove(c)
def patch(b, p, x0, x1, y0, y1, lift, m):
    n = max(1, math.ceil((x1 - x0) / .16)); i, first = len(b.v), len(b.f)
    for k in range(n + 1): x = x0 + (x1 - x0) * k / n; b.v += [p(x, y0, lift), p(x, y1, lift)]
    for k in range(n): b.face((i + 2 * k, i + 2 * k + 2, i + 2 * k + 3, i + 2 * k + 1), m)
    b.sure.update(range(first, len(b.f)))
def flag(b, a, z, tall, r=W, at=None):
    """Thirteen stripes and fifty stars."""
    p = at or on(a, z, r); wide = tall * 1.9; left, low = -wide / 2, -tall / 2
    for k in range(13): patch(b, p, left, -left, low + tall * k / 13, low + tall * (k + 1) / 13, .012, rocket_white if k % 2 else flag_red)
    patch(b, p, left, left + wide * .4, low + tall * 6 / 13, -low, .016, flag_blue)
    for row in range(9):
        for k in range(6 - row % 2):
            x = left + wide * .4 * (2 * k + 1 + row % 2) / 12; y = low + tall * (1 - 7 / 13 * (row + 1) / 10); i = len(b.v); b.v += [p(x + e * math.cos(t), y + e * math.sin(t), .020) for e, t in ((tall * (.0308 if j % 2 == 0 else .0123), math.radians(90 + 36 * j)) for j in range(10))]; b.face(tuple(range(i, i + 10)), rocket_white); b.sure.add(len(b.f) - 1)
def raceway(b, z0, z1):
    """The covered channels that carry cables and pipes past the tanks."""
    outline = [(-.12, -.02), (-.12, .055), (-.085, .085), (.085, .085), (.12, .055), (.12, -.02)]; n = max(1, round((z1 - z0) / 1.45))
    for a in RACEWAYS:
        p = on(a, 0, W); b.hull([p(x, z, up) for z in (z0, z1) for x, up in outline], [(k, k + 1, k + 7, k + 6) for k in range(5)] + [tuple(range(6)), tuple(range(6, 12))], rocket_white)
        for k in range(n): z = z0 + (z1 - z0) * (k + .5) / n; b.hull([p(x, z + y, up) for up in (-.02, .10) for x, y in ((-.17, -.03), (.17, -.03), (.17, .03), (-.17, .03))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], band_white)
def bolts(b, z, n, lift, r=W, m=metal):
    for k in range(n): stud(b, on(2 * math.pi * k / n, z, r), 0, 0, .022, lift, m, 5)

def cluster_46(b, L):
    base = 1.78; b.lathe([(.001, base), (2.06, base), (2.16, base + .05), (2.28, base + .24), (W, base + .34), (W, base + .41)], 96, heat, cap=False, sure=True)
    skin(b, [(base + .40, base + .54, .03, titanium), (base + .54, L - .20, 0, composite), (L - .20, L - GAP, .02, composite)], (L - .20,), W); bolts(b, L - .1, 48, .034)
    for k in range(8):
        a = turned(45 * k + 22.5); plate(b, on(a, base + 1.52, W), .92, 1.62, .008, inside, .1); plate(b, on(a, base + 1.52, W), .87, 1.57, .020, composite, .08); b.beam((.62 * math.cos(a), .62 * math.sin(a), base - .03), (2.02 * math.cos(a), 2.02 * math.sin(a), base - .03), .055, titanium, 4)
        for x in (-1, 1):
            for j in range(5): stud(b, on(a, base + 1.52, W), x * .39, -.7 + .35 * j, .018, .03, metal, 5)
    for k in range(4): a = turned(45 + 90 * k); q = W + .05; b.box((q * math.cos(a), q * math.sin(a), base + .43), (.22, .5, .4), titanium, a); stud(b, on(a, base + .63, W + .16), 0, 0, .12, .02, inside, 14)
    for i in range(9):
        a = 2 * math.pi * (i - 1) / 8; d = 0 if i == 0 else 2 * W * .33; x, y = d * math.cos(a), d * math.sin(a); nozzle(b, x, y, .55, 1.42, 22, 3, .33); b.lathe([(.19, 1.36), (.26, 1.44), (.20, 1.52), (.42, 1.64), (.46, base + .01)], 24, metal, (x, y, 0), cap=False)
        for t in (.6, 2.8): b.beam((x + .19 * math.cos(t), y + .19 * math.sin(t), 1.30), (x + .36 * math.cos(t), y + .36 * math.sin(t), base), .04, metal, 6)
def tank_46(b, L):
    skin(b, [(GAP, .36, .012, band_white), (.36, L - .42, 0, rocket_white), (L - .42, L - GAP, .016, band_white)], (.36, L - .42), W)
    for z in (.10, L - .10): bolts(b, z, 48, .028)
    each = (L - .78) / round((L - .78) / 2.95)
    for k in range(1, round((L - .78) / each)): weld(b, .36 + each * k, rocket_white, W)
    raceway(b, GAP, L - GAP)
    for a, z in ((-58, .28), (62, .62), (150, .45)): p = on(turned(a), L * z, W); stud(b, p, 0, 0, .29, .016, band_white, 24); [stud(b, p, .24 * math.cos(t), .24 * math.sin(t), .015, .026, metal, 5) for t in (k * math.pi / 4 for k in range(8))]
    if L > 20:
        for k, letter in enumerate('SPACE RACE'):
            if letter != ' ': words(b, letter, -math.pi / 2, L - 3.9 - 1.95 * k, 1.75, navy)
        for a in (-22, 158): flag(b, turned(a), L - 2.6, 1.05)
    elif L > 10: words(b, '01', -math.pi / 2, L - 1.5, .95, navy)
    else: words(b, 'SPACE RACE', -math.pi / 2, L * .5, .62, navy); flag(b, turned(-20), L * .68, .95); flag(b, turned(160), L * .68, .95)

def interstage(b, top, r):
    """A black sleeve that a stage's engine hangs in, with the lid of the tank below at its foot."""
    b.lathe([(W + .02, GAP), (W + .02, .17), (r, .18), (r, top - .22), (r + .018, top - .21), (r + .018, top - .02), (r, top), (W - .085, top), (W - .10, top - .02), (W - .10, .12)], 96, composite, cap=False, sure=True, grime=grimy(.18)); b.lathe([(.001, GAP), (W + .02, GAP)], 96, inside, cap=False, sure=True)
    b.lathe([(W - .09, .10), (1.9, .45), (1.2, .76), (.5, .88), (.001, .90)][::-1], 64, metal, cap=False); bolts(b, .09, 60, .034)
    for k in range(4): a = math.pi * k / 2 + .8; b.beam(*[((W - .34) * math.cos(a), (W - .34) * math.sin(a), z) for z in (.3, min(top - .4, 4.4))], .07, metal, 12)
def decoupler_46(b, L):
    top, r = L + 5.18, W + .03; interstage(b, top, r)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; plate(b, on(a, (top - .04) / 2 + .02, r), .07, top - .5, .012, composite, .02)
        for x in (-1, 1):
            for j in range(12): stud(b, on(a, .4 + .48 * j, r), x * .022, 0, .012, .02, metal, 5)
    bolts(b, top - .115, 60, .03, r)
def jaws_46(b, L):
    interstage(b, L, W)
def jaws_collar(b, L):
    """The part of the nose that doesn't move: a black sleeve that widens round the upper stage, up to the hinges."""
    j = SIZES['jaws_46']['shell']['jaws']; lo, hi, top = j['flareBottom'], j['flareTop'], j['hinge']; wall = .11
    b.lathe([(W, GAP), (W, lo), (W + .08, lo + .32), (NR - .10, hi - .2), (NR, hi + .16), (NR, top - .24), (NR + .012, top - .23), (NR + .012, top - .06), (NR, top - .05), (NR, top - .02), (NR - .02, top), (NR - wall, top), (NR - wall, hi + .2), (W + .06, lo + .48), (W - .10, lo + .06), (W - .10, GAP)], 96, lambda k, ring: titanium if ring == 6 else composite, cap=False, sure=True)
    bolts(b, .12, 60, .014); bolts(b, top - .145, 60, .028, NR)
    for z in (GAP, .23): hoop(b, z, .2 if z < .1 else .03, .018, composite)
    b.lathe([(NR + .004, top - 2.63), (NR + .006, top - 2.60), (NR + .004, top - 2.57)], 96, red_line, cap=False, sure=True)
    for a in (-90, 90): words(b, 'SPACE RACE', turned(a), top - 2.03, .78, chalk, NR)
    for a in (-38, 142): flag(b, turned(a), top - 3.95, .85, NR)
    for k in range(12): plate(b, on(turned(30 * k + 15), hi + .45, NR), .16, .3, .012, inside, .04)
    for x in (-1, 1):
        for y in (-.79, -.45, -.17, .17, .45, .79): b.box((x * (NR + .04), y, top - .2), (.2, .17, .3), titanium)
        b.beam((x * (NR + .06), -.95, top), (x * (NR + .06), .95, top), .055, metal, 14)
def jaw(b, L):
    """One half of the nose, with its hinge in the middle of the model."""
    tall = L - SIZES['jaws_46']['shell']['jaws']['hinge'] - GAP; shoulder = tall - SIZES['jaws_46']['shell']['noseLength']; wall, back = .11, NR + .06
    def wide(z): return NR if z <= shoulder else NR * max(0, 1 - ((z - shoulder) / (tall - shoulder)) ** 1.9) ** .70
    out = [0, .18, .22] + [shoulder * k / 6 for k in range(1, 7)] + [shoulder + (tall - shoulder) * (1 - (1 - k / 18) ** 2) for k in range(1, 19)]; n = 40; i, first = len(b.v), len(b.f)
    b.v += [(wide(z) * math.cos(a) - back, wide(z) * math.sin(a), z) for z in out for a in (math.pi * (k / n - .5) for k in range(n + 1))]
    for j in range(len(out) - 1):
        for k in range(n): b.face((i + j * (n + 1) + k, i + j * (n + 1) + k + 1, i + (j + 1) * (n + 1) + k + 1, i + (j + 1) * (n + 1) + k), composite, True)
    # The lining is red squares between black lines.
    edges = lambda count, line: sorted(k / count + s * line for k in range(count + 1) for s in (-1, 1) if 0 < k < count or s * (1 if k == 0 else -1) > 0); round_ = [0] + edges(8, .003) + [1]; high = [0] + edges(16, .0022) + [1]; i2, m = len(b.v), len(round_); reach = tall - wall * 1.4
    inner = lambda z: max(wide(z * tall / reach) - wall * (1 if z < shoulder else (max(wide(z * tall / reach), .01) / NR) ** .3), .01)
    b.v += [(inner(z * reach) * math.cos(math.pi * (a - .5)) - back, inner(z * reach) * math.sin(math.pi * (a - .5)), z * reach) for z in high for a in round_]
    for j in range(len(high) - 1):
        for k in range(m - 1): b.face((i2 + j * m + k, i2 + (j + 1) * m + k, i2 + (j + 1) * m + k + 1, i2 + j * m + k + 1), jaw_red if j % 2 and k % 2 else inside, True)
    sill = [k for k in range(n + 1)]; q = len(b.v); b.v += [((NR - wall) * math.cos(math.pi * (k / n - .5)) - back, (NR - wall) * math.sin(math.pi * (k / n - .5)), 0) for k in sill]
    for k in range(n): b.face((i + k + 1, i + k, q + k, q + k + 1), composite)
    for y in (-1, 1):
        q = len(b.v); rows = [z for z in out if z < tall - .05]
        for z in rows: r = wide(z); b.v += [(x - back, y * s, z) for x, s in ((0, max(r - wall - .02, .01)), (.05, max(r - wall - .02, .01)), (.05, r + .015), (0, r + .015))]
        for j in range(len(rows) - 1):
            for k in range(4): f = (q + 4 * j + k, q + 4 * j + (k + 1) % 4, q + 4 * j + 4 + (k + 1) % 4, q + 4 * j + 4 + k); b.face(f if y < 0 else f[::-1], titanium)
        b.sure.update(range(len(b.f) - 4 * (len(rows) - 1), len(b.f)))
        for z in [.55 + .92 * k for k in range(13)]: b.box((.075 - back, y * (wide(z) + .012), z - .1), (.13, .05, .2), titanium)
    b.sure.update(range(first, len(b.f)))
    for y in (-.62, 0, .62): b.box((-.02, y, -.12), (.2, .12, .8), titanium)
    for y in (-1, 1): b.box((-.06 - wall - .12, y * .62, 1.3), (.1, .22, 2.4), titanium)
    for z in (3., 6.):
        for k in range(24): a, c = (math.pi * ((k + e) / 24 - .5) * .98 for e in (0, 1)); r = NR - wall - .04; b.beam((r * math.cos(a) - back, r * math.sin(a), z), (r * math.cos(c) - back, r * math.sin(c), z), .045, metal, 4)

def engine_vac_46(b, L):
    """A wide bell under a short section that starts high enough to clear the collar round it."""
    neck, foot = 4.1, 5.2; nozzle(b, 0, 0, 1.62, neck, 64, 5, .15); b.lathe([(.26, neck - .05), (.34, neck + .05), (.34, neck + .5), (.22, neck + .7), (.22, foot)], 32, metal, cap=False)
    b.lathe([(.001, foot - .22), (1.2, foot - .2), (1.8, foot - .1), (W - .02, foot)], 96, metal, cap=False, sure=True); skin(b, [(foot, foot + .14, .012, titanium), (foot + .14, foot + .66, 0, composite), (foot + .66, L - .3, 0, rocket_white), (L - .3, L - GAP, .012, band_white)], (foot + .66, L - .3), W); bolts(b, L - .12, 48, .026)
    b.box((.62, .06, neck + .05), (.34, .4, .8), metal); b.lathe([(.18, neck - .15), (.24, neck - .05), (.24, neck + .45), (.18, neck + .55)], 20, metal, (-.6, -.24, 0))
    for p, q, w in (((.62, .1, neck + .8), (.62, .1, foot), .09), ((-.6, -.24, neck + .5), (-.6, -.24, foot), .08), ((-.6, -.24, neck - .1), (-.24, -.1, neck - .28), .06), ((.66, .2, neck + .1), (.86, .26, neck - .9), .08)): b.beam(p, q, w, metal, 12)
    for a in (100, 190, 280): a = turned(a); head, end = (1.3 * math.cos(a), 1.3 * math.sin(a), foot - .1), (.52 * math.cos(a), .52 * math.sin(a), neck - .5); mid = Vector(head).lerp(Vector(end), .6); b.beam(head, mid, .055, titanium, 10); b.beam(mid, end, .035, metal, 8)
    for k in range(4): a = turned(90 * k + 32); b.ball((1.62 * math.cos(a), 1.62 * math.sin(a), foot - .38), .3, black, 20, 10)
    for a in (-20, 160): stud(b, on(turned(a), foot + 1.0, W), 0, 0, .1, .05, metal, 16)
def guidance_46(b, L):
    skin(b, [(GAP, .14, .012, band_white), (.14, L - .14, 0, composite), (L - .14, L - GAP, .012, band_white)], (L - .14,), W)
    for k in range(8): plate(b, on(turned(45 * k), L / 2, W), .8, .5, .016, rocket_white if k % 2 else titanium, .05)
    for k in range(4): p = on(turned(45 + 90 * k), L / 2, W); stud(b, p, .2, 0, .07, .06, black, 14); b.beam(p(-.2, -.15, 0), p(-.2, .2, .07), .012, metal, 6)
    for z in (.07, L - .07): bolts(b, z, 48, .024)
def release_ring_46(b, L):
    r = 2.17; b.lathe([(.001, GAP), (r, GAP), (r, .1), (r - .05, .11), (r - .05, L - .11), (r, L - .1), (r, L - GAP), (.001, L - GAP)], 96, lambda k, ring: foil if ring == 3 else metal, cap=False, sure=True)
    for k in range(12): plate(b, on(turned(30 * k + 10), L / 2, r - .05), .16, .16, .06, black, .03)
def satellite_stack_46(b, L):
    """Five rings of flat satellites round a column. Each ring sits half a satellite round from the one below."""
    seat = .28; each = (L - seat - .06) / 5; b.lathe([(.001, GAP), (2.16, GAP), (2.16, .06), (1.2, seat - .04), (1.05, seat - .04), (1.05, L - .05), (1.0, L - GAP), (.001, L - GAP)], 64, lambda k, ring: foil if ring == 2 else metal, cap=False, sure=True)
    for level in range(5):
        z = seat + each * level
        for k in range(14):
            a = 2 * math.pi * (k + .5 * (level % 2)) / 14; at = lambda r, x=0: (r * math.cos(a) - x * math.sin(a), r * math.sin(a) + x * math.cos(a))
            b.box((*at(1.98), z + .03), (.2, .8, each - .08), foil, a); b.box((*at(2.1), z + .07), (.05, .74, each - .16), panel, a); b.box((*at(1.84), z + .06), (.07, .7, each - .14), metal, a)
            for h in (.3, .7): b.box((*at(2.13), z + each * h), (.02, .76, .03), metal, a)
            for h in (.12, .85): b.box((*at(1.42), z + each * h), (.8, .06, .06), metal, a)

def thrusters_46(b, L):
    out = -SIZES['thrusters_46']['diameter'] / 2; b.hull([(x * w, y, z) for y, w, lo, hi in ((-out + .06, .31, 0, L), (out + .06, .27, .05, L - .05)) for x, z in ((-1, lo), (1, lo), (1, hi), (-1, hi))], [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], composite)
    for x, z, d in ((-.27, .53, (-1, -.35, 0)), (.27, .53, (1, -.35, 0)), (-.27, .21, (-1, -.35, 0)), (.27, .21, (1, -.35, 0)), (0, .35, (0, -1, 0))): p = Vector((x, 0 if x else out + .08, z)); b.beam(p, p + Vector(d).normalized() * .13, .045, metal, 14, .08)
def grid_fin_46(b, L):
    edge = [(.34, .34), (.86, .78), (.86, L - .22), (.70, L), (-.70, L), (-.86, L - .22), (-.86, .78), (-.34, .34)]; lattice(b, edge, .27, .22, .056, .016, 1.4, titanium, titanium)
    b.hull([(x, y, z) for y in (-.09, .09) for x, z in ((-.16, -.05), (.16, -.05), (.33, .36), (-.33, .36))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], titanium); b.beam((-.34, 0, 0), (.34, 0, 0), .105, titanium, 18)
    for x in (-1, 1): b.box((x * .4, .09, -.21), (.11, .3, .42), composite)

HINGE_46 = SIZES['folding_leg_46']['leg']['hinge']
AXIS = W + SIZES['folding_leg_46']['diameter'] / 2 - HINGE_46['in']  # How far out the leg's hinge is.
def on_leg(x, z, lift): a = x / W; return ((W + lift) * math.sin(a), AXIS - (W + lift) * math.cos(a), z)
def folding_leg_46(b, L):
    """A curved panel that covers the engine section's side, with two feet at its hinge and a strut's cover down the middle."""
    long = L / .985; n, rows = 12, 26; ts = [1 - (1 - k / rows) ** 1.25 for k in range(rows + 1)]; wide = lambda t: 1.62 - 1.24 * max(0, t - .06) / .94 if t < .955 else .44 * math.sqrt(max(0, 1 - ((t - .955) / .045) ** 2)); low = lambda u, t: long * t + 1.35 * (1 - u * u) * (1 - t) ** 6
    i, w = len(b.v), n + 1; b.v += [on_leg((2 * k / n - 1) * wide(t), low(2 * k / n - 1, t), lift) for lift in (.085, .02) for t in ts for k in range(w)]; far = w * (rows + 1); first = len(b.f)
    for j in range(rows):
        for k in range(n): b.face((i + j * w + k, i + j * w + k + 1, i + (j + 1) * w + k + 1, i + (j + 1) * w + k), composite, True); b.face((i + far + j * w + k, i + far + (j + 1) * w + k, i + far + (j + 1) * w + k + 1, i + far + j * w + k + 1), composite, True)
    rim = list(range(w)) + [j * w + n for j in range(1, rows + 1)] + [rows * w + k for k in range(n - 1, -1, -1)] + [j * w for j in range(rows - 1, 0, -1)]
    for a, c in zip(rim, rim[1:] + rim[:1]): b.face((i + a, i + far + a, i + far + c, i + c), composite)
    b.sure.update(range(first, len(b.f)))
    for k in (-1, 1):
        way = [on_leg(k * (wide(t) - .02), low(1, t), .085) for t in [j / 9 * .955 for j in range(10)]]
        for p, q in zip(way, way[1:]): b.beam(p, q, .095, composite, 10)
        x, y, _ = way[0]; b.beam((x - .17, y, 0), (x + .17, y, 0), .17, titanium, 20)
        for j in range(12): stud(b, lambda x_, y_, up, z=long * (.20 + .05 * j): on_leg(k * .56, z, .085 + up), 0, 0, .02, .014, metal, 5)
    cuts = ((.15, .30, .0), (.19, .47, .36), (.30, .47, .44), (.80, .40, .42), (.90, .37, .34), (.955, .22, .02)); pts = []
    for t, wide_, tall in cuts: pts += [on_leg(x, long * t, up) for x, up in ((-wide_, .03), (-wide_, .03 + tall * .62), (-wide_ * .74, .07 + tall), (wide_ * .74, .07 + tall), (wide_, .03 + tall * .62), (wide_, .03))]
    b.hull(pts, [(j * 6 + k, j * 6 + k + 1, j * 6 + k + 7, j * 6 + k + 6) for j in range(5) for k in range(5)] + [tuple(range(6)), tuple(range(30, 36))], composite)
def foot_46(b, L): t = HINGE_46['footHeight'] / 2; b.lathe([(.26, -t), (.30, -t + .04), (.30, t - .08), (.20, t)], 32, titanium)
def strut_46(b, L):
    """Four tubes one inside the other, a meter long in all. The game stretches it."""
    for z0, z1, r, m in ((0, .3, .20, titanium), (.29, .53, .165, metal), (.52, .77, .13, metal), (.76, 1, .095, metal)): b.lathe([(r, z0), (r, z1)], 24, m)
    for z, r in ((.3, .225), (.53, .19), (.77, .155)): b.lathe([(r, z - .008), (r, z + .004)], 24, titanium)

WIDE = {'cluster_sl_46': cluster_46, 'engine_vac_46': engine_vac_46, 'decoupler_46': decoupler_46, 'jaws_46': jaws_46, 'release_ring_46': release_ring_46, 'guidance_46': guidance_46, 'thrusters_46': thrusters_46, 'grid_fin_46': grid_fin_46, 'folding_leg_46': folding_leg_46, 'satellite_stack_46': satellite_stack_46}
WIDE.update({k: tank_46 for k in SIZES if k.startswith('tank') and k.endswith('_46')})
WIDE_EXTRAS = [('jaws_46 shell', jaws_collar, 0), ('jaws_46 jaw', jaw, SIZES['jaws_46']['shell']['length']), ('folding_leg_46 foot', foot_46, 0), ('folding_leg_46 strut', strut_46, 1)]
