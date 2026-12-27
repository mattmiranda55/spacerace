"""The landing zones: a round concrete pad each, in a wide ring of packed gravel. scene.py runs this. Places are in meters east and north of a pad's middle.
STYLE is what is painted on them, and PADS how many there are."""
if 'STYLE' not in globals(): STYLE = 'plain'
if 'PADS' not in globals(): PADS = 2
PAD_R, APRON_R, TOP_Z = 26, 44, .17
gravel = mottle(mat('Gravel', '#9A8E76', 1), '#91856D', '#A4987F', .5, 15, .12); slab = mottle(mat('Pad concrete', '#C6C2B6', .85), '#B4B0A3', '#D3CFC4', .3, 12, .1); MADE['Pad concrete'].update(stone=(.3, 1, .7, .3))
navy = mottle(mat('Pad navy', '#1F3552', .7), '#1A2D47', '#2B4364', .35, 12, .04); chalk = mottle(mat('Pad white', '#DDD9CE', .75), '#C9C4B8', '#E8E5DC', .4, 12, .04)
poppy = mottle(mat('Pad red', '#B8401F', .7), '#A23618', '#C64E2B', .4, 12, .04); soot = mottle(mat('Pad black', '#26272A', .75), '#1D1E20', '#34363A', .4, 12, .04)

def drop(p): return -p.length_squared / 1274200  # The planet curves away.

def landing_zone(name, middle, style):
    b = Build(s, name); z0 = drop(middle)
    def at(east, north, z=0): q = middle.xy + by_compass(east, north); return Vector((q.x, q.y, z0 + z))
    def polar(turn, r, z=0): return at(r * math.sin(turn), r * math.cos(turn), z)
    def flat(points, layer, m): b.hull([at(x, y, TOP_Z + .012 * layer) for x, y in points], [tuple(range(len(points)))], m)
    def ring(r0, r1, layer, m, a0=0, a1=2 * math.pi, n=128):
        steps = max(2, round(n * (a1 - a0) / (2 * math.pi))); turns = [a0 + (a1 - a0) * k / steps for k in range(steps + 1)]
        for t0, t1 in zip(turns, turns[1:]): b.hull([polar(t0, r0, TOP_Z + .012 * layer), polar(t0, r1, TOP_Z + .012 * layer), polar(t1, r1, TOP_Z + .012 * layer), polar(t1, r0, TOP_Z + .012 * layer)], [(0, 1, 2, 3)], m)
    def disc(x, y, r, layer, m, n=96): flat([(x + r * math.cos(2 * math.pi * k / n), y + r * math.sin(2 * math.pi * k / n)) for k in range(n)], layer, m)

    # Gravel, with an edge that trucks and wind have worn uneven.
    n = 128; edge = [APRON_R + 2.2 * noise.noise(Vector((3 * math.sin(2 * math.pi * k / n), 3 * math.cos(2 * math.pi * k / n), middle.x))) + .8 * noise.noise(Vector((11 * math.sin(2 * math.pi * k / n), 11 * math.cos(2 * math.pi * k / n), middle.y))) for k in range(n)]
    for k in range(n):
        q = (k + 1) % n; t0, t1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        for (r0, h0, e0), (r1, h1, e1) in (((PAD_R - .5, .11, 0), (PAD_R + 8, .11, 0)), ((PAD_R + 8, .11, 0), (-2.5, .10, 1)), ((-2.5, .10, 1), (3.5, -.12, 1))):
            f = lambda r, e, j: r + e * edge[j]
            b.hull([polar(t0, f(r0, e0, k), h0), polar(t0, f(r1, e1, k), h1), polar(t1, f(r1, e1, q), h1), polar(t1, f(r0, e0, q), h0)], [(0, 1, 2, 3)], gravel)
    o = at(0, 0); b.lathe([(PAD_R, -1.2), (PAD_R, TOP_Z - .05), (PAD_R - .1, TOP_Z), (.01, TOP_Z)], 128, slab, o)
    for k in range(-4, 5):  # Joints between the slabs.
        half = math.sqrt(PAD_R ** 2 - (5.6 * k) ** 2) - .2
        for turned in (False, True):
            p = [(-half, 5.6 * k - .03), (half, 5.6 * k - .03), (half, 5.6 * k + .03), (-half, 5.6 * k + .03)]; flat([(y, x) for x, y in p] if turned else p, .4, dark)

    if style == 'orbit':  # The game's own mark, as big as the pad.
        ring(24.0, 25.0, 1, poppy); disc(0, 0, 23.2, 1, navy, 128); disc(0, 0, 8.6, 2, chalk); tilt = .42
        def way(k, r): a = math.radians(128 + 284 * k / 120); x, y = 19.5 * r * math.cos(a), 6.2 * r * math.sin(a); return x * math.cos(tilt) - y * math.sin(tilt), x * math.sin(tilt) + y * math.cos(tilt)
        for wide, layer, m in ((.15, 3, navy), (.065, 4, chalk)):
            for k in range(120): flat([way(k, 1 - wide), way(k, 1 + wide), way(k + 1, 1 + wide), way(k + 1, 1 - wide)], layer, m)
        x, y = 19.5 * math.cos(-.75), 6.2 * math.sin(-.75); disc(x * math.cos(tilt) - y * math.sin(tilt), x * math.sin(tilt) + y * math.cos(tilt), 1.9, 5, poppy, 48)
    elif style == 'compass':  # Its long red point shows north.
        ring(21.2, 22.0, 1, navy)
        for k in range(72): a = 2 * math.pi * k / 72; ring(22.0, 24.2 if k % 6 == 0 else 22.9, 1, navy, a - (.012 if k % 6 == 0 else .006), a + (.012 if k % 6 == 0 else .006))
        def point(turn, long, wide, layer, left, right):
            tip, side = (long * math.sin(turn), long * math.cos(turn)), lambda e: (wide * math.sin(turn + e), wide * math.cos(turn + e)); flat([(0, 0), side(-math.pi / 4), tip], layer, left); flat([(0, 0), tip, side(math.pi / 4)], layer, right)
        for k in range(4): point(math.pi / 4 + k * math.pi / 2, 13.5, 5.0, 1, navy, chalk)
        for k in range(4): point(k * math.pi / 2, 20.2, 6.0, 2, poppy if k == 0 else navy, chalk)
        disc(0, 0, 3.6, 3, navy); disc(0, 0, 3.0, 4, chalk)
    elif style == 'lighthouse':  # The spiral of the lighthouse next door, laid flat.
        blades, steps = 8, 24
        for k in range(2 * blades):
            m = soot if k % 2 else chalk
            for j in range(steps):
                r0, r1 = 11.2 + 13.4 * j / steps, 11.2 + 13.4 * (j + 1) / steps; twist = lambda r: 1.25 * (r - 11.2) / 13.4; a = 2 * math.pi * k / (2 * blades); w = 2 * math.pi / (2 * blades)
                cut = [a + w * i / 4 for i in range(5)]
                for a0, a1 in zip(cut, cut[1:]): b.hull([polar(a0 + twist(r0), r0, TOP_Z + .012), polar(a0 + twist(r1), r1, TOP_Z + .012), polar(a1 + twist(r1), r1, TOP_Z + .012), polar(a1 + twist(r0), r0, TOP_Z + .012)], [(0, 1, 2, 3)], m)
        ring(9.6, 11.2, 1, poppy); disc(0, 0, 2.4, 1, poppy)

    for k in range(24):
        if k % 6: q = polar(2 * math.pi * k / 24, PAD_R + .7, .1); b.lathe([(.2, 0), (.2, .22), (.13, .26)], 16, orange, q); b.ball((q.x, q.y, q.z + .32), .13, warm, 12, 6)
    for k in range(4):  # Water cannons for fires, and flood lamps behind them.
        a = math.pi / 4 + k * math.pi / 2; q = polar(a, 34, .1); face = math.atan2(*(o - q).yx); b.box(q, (2.4, 1.7, .35), conc, face); b.box((q.x, q.y, q.z + .35), (1.5, 1.0, .7), orange, face)
        aim = (o - q).normalized(); neck = q + Vector((0, 0, 1.05)); b.beam(neck, neck + Vector((0, 0, .45)), .16, metal, 12); b.beam(neck + Vector((0, 0, .45)) - aim * .4, neck + aim * 1.5 + Vector((0, 0, 1.1)), .13, metal, 12, .09)
        q = polar(a + .16, 40, 0); b.lathe([(.6, 0), (.6, .4), (.45, .5)], 20, conc, q); b.beam(q + Vector((0, 0, .4)), q + Vector((0, 0, 9.4)), .16, paint, 10, .1); aim = (o - q).normalized(); across = Vector((-aim.y, aim.x, 0))
        b.beam(q - across * 1.3 + Vector((0, 0, 9.4)), q + across * 1.3 + Vector((0, 0, 9.4)), .08, paint, 8)
        for e in (-1.0, 0, 1.0): m = q + across * e + Vector((0, 0, 9.55)); b.box(m, (.3, .75, .5), paint, math.atan2(aim.y, aim.x)); b.box(m + aim * .17 + Vector((0, 0, .06)), (.03, .62, .38), warm, math.atan2(aim.y, aim.x))
    return b

G = landing_zone('Landing pad', LANDING[0], STYLE)
start, end = RIM - 1, LANDING[0].length - APRON_R + 2; mid = LANDING[0].normalized() * (start + end) / 2; G.box((mid.x, mid.y, -.9), (end - start, 4.2, .99), road, math.atan2(LY, LX)); G.done()
if PADS > 1:
    G = landing_zone('Landing pad 2', LANDING[1], STYLE); a, z = LANDING[0].lerp(LANDING[1], .5), drop(LANDING[1])
    long = (LANDING[1] - LANDING[0]).length - 2 * APRON_R + 6; G.box((a.x, a.y, z - .9), (long, 5, .98), gravel, math.atan2(LY, LX)); G.done()
