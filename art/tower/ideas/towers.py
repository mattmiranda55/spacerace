"""Three towers, each a function of how high it holds the booster and whether its arms are open. z = 0 is the booster's base when it stands on the pad. The tower side is +x, and the pins the arms carry point along y."""
PINS = 53.04  # The underside of the catch pins, above the booster's base.
def lattice(name, w0, w1, h, m, thick=.7):
    """One stretch of a square tower, w0 to w1 across from its middle and h tall."""
    c = library(name); low = [(w0, w0, 0), (-w0, w0, 0), (-w0, -w0, 0), (w0, -w0, 0)]; high = [(w1, w1, h), (-w1, w1, h), (-w1, -w1, h), (w1, -w1, h)]
    for k in range(4): a, b = low[k], low[(k + 1) % 4]; p, q = high[k], high[(k + 1) % 4]; beam(a, p, thick, m); beam(p, q, thick * .6, m); rod('Brace', a, q, thick * .20, m, 12); rod('Brace', b, p, thick * .20, m, 12)
    return c
def deck(w, z, m=None):
    """A walkway round a square tower with a rail."""
    for k in range(4):
        q = turned('Z', 90 * k); block('Deck', (1.5, 2 * w + 3, .25), m or mount_gray, place=q, at=(w + .75, 0, z))
        for e in (.6, 1.2): rod('Rail', (w + 1.45, -w - 1.45, z + e), (w + 1.45, w + 1.45, z + e), .05, m or mount_gray, 8, place=q)
def truss_arm(name, long, deep, tip, m):
    """An arm along -x with a flat rail on top, z = 0."""
    c = library(name); n = 7; low = lambda k: -(deep + (tip - deep) * k / n)
    for y in (-.7, .7): beam((0, y, -.45), (-long, y, -.45), .45, m)
    beam((0, 0, low(0)), (-long, 0, low(n)), .5, m); block('Catch rail', (long * .62, 1.3, .24), cream, at=(-long * .66, 0, -.12), r=.04)
    for k in range(n + 1):
        x = -long * k / n
        for y in (-.7, .7):
            rod('Arm brace', (x, y, -.45), (x, 0, low(k)), .15, m, 12)
            if k < n: rod('Arm brace', (x, y, -.45), (-long * (k + 1) / n, 0, low(k + 1)), .13, m, 12)
        rod('Arm brace', (x, -.7, -.45), (x, .7, -.45), .13, m, 12)
    return c
def slope_pad(name, sides, low, high, turn=0., steps=False, way=0.):
    """A raised pad with sloped sides, a hole for the fire and a tunnel for it to leave through, along y turned by way."""
    c = library(name); prof = [(8.2, GROUND), (low, GROUND), (low, GROUND + 1.2)]
    if steps:
        for k in range(1, 5): r = low + (high - low) * k / 4; z = GROUND + 1.2 + (-1.9 - GROUND) * k / 4; prof += [(r, prof[-1][1]), (r, z)]
    else: prof += [(high, -.7)]
    prof += [(8.2, -.7)]; o = lathe('Pad', prof, pale, sides, place=turned('Z', turn), closed=True, smooth=20)
    facing(o); cut = facing(thing('Tunnel', [turned('Z', way) @ V((x, y, z)) for z in (GROUND - 1, GROUND + 10.3) for x, y in ((-6.7, -60), (6.7, -60), (6.7, 60), (-6.7, 60))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], scorch, smooth=0)); carve(o, [cut]); lathe('Fire wall', [(8.25, -.7), (8.25, GROUND + 10.3)], scorch, 64, solid=False)
    prism('Fire wedge', [(-6.7, GROUND + .02), (6.7, GROUND + .02), (0, GROUND + 6.)], -5.6, 5.6, scorch, place=turned('Z', way + 90))
    for k in range(8): q = turned('Z', 45 * k + 22.5 - 28); prism('Clamp', [(7.2, .1), (8.1, .1), (10.4, -.7), (10.8, -.7), (10.8, .3), (8.0, 2.3), (7.2, 2.3)], -.45, .45, mount_gray, place=q)
    return c

section, foot_low, foot_high = lattice('red section', 4.5, 4.5, 8.0, poppy), lattice('red foot low', 8.2, 6.0, 10.0, poppy, .9), lattice('red foot high', 6.0, 4.5, 10.0, poppy, .8)
red_arm = truss_arm('red arm', 23.0, 5.0, 1.3, cream); octagon = slope_pad('octagon pad', 8, 25.0, 13.0, 22.5)
def gantry(name, held, open_):
    """A red lattice tower that spreads at the foot, with a crane on top and two straight arms that swing shut."""
    c = library(name); X = 23.5; copy(octagon, UP); at = lambda z: T((X, 0, z)); copy(foot_low, at(GROUND)); copy(foot_high, at(GROUND + 10))
    for k in range(12): copy(section, at(GROUND + 20 + 8 * k))
    top = GROUND + 116; block('Lift shaft', (3.0, 3.0, 110), cream, at=(X + .6, 0, GROUND + 55))
    for z in (GROUND + 20, GROUND + 44, GROUND + 68, GROUND + 92, top): c_ = [o for o in INTO.objects]; deck(4.5, z); [setattr(o, 'matrix_world', at(0) @ o.matrix_world) for o in INTO.objects if o not in c_]
    block('Crane cab', (6, 6, 4.2), cream, at=(X, 0, top + 2.2), r=.3); block('Crane cab band', (6.06, 6.06, .8), poppy, at=(X, 0, top + 3.4))
    for y in (-1.6, 1.6): beam((X + 14, y, top + 5.2), (X - 24, y, top + 5.2), .5, poppy)
    beam((X + 14, 0, top + 8.0), (X - 14, 0, top + 8.0), .4, poppy); block('Crane weight', (4, 4.4, 3.4), mount_gray, at=(X + 12, 0, top + 3.6), r=.2)
    for k in range(10):
        x = X + 14 - 3.4 * k
        for y in (-1.6, 1.6): rod('Crane brace', (x, y, top + 5.2), (max(x - 1.7, X - 14), 0, top + 8.0), .13, poppy, 10); rod('Crane brace', (max(x - 1.7, X - 14), 0, top + 8.0), (x - 3.4, y, top + 5.2), .13, poppy, 10)
    rod('Crane tie', (X - 14, 0, top + 8.0), (X - 24, 0, top + 5.2), .14, poppy, 10); z = PINS + held
    for y in (-5.9, 5.9): beam((X - 5.4, y, z + 3), (X - 5.4, y, z - 9), 1.1, mount_gray); beam((X - 5.4, y, z + 2.4), (X + 5.4, y, z + 2.4), .7, mount_gray); beam((X - 5.4, y, z - 8.4), (X + 5.4, y, z - 8.4), .7, mount_gray)
    for x in (X - 5.4, X + 5.4):
        for e in (2.4, -3., -8.4): beam((x, -5.9, z + e), (x, 5.9, z + e), .7, mount_gray)
    for s in (-1, 1): copy(red_arm, T((X - 6.0, s * 5.9, z)) @ turned('Z', -s * open_))
    return c

blade_pad = slope_pad('broad pad', 4, 33.0, 21.0, 45., way=90.); lift_arm = library('drawbridge arm')
prism('Arm', [(0, 0), (-9.0, 0), (-9.0, -1.3), (-2.0, -4.2), (0, -4.2)], -1.3, 1.3, poppy); block('Saddle', (2.6, 2.9, .5), plain_steel, at=(-9.6, 0, -.25), r=.05)
for x in (-1.15, 1.15): prism('Saddle cheek', [(-8.4, 0), (-10.9, 0), (-10.9, .7), (-10.2, 1.3), (-9.0, 1.3), (-8.4, .7)], x - .16, x + .16, plain_steel)
for x in (-7.2, -5.2, -3.2): lathe('Arm hole', [(.55, -1.32), (.55, 1.32)], scorch, 32, place=T((x + .5, 0, -.95 + (x + 5.2) * -.12)) @ turned('X', 90), solid=False); lathe('Arm hole cap', [(.55, 1.31), (.0005, 1.31)], scorch, 32, place=T((x + .5, 0, -.95 + (x + 5.2) * -.12)) @ turned('X', 90)); lathe('Arm hole cap', [(.55, 1.31), (.0005, 1.31)], scorch, 32, place=T((x + .5, 0, -.95 + (x + 5.2) * -.12)) @ turned('X', -90))
def blades(name, held, open_):
    """Two tall blades with the pad between them. The booster comes down the gap, and an arm folds out of each blade like a drawbridge."""
    c = library(name); copy(blade_pad, UP); z = PINS + held
    for s in (1, -1):
        q = turned('Z', 90 * s); bevel(prism('Blade', [(17.4, GROUND), (33, GROUND), (30.5, GROUND + 6), (23.4, 92), (22.4, 95), (17.4, 95)], -2.7, 2.7, cream, place=q), .35)
        for low, high in ((84, 87.5), (20, 22)):
            wide = lambda h: 30.5 - (h - GROUND - 6) * 7.1 / (92 - GROUND - 6); prism('Blade band', [(17.36, low), (wide(low) + .05, low), (wide(high) + .05, high), (17.36, high)], -2.75, 2.75, poppy, place=q)
        for x in (-1.5, 1.5): beam(q @ V((17.2, x, -2)), q @ V((17.2, x, 93)), .5, plain_steel)
        for k in range(16): block('Blade window', (.9, .08, 1.5), glass, place=q, at=(20.0, -2.72, 2 + 5 * k)); block('Blade window', (.9, .08, 1.5), glass, place=q, at=(20.0, 2.72, 2 + 5 * k))
        block('Carriage', (2.4, 4.6, 7.4), mount_gray, place=q, r=.2, at=(16.2, 0, z - 2.4)); copy(lift_arm, q @ T((15.2, 0, z)) @ turned('Y', open_)); rod('Blade light', q @ V((20, 0, 95)), q @ V((20, 0, 99)), .12, poppy)
    return c

round_pad = slope_pad('round pad', 160, 26.0, 13.5, 0., True)
bow = curve([(25, GROUND), (26.5, 10), (29, 42), (28, 72), (23.5, 98), (19.5, 110)], 10)
def bow_at(z): return min(bow, key=lambda p: abs(p.y - z)).x
def claw(name, s):
    """Half of a round grip, hinged near the tower."""
    c = library(name); pts = [V((0, s * 1.9, 0))] + [V((-4.4, s * 2.9, 0))] + [V((5.95 * math.cos(math.radians(a)) - 15, s * 5.95 * math.sin(math.radians(a)), 0)) for a in range(34, 171, 4)]
    sweep('Claw', pts, [(-.75, -2.2), (.75, -2.2), (.75, -.25), (-.75, -.25)], poppy, up=(0, 0, 1)); sweep('Claw rail', pts[2:], [(-.62, -.27), (.62, -.27), (.62, 0), (-.62, 0)], cream, up=(0, 0, 1)); lathe('Claw hinge', [(.0005, -2.7), (1.1, -2.7), (1.1, .4), (.0005, .4)], plain_steel, 40, place=T((0, s * 1.9, 0))); return c
claws = {s: claw(f'claw {s}', s) for s in (1, -1)}
def crescent(name, held, open_):
    """One tower bent like a bow round the rocket, with a round grip that closes in two halves."""
    c = library(name); copy(round_pad, UP); z = PINS + held
    for y in (-3.8, 3.8): sweep('Bow', [(p.x, y, p.y) for p in bow], round_rect(1.7, 3.4, .3), cream, up=(1, 0, 0))
    n = 22; hs = [GROUND + 4 + (124 - 6) * k / n for k in range(n + 1)]
    for k, h in enumerate(hs):
        rod('Rung', (bow_at(h), -3.8, h), (bow_at(h), 3.8, h), .32, poppy, 16)
        if k < n: g = hs[k + 1]; rod('Bow brace', (bow_at(h), -3.8, h), (bow_at(g), 3.8, g), .17, poppy, 12); rod('Bow brace', (bow_at(h), 3.8, h), (bow_at(g), -3.8, g), .17, poppy, 12)
    tip = bow[-1]; block('Bow cap', (4.4, 10.2, 2.6), poppy, at=(tip.x, 0, tip.y), r=.5); prism('Bow foot', [(20.5, GROUND), (33, GROUND), (29.5, GROUND + 9), (23.4, GROUND + 9)], -6.2, 6.2, pale)
    near = bow_at(z) - 1.4; bevel(prism('Bracket', [(near + 2.6, z + 3.0), (near, z + 3.0), (14.2, z + .3), (14.2, z - 2.6), (near, z - 9.5), (near + 2.6, z - 9.5)], -2.6, 2.6, mount_gray), .2)
    for s in (1, -1): copy(claws[s], T((15, 0, z)) @ T((0, s * 1.9, 0)) @ turned('Z', -s * open_) @ T((0, -s * 1.9, 0)))
    return c
