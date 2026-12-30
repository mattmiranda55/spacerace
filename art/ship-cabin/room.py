"""The hull with its windows, the main floor, the way down, the counter, the table and the lights."""
IN, OUT, HIGH, DECK, THICK = 4.42, 4.77, 7.25, 2.70, .22  # The room's radius, the wall's outside just under the ship's skin, the top of the dome, the upper deck and how thick it is.
warm_white = paint('panel', '#e6e4de', .5, grain=.12, grain_size=700, edge=.006, wear=.25); hull_edge = paint('cut wall', '#8d887e', .9, edge=0); floor_dark = paint('floor', '#565a5e', .7, grain=.3, grain_size=900); floor_mid = paint('floor ring', '#83857f', .65, grain=.3, grain_size=900)
frame_dark = paint('window frame', '#1d1f23', .5); metal = paint('rail', '#a9a59d', .32, .9); dark_metal = paint('dark metal', '#565b62', .45, .7); wood = paint('worktop', '#8f938c', .5, grain=.15, grain_size=900, edge=.004, wear=.3); poppy = paint('poppy', '#d9481f', .45); cloth_ = paint('bedding', '#b9b2a4', .9, grain=.5, grain_size=1200); shade = paint('dark cloth', '#33363b', .9)
glow = paint('strip light', '#fffaf2', glow=48.); glow_soft = paint('low light', '#fff1de', glow=22.); line_ = paint('joint', '#57534c', .9, edge=0)
def at(a, r, z=0.): return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
def on_wall(a, z, r=IN): return frame(at(a, r, z), at(a, 1))
def sector(name, r0, r1, a0, a1, z0, z1, m, round_=.0):
    """A piece of a ring, between two radii, two angles and two heights."""
    n = max(2, int(abs(a1 - a0) / 2.5)); w = n + 1; v = [at(a0 + (a1 - a0) * k / n, r, z) for r, z in ((r0, z0), (r1, z0), (r1, z1), (r0, z1)) for k in range(w)]
    f = [(j * w + k, j * w + k + 1, (j + 1) % 4 * w + k + 1, (j + 1) % 4 * w + k) for j in range(4) for k in range(n)] + [tuple(j * w for j in range(4)), tuple(j * w + n for j in (3, 2, 1, 0))]
    o = facing(thing(name, v, f, m, smooth=30))
    if round_: b = o.modifiers.new('Round', 'BEVEL'); b.width = round_; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50)
    return o
def arc(a0, a1, r, z, n=40): return [at(a0 + (a1 - a0) * k / n, r, z) for k in range(n + 1)]
def bar(name, path, w, h, m, closed=False): return sweep(name, path, round_rect(w, h, min(w, h) * .3, 3), m, closed=closed)

DOME = [tuple(p) for p in curve([(4.40, 5.22), (4.20, 5.85), (3.62, 6.50), (2.70, 6.98), (1.55, 7.20), (.0005, HIGH)], 10)]
WINDOWS, WIN, WIN_Z = [-129.375, -90, -50.625], (2.30, 1.42, .30), DECK + 1.60  # Where the three big windows are, and how wide, how tall and how round. Matt picked them on 2026-12-28. lifter.py has them too, on the outside.
HALF_WIN = math.degrees(WIN[0] / 2 / IN)
def bent(outline, a, z, r): return [at(a + math.degrees(x / IN), r, z + y) for x, y in outline]
def bent_prism(name, outline, a, z, r0, r1, m):
    """An outline wrapped round the wall, from one radius to another."""
    n = len(outline); columns = {}
    for k, (x, y) in enumerate(outline): columns.setdefault(round(x, 4), []).append(k)
    ks = [sorted(columns[x], key=lambda k: outline[k][1]) for x in sorted(columns)]; cap = [tuple(range(n))]
    # Upright strips follow the wall. One big face would cut through what's behind it.
    if len(ks) > 2 and all(len(c) > 1 for c in ks): cap = [tuple(c + d[::-1]) for c, d in zip([c if i == 0 else [c[0], c[-1]] for i, c in enumerate(ks[:-1])], [[c[0], c[-1]] for c in ks[1:-1]] + [ks[-1]])]
    return facing(thing(name, bent(outline, a, z, r0) + bent(outline, a, z, r1), cap + [tuple(k + n for k in reversed(f)) for f in cap] + [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)], m, smooth=40))
def fine(w, h, r):
    """A rounded outline with points along its long sides, so it bends with the wall."""
    p = round_rect(w, h, r, 8); out = []
    for a, b in zip(p, p[1:] + p[:1]): k = max(1, int(math.dist(a, b) / .08)); out += [(a[0] + (b[0] - a[0]) * i / k, a[1] + (b[1] - a[1]) * i / k) for i in range(k)]
    return out
def window_frame(a, size=WIN, high=WIN_Z):
    """A dark ring round a window or a door, with its bolts."""
    s = fine(*size); grow = lambda e: [(x * (1 + 2 * e / size[0]), y * (1 + 2 * e / size[1])) for x, y in s]; rings = [bent(grow(e), a, high, r) for e, r in ((-.004, IN + .06), (-.004, IN - .035), (.015, IN - .045), (.105, IN - .045), (.12, IN - .035), (.12, IN + .02))]; n = len(s)
    o = thing('Window frame', [p for ring in rings for p in ring], [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(len(rings) - 1) for k in range(n)], frame_dark, smooth=40)
    if o.data.polygons[2 * n].normal.dot(at(a, 1)) > 0: o.data.flip_normals()
    for x, y in grow(.06)[::3]: lathe('Window bolt', [(.012, 0), (.012, .006), (.0005, .008)], metal, 8, place=on_wall(a + math.degrees(x / IN), high + y, IN - .045) @ turned('X', 90))
PORT = (-90, 1.60, .50); HATCH = (-24.375, 1.02, (1.10, 1.96, .30))  # The way in: its angle, how high its middle is, and its size. lifter.py has it too.
FRAME = [(-54, -54), (-54, 54)]
def hull(cut=None):
    """cut takes a part away, so pictures can look in."""
    prof = [(IN, -.02), (IN, 5.06), (4.30, 5.10), (4.30, 5.22)] + DOME + [(.0005, 7.55), (OUT, 7.45), (OUT, -.5), (.0005, -.5), (.0005, -.32), (IN, -.32)]
    o = lathe('Hull', prof, warm_white, 192, closed=True)
    tools = lambda: [bent_prism('Window cut', fine(*WIN), a, WIN_Z, 3.9, 5.6, frame_dark) for a in WINDOWS] + [bent_prism('Door cut', fine(*HATCH[2]), *HATCH[:2], 3.9, 5.6, frame_dark)]
    carve(o, tools() + [prism('Port cut', circle(PORT[2], 48), -.3, .8, frame_dark, place=on_wall(*PORT[:2])), lathe('Way down cut', [(.56, -.6), (.56, .2)], frame_dark, 64, caps=True)])
    f = lathe('Main floor', [(.56, 0), (IN, 0), (IN, -.32), (.56, -.32)], floor_dark, 128, closed=True); g = lathe('Floor ring', [(.56, .012), (1.62, .012), (1.62, -.01), (.56, -.01)], floor_mid, 128, closed=True)
    if cut:
        for x in (o, f, g): carve(x, [block('Cut', (12, 12, 12), hull_edge, at=cut)])
    for a in WINDOWS: x = sector('Window glass', 4.66, 4.665, a - HALF_WIN - .2, a + HALF_WIN + .2, WIN_Z - WIN[1] / 2 - .01, WIN_Z + WIN[1] / 2 + .01, glass_); x.visible_shadow = False
glass_ = paint('window glass', '#ffffff', .02, edge=0); shader(glass_, 'BSDF_PRINCIPLED').inputs['Transmission Weight'].default_value = 1.; shader(glass_, 'BSDF_PRINCIPLED').inputs['IOR'].default_value = 1.03
piece('hull'); hull()
piece('hull cut side'); hull((6.9, 0, 3))
piece('hull cut low'); hull((0, 0, 8.35))
piece('hull cut high'); hull((0, 0, 11.15))

piece('window frames')
for a in WINDOWS: window_frame(a)
piece('lights')
bar('Cove light', arc(0, 360, 4.33, 5.155, 128)[:-1], .03, .05, glow, True); lathe('Cove lip', [(4.30, 5.06), (4.24, 5.06), (4.24, 5.10), (4.30, 5.10)], frame_dark, 160, closed=True)
bar('Dome light', arc(0, 360, 1.62, 7.165, 96)[:-1], .035, .03, glow, True); lathe('Dome hatch', [(.86, 7.20), (.84, 7.10), (.70, 7.08), (.62, 7.16), (.30, 7.18), (.26, 7.12), (.0005, 7.12)], metal, 96)
for a0, a1 in ((-172, -112), (-68, -8)): bar('Low light', arc(a0, a1, 3.10, DECK - THICK - .012, 30), .07, .02, glow_soft)
bar('Counter light', arc(40, 140, 4.36, 1.62, 50), .02, .03, glow_soft)

def railing(path, high, posts, closed=False, low=.5):
    bar('Rail', [p + V((0, 0, high)) for p in path], .055, .032, metal, closed); bar('Rail middle', [p + V((0, 0, high * low)) for p in path], .026, .018, metal, closed)
    for p in posts: rod('Rail post', p, p + V((0, 0, high)), .017, dark_metal, 12); lathe('Rail foot', [(.045, 0), (.045, .012), (.0005, .014)], dark_metal, 20, place=T(p))
piece('way down')
# Two halves: one gap to come in by, and one for the hatch, which stands up in it.
for a0, a1 in ((-60, 35), (145, 240)): railing(arc(a0, a1, .80, .012, 24), .95, [at(a0 + (a1 - a0) * k / 2, .80, .012) for k in range(3)])
lathe('Way down lip', [(.56, .03), (.66, .03), (.67, .012), (.56, .012), (.56, -.55), (.60, -.55)], metal, 96)
for k in (-1, 1): bar('Way down side', [V((k * .22, .40, .02)), V((k * .22, .40, -1.9))], .03, .06, dark_metal)
for k in range(7): block('Way down step', (.42, .10, .025), dark_metal, at=(0, .40, -.24 * (k + 1)), r=.006)
lathe('Shaft', [(.62, -.32), (.62, -2.2), (.0005, -2.2)], frame_dark, 64)

piece('counter')
sector('Counter top', 3.84, IN - .01, 35, 145, .88, .93, wood, .012); bar('Counter edge', arc(35, 145, 3.835, .905, 60), .02, .06, metal)
for k in range(7): a = 35 + 110 * k / 7; sector('Counter box', 3.92, IN - .02, a + .5, a + 110 / 7 - .5, .08, .86, warm_white if k % 3 else dark_metal, .015); sector('Counter handle', 3.905, 3.925, a + 5.7, a + 10, .74, .765, poppy, .004)
sector('Counter foot', 3.99, IN - .02, 35, 145, 0, .08, frame_dark)
piece('table')
sector('Table top', 2.38, 3.00, 62, 118, .72, .76, wood, .015); bar('Table edge', arc(62, 118, 2.375, .74, 40), .02, .05, metal); bar('Table edge', arc(62, 118, 3.005, .74, 40), .02, .05, metal)
for a in (70, 110): rod('Table leg', at(a, 2.69, 0), at(a, 2.69, .72), .05, dark_metal); lathe('Table foot', [(.24, 0), (.24, .02), (.05, .04)], dark_metal, 40, place=T(at(a, 2.69)))
for a, r in ((76, 1.98), (104, 1.98), (76, 3.38), (104, 3.38)): p = at(a, r); rod('Stool leg', p, p + V((0, 0, .46)), .03, dark_metal); lathe('Stool foot', [(.17, 0), (.17, .015), (.03, .03)], dark_metal, 32, place=T(p)); block('Stool seat', (.38, .30, .05), shade, place=T(p) @ turned('Z', a + 90), at=(0, 0, .48), r=.02)
