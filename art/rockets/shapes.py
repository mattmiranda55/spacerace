"""Turned shapes: skins that widen and narrow, painted in stretches, and what sits on them."""
poppy = paint('poppy red', '#b8321f', .42, edge=0, grain=.05, grain_size=120, wear=.12); cream = paint('cream white', '#e9e5d8', .42, edge=0, grain=.05, grain_size=120, wear=.12); belly = paint('belly black', '#1a1b1e', .55, edge=0); glass = paint('dark glass', '#0c1420', .08, coat=1., edge=0)
def smooth_line(pts, n=10): return [(p.x, p.y) for p in curve(pts, n)]
def wide_at(prof):
    """How wide a turned shape is at a height, from its outline."""
    def f(z):
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            if z0 <= z <= z1: return r0 + (r1 - r0) * (z - z0) / max(z1 - z0, 1e-6)
        raise ValueError(f'{z} is off the shape')
    return f
def wall_of(prof):
    """Places on a turned shape. y points out, leaning with it."""
    f = wide_at(prof); low, high = prof[0][1], prof[-1][1]
    def on(turn, z): a, r = math.radians(turn), f(z); u, d = min(z + .05, high), max(z - .05, low); return frame((r * math.cos(a), r * math.sin(a), z), (math.cos(a), math.sin(a), (f(d) - f(u)) / (u - d)))
    return on
def lifted(on): return lambda turn, z: on(turn, z) @ T((0, .03, 0))
def painted(name, prof, cuts):
    """A turned shape in stretches of paint. cuts are (height where it ends, paint), from the bottom up."""
    f = wide_at(prof); low = prof[0][1]
    for high, m in cuts:
        part = [(f(low), low)] + [p for p in prof if low < p[1] < high] + [(f(high), high)]
        if m in (bare, plain_steel): plates(name, part, m)
        else: lathe(name, part, m, 192, solid=False)
        low = high
def portholes(on, z, turns, r=.42):
    for a in turns: q = on(a, z) @ LAID; lathe('Porthole', [(r * 1.4, -.05), (r * 1.4, .05), (r, .09), (r, .02), (.0005, .02)], [plain_steel], 40, place=q); lathe('Glass', [(r, .04), (.0005, .06)], glass, 32, place=q)
def bevel(o, w=.10): b = o.modifiers.new('Edge', 'BEVEL'); b.width = w; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(40)

def lined(prof, *heights):
    """The same outline with points added at some heights, for skins with an opening."""
    f = wide_at(prof); return sorted(set([(round(r, 5), round(z, 5)) for r, z in prof] + [(round(f(z), 5), z) for z in heights]), key=lambda p: (p[1], -p[0]))
def hoop(f, z, tall, lift, m, place=None): lathe('Hoop', [(f(z) - .02, z), (f(z) + lift, z + .02), (f(z + tall) + lift, z + tall - .02), (f(z + tall) - .02, z + tall)], m, 160, place=place, solid=False)
def joint(on, f, z, count, place=None, a0=0., a1=360.):
    """Where two rings of the skin meet: a thin strap with a row of rivets above and below."""
    hoop(f, z - .05, .10, .014, seam, place); q = place or UP; studs([q @ on(a0 + (a1 - a0) * k / count, z + e) for e in (-.17, .17) for k in range(count)], .030)
def channel(turn, z0, z1, on, w=.55, h=.24, m=None):
    """A covered channel for cables and pipes that follows the skin."""
    n = max(2, int((z1 - z0) / 2)); trace([(turn, z0 + (z1 - z0) * k / n) for k in range(n + 1)], 'Channel', [(-w / 2, -.04), (-w / 2, h * .6), (-w * .32, h), (w * .32, h), (w / 2, h * .6), (w / 2, -.04)], m or cream, on)
    for k in range(int((z1 - z0) / 1.6) + 1): block('Channel strap', (w + .16, .10, .09), plain_steel, place=on(turn, z0 + 1.6 * k), at=(0, h * .32, 0))
    for z in (z0, z1): lathe('Channel end', [(.0005, h * 1.25), (w * .4, h * 1.1), (w * .62, h * .5), (w * .70, -.04)], plain_steel, 36, place=on(turn, z) @ LAID @ Matrix.Diagonal((1, 1.6, 1, 1)))
def hatch(turn, z, w, h, on, m=None, r=.10):
    """An access panel with screws round it."""
    q = on(turn, z); prism('Hatch', round_rect(w, h, r), -.05, .03, m or cream, place=q); prism('Hatch gap', round_rect(w + .07, h + .07, r), -.05, .008, dark_seam, place=q)
    xs = [(-w / 2 + .08 + (w - .16) * k / 5, e * (h / 2 - .08)) for k in range(6) for e in (-1, 1)] + [(e * (w / 2 - .08), -h / 2 + .08 + (h - .16) * k / 5) for k in range(1, 5) for e in (-1, 1)]; studs([q @ T((x, .03, y)) for x, y in xs], .022)
