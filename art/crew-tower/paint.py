"""Paint for the walkway, and the shapes that its hall and its round room share."""
cream = paint('cream', '#e9dfc8', .36, edge=.004, wear=.22); poppy = paint('poppy', '#c23a1c', .42, edge=.004, wear=.25); orange = paint('orange', '#d4501c', .45, edge=.003)
panel_white = paint('panel white', '#dedfe0', .38, grain=.08, grain_size=700, wear=.22); frame_black = paint('window black', '#101113', .42, edge=.004, wear=.1); mat_black = paint('floor rubber', '#1b1c1e', .72, edge=.002, grain=.4, grain_size=500, wear=.3)
cushion = paint('cushion', '#24272c', .7, edge=.01, grain=.5, grain_size=900); brass = paint('brass', '#b58a46', .28, 1., edge=.002); chrome = paint('chrome', '#c9ccd0', .16, 1., edge=.002); joint = paint('joint', '#77777a', .7, edge=0)
glow_white = paint('light strip', '#fff4e2', glow=3.4); glow_soft = paint('light disc', '#fff3df', glow=4.); dial_white = paint('dial', '#f2ead8', .4, glow=0, edge=0); navy = paint('navy', '#1a2747', .5, edge=0); lit_amber = paint('lit amber', '#ffb347', glow=5.)
pane = bpy.data.materials['Cabin window glass']

def dotted(name, color, dark_, step=.022, r=.0062):
    """Sheet metal full of small holes, by its UV map in meters."""
    m = gridded(name, color, dark_, ((step, step, 0.),), .5, .1, dot=r); return m
holes = dotted('ceiling holes', '#c6c8ca', '#26282b'); grille = dotted('wall grille', '#cfd0d1', '#1c1d1f', .013, .0042)

def oval(w, h, r, n=12): return [(p.x, p.y) for p in rounded([(-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0)], r, n)]
def run(name, section, xs, m, closed=False, smooth=40, uv=False):
    """Pulls an outline of (y, z) along x."""
    n = len(section); round_ = [0.]
    for a, b in zip(section, section[1:]): round_.append(round_[-1] + math.dist(a, b))
    v = [(x, y, z) for x in xs for y, z in section]; f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(xs) - 1) for k in range(n if closed else n - 1)]
    return thing(name, v, f, m, smooth=smooth, uv=[(x, q) for x in xs for q in round_] if uv else None)
def pipe_shell(name, outer, inner, x0, x1, m):
    """A hollow shape with a wall between two outlines of (y, z) that have as many points."""
    n = len(outer); v = [(x, y, z) for x in (x0, x1) for ring_ in (outer, inner) for y, z in ring_]; f = []
    for k in range(n): j = (k + 1) % n; f += [(k, j, 2 * n + j, 2 * n + k), (n + k, 3 * n + k, 3 * n + j, n + j), (k, n + k, n + j, j), (2 * n + k, 2 * n + j, 3 * n + j, 3 * n + k)]
    o = thing(name, v, f, m, smooth=0); facing(o); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(40)); return o
def across(name, outline, x0, x1, m):
    """An outline of (y, z) pushed along x."""
    return prism(name, [(-y, z) for y, z in outline], x0, x1, m, place=turned('Z', -90) @ Matrix.Diagonal((1, 1, 1, 1)))
def loft(name, rings, m, closed=True, smooth=40):
    n = len(rings[0]); return thing(name, [p for ring_ in rings for p in ring_], [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(rings) - 1) for k in range(n if closed else n - 1)], m, smooth=smooth)
def arch(outline):
    """The part of a doorway's outline above the floor, from one foot over the top to the other."""
    w = max(y for y, z in outline); low_ = [p for p in outline if p[1] > 0]; top = max(z for y, z in outline) / 2; rise = sorted((p for p in low_ if p[0] > 0), key=lambda p: (p[1], -p[0])); foot = next((y for y, z in rise), w) if rise[0][1] < top else w
    return [(foot, 0.)] + rise + [(-y, z) for y, z in reversed(rise)] + [(-foot, 0.)]
cut_ = carve
def carve(o, tools):
    """Cuts also in a library, which has to be in the scene while that happens."""
    own = scene().collection; out_of = INTO.name not in own.children
    if out_of: own.children.link(INTO); scene().view_layers[0].update()
    cut_(o, tools)
    if out_of: own.children.unlink(INTO)
def shifted(outline, x, z): return [(a + x, b + z) for a, b in outline]
def arc(name, prof, a0, a1, m, middle, smooth=40, ends=True):
    """Pulls an outline of (radius, z) round a middle, between two angles from +x."""
    n = len(prof); c = max(2, math.ceil(abs(a1 - a0) / 2.5)); v = []
    for i in range(c + 1): a = math.radians(a0 + (a1 - a0) * i / c); v += [(middle + r * math.cos(a), r * math.sin(a), z) for r, z in prof]
    f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(c) for k in range(n)] + ([tuple(range(n)), tuple(c * n + k for k in reversed(range(n)))] if ends else [])
    o = thing(name, v, f, m, smooth=0); facing(o); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(smooth)); return o
def mark_on(place, size, m, gap):
    """Our planet. place is a flat spot whose x is right, z is up and y points at whoever looks, or a function of (right, up, lift) for a wall that bends."""
    spot = place if callable(place) else lambda x, y, lift: place @ V((x, lift, y))
    def disc(x, y, r, lift, m): thing('Mark', [spot(x + r * q * math.cos(2 * math.pi * k / 48), y + r * q * math.sin(2 * math.pi * k / 48), lift) for q in (1, .8, .6, .4, .2) for k in range(48)], [(j * 48 + k, j * 48 + (k + 1) % 48, (j + 1) * 48 + (k + 1) % 48, (j + 1) * 48 + k) for j in range(4) for k in range(48)] + [tuple(range(192, 240))], m, smooth=0)
    def ring_(wide, lift, m):
        v = []
        for k in range(91):
            e = math.radians(128 + 284 * k / 90)
            for r in (1 - wide, 1 + wide): x, y = size * .60 * r * math.cos(e), size * .19 * r * math.sin(e); v.append(spot(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), lift))
        thing('Mark', v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(90)], m, smooth=0)
    disc(0, 0, size * .32, .001, m); ring_(.17, .0015, gap); ring_(.075, .002, m); x, y = size * .60 * math.cos(-.75), size * .19 * math.sin(-.75); disc(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), size * .062, .0025, orange)
