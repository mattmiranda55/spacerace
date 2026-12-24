"""What the rockets share: paint, places on a round wall, engine bells and split noses. R, how wide the rocket is from its middle, comes from build.py. Up is z, and each stage's joint is at its own z of 0."""
paint_white = paint('rocket white', '#e6e5e0', .42, edge=0, grain=.06, grain_size=120, wear=.12); shade_white = paint('band white', '#d3d3ce', .45, edge=.004, wear=.2)
composite = paint('composite black', '#17181b', .48, edge=0, grain=.08, grain_size=200, wear=.2); leg_black = paint('leg black', '#1b1c1f', .5, edge=.008, grain=.08, grain_size=160, wear=.25)
heat_gray = paint('heat plate', '#4b4d50', .6, .2, edge=.004, grain=.2, grain_size=40, wear=.4); titanium = paint('titanium', '#8f8b85', .42, .85, edge=.003, wear=.3)
engine_metal = paint('engine metal', '#a3a5a6', .40, .6, edge=0, grain=.05, grain_size=30, wear=.2); engine_inside = paint('engine inside', '#55534f', .5, .5, edge=0); niobium = paint('thin nozzle', '#5d5a5c', .34, .9, edge=0)
letter = paint('letters', '#1a2747', .5, edge=0); seam = paint('seam', '#a9aaa8', .6, edge=0); dark_seam = paint('dark seam', '#050506', .7, edge=0); boot = paint('boot', '#55534f', .8, edge=0, grain=.6, grain_size=50); copv = paint('gas bottle', '#1d1e22', .25, coat=.8, edge=0)

def round_wall(r):
    """Places on an upright cylinder. y points out."""
    return lambda turn, z: frame((r * math.cos(math.radians(turn)), r * math.sin(math.radians(turn)), z), (math.cos(math.radians(turn)), math.sin(math.radians(turn)), 0))
body = round_wall(R)
LAID = Matrix.Rotation(-math.pi / 2, 4, 'X')  # Lays a lathe on a wall, facing out.
def studs(places, r=.022):
    """Bolt heads on walls, in one mesh."""
    v, f = [], []
    for q in places:
        n = len(v)
        for e, h in ((r, 0), (r, r * .5), (r * .7, r * .75)): v += [q @ V((e * math.cos(math.pi * k / 3), h, e * math.sin(math.pi * k / 3))) for k in range(6)]
        f += [(n + j * 6 + k, n + j * 6 + (k + 1) % 6, n + (j + 1) * 6 + (k + 1) % 6, n + (j + 1) * 6 + k) for j in range(2) for k in range(6)] + [tuple(range(n + 12, n + 18))]
    return facing(thing('Studs', v, f, alu, smooth=0))
def band(z, tall, m, lift=.012, r=R, name='Band'): lathe(name, [(r - .01, z), (r + lift, z + .004), (r + lift, z + tall - .004), (r - .01, z + tall)], m, 192)
def weld(z, r=R, m=None): lathe('Weld', [(r + .0005, z - .010), (r + .0025, z), (r + .0005, z + .010)], m or seam, 192)
def slab_on(turn, z, w, h, out_, m, on=body, r=.02):
    """A thin plate on a wall."""
    prism('Plate', round_rect(w, h, r), -.02, out_, m, place=on(turn, z))
def raceway(turn, z0, z1, on=body, w=.24, bumps=()):
    """The covered channel that carries cables and pipes past the tanks."""
    sweep('Raceway', [on(turn, z) @ V((0, 0, 0)) for z in (z0, z1)], [(-w / 2, -.03), (-w / 2, .055), (-w * .36, .085), (w * .36, .085), (w / 2, .055), (w / 2, -.03)], paint_white, up=on(turn, 0).col[1].xyz)
    n = int((z1 - z0) / .75)
    for k in range(n + 1): block('Raceway strap', (w + .10, .10, .055), shade_white, place=on(turn, z0 + (z1 - z0) * k / n), at=(0, .045, 0))
    for z in (z0, z1): lathe('Raceway end', [(.0005, .13), (w * .35, .115), (w * .58, .06), (w * .66, -.02)], shade_white, 40, place=on(turn, z) @ LAID @ Matrix.Diagonal((1, 1.6, 1, 1)))
    for z in bumps: lathe('Raceway cover', [(.0005, .17), (w * .4, .15), (w * .62, .08), (w * .72, -.02)], shade_white, 40, place=on(turn, z) @ LAID @ Matrix.Diagonal((1, 1.8, 1, 1)))
def stacked(text, turn, top, size, step, on=body, m=None):
    """Letters one under another, as down the side of a rocket."""
    for k, ch in enumerate(text):
        if ch != ' ': words(ch, turn, top - k * step, size, m or letter, on, cut=R * .035)
carbon_black = paint('nose black', '#141518', .34, edge=0, grain=.05, grain_size=220, coat=.25, wear=.12); chalk = paint('chalk letters', '#dcdbd5', .5, edge=0)

def bell_of(name, prof, thick, place=UP, m=None):
    """prof runs from the throat to the mouth, on the outside."""
    r, z = prof[-1]; lathe(name, prof + [(r + thick, z - thick * .3), (r + thick, z - thick * 2.2), (r - thick, z - thick * 2.2)], m or engine_metal, 96, place=place)
    lathe(name + ' inside', [(max(q - thick, .01), y) for q, y in prof] + [(r - thick, z - thick * 2.2)], engine_inside, 96, place=place); lathe(name + ' throat', [(prof[0][0], prof[0][1]), (.0005, prof[0][1] + .02)], dark_seam, 48, place=place)
def ring_pipe(z, r, thick, m, place=UP): sweep('Ring pipe', [(r * math.cos(2 * math.pi * k / 72), r * math.sin(2 * math.pi * k / 72), z) for k in range(72)], circle(thick, 14), m, closed=True, place=place)

def half_shell(name, nose, zs, thick, shoulder, m, lining):
    """Half of a split nose, around +x, with its split in the plane x = 0. nose(z) is how wide it is, zs are the heights to build it from, and shoulder is where it starts to narrow."""
    na, r0, tall = 72, nose(0), zs[-1]; w = na + 1; outer, inner, uv, run, last = [], [], [], 0., None
    for z in zs:
        r = nose(z); q = r - thick if z <= shoulder else max(r - thick * (r / r0) ** .3 if r > thick * 2.7 else r * .65, 0); h = z if z < shoulder else shoulder + (z - shoulder) * (tall - thick * 1.4 - shoulder) / (tall - shoulder); run += math.dist((q, h), last) if last else 0; last = (q, h)
        for i in range(w): a = math.radians(-90 + 180 * i / na); outer.append((r * math.cos(a), r * math.sin(a), z)); inner.append((q * math.cos(a), q * math.sin(a), h)); uv.append((math.pi * i / na * (r0 - thick), run))
    grid = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(len(zs) - 1) for i in range(na)]; facing(thing(name, outer, grid, m)); facing(thing(name + ' lining', inner, grid, lining, uv=uv))
    rim = [j * w for j in range(len(zs) - 1, -1, -1)] + list(range(1, w)) + [j * w + na for j in range(1, len(zs))]; n = len(rim); facing(thing(name + ' rim', [outer[i] for i in rim] + [inner[i] for i in rim], [(k, k + 1, n + k + 1, n + k) for k in range(n - 1)], m, smooth=30))

PAINT = .002  # How far the mark floats off the skin.
def emblem(turn, z, size, m, gap, on=body):
    """Our own mark: a planet with a ring round it, and a ship ahead on the ring. gap is the paint that parts the ring from the planet."""
    def spot(x, y, lift): return on(turn + math.degrees(x / R), z + y) @ V((0, lift, 0))
    def disc(x, y, r, lift, m): thing('Emblem', [spot(x + r * q * math.cos(2 * math.pi * k / 48), y + r * q * math.sin(2 * math.pi * k / 48), lift) for q in (1, .75, .5, .25) for k in range(48)] + [spot(x, y, lift)], [(j * 48 + k, j * 48 + (k + 1) % 48, (j + 1) * 48 + (k + 1) % 48, (j + 1) * 48 + k) for j in range(3) for k in range(48)] + [(144 + k, 144 + (k + 1) % 48, 192) for k in range(48)], m).visible_shadow = False
    def arc(wide, lift, m):
        way = [math.radians(128 + 284 * k / 90) for k in range(91)]; v = []  # The ring passes behind the planet at the top, so it's left open there.
        for e in way:
            for r in (1 - wide, 1 + wide): x, y = size * .60 * r * math.cos(e), size * .19 * r * math.sin(e); v.append(spot(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), lift))
        thing('Emblem', v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(90)], m).visible_shadow = False
    disc(0, 0, size * .32, PAINT, m); arc(.17, PAINT * 1.4, gap); arc(.075, PAINT * 1.8, m); x, y = size * .60 * math.cos(-.75), size * .19 * math.sin(-.75); disc(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), size * .062, PAINT * 2.2, m)

def inside(edge_, middle, p, d):
    """The stretch of a line from p along d that lies within an outline, as two distances, or None. middle is any point within it."""
    lo, hi = -99., 99.; cy, cz = middle
    for (ay, az), (by, bz) in zip(edge_, edge_[1:] + edge_[:1]):
        ny, nz = bz - az, ay - by; side = -1 if ny * (cy - ay) + nz * (cz - az) > 0 else 1; ny *= side; nz *= side; over = ny * (p[0] - ay) + nz * (p[1] - az); rate = ny * d[0] + nz * d[1]
        if abs(rate) < 1e-9:
            if over > 0: return None
        elif rate > 0: hi = min(hi, -over / rate)
        else: lo = max(lo, -over / rate)
    return (lo, hi) if hi - lo > .02 else None
