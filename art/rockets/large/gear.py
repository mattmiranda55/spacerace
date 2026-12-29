"""The large rocket's gear: fins, brakes that open like petals, catch points, engine rings, and the ship's cargo bay."""
scorched = paint('scorched shield', '#4a4540', .62, .45, edge=0, mottle='#6d5a48', grain_size=1.6, wear=.3)
def fire(count, r, z, scale):
    """A ring of booster engines, each through a boot in the base plate."""
    for k in range(count):
        q = turned('Z', 360 / count * k) @ T((r, 0, z)); copy(engine, q @ Matrix.Scale(scale, 4) @ turned('Z', 47 * k)); lathe('Boot', [(.66, .10), (.68, -.06), (.56, -.20), (.44, -.27), (.34, -.30)], boot, 48, place=q @ Matrix.Scale(scale, 4))
def steer_fin(name, f, reach, top, shoulder, low, flap=1.5):
    """A fin at angle 0. f is how wide the body is at a height. It stands out to reach, starts at top, is full width from shoulder down, and its lower edge is a rudder."""
    c = library(name); cut = low + flap; bevel(prism('Fin', [(f(top) - .15, top), (reach, shoulder), (reach, cut), (f(cut) - .15, cut)], -.26, .26, poppy), .13); bevel(prism('Rudder', [(f(cut) + .35, cut - .09), (reach - .02, cut - .09), (reach - .10, low), (f(low) + .35, low)], -.20, .20, poppy), .12)
    sweep('Fin edge', [(f(top) + .02, 0, top), (reach, 0, shoulder), (reach, 0, cut + .05)], round_rect(.60, .34, .14), plain_steel, up=(0, 1, 0)); bevel(prism('Fin root', [(f(top + .8) - .1, top + .8), (f(top) + .42, top - .5), (f(low) + .42, low + .2), (f(low) - .1, low)], -.52, .52, cream), .18)
    for e in (.18, .5, .82): x = f(cut) + .35 + (reach - f(cut) - .35) * e; rod('Rudder hinge', (x - .28, 0, cut - .05), (x + .28, 0, cut - .05), .24, plain_steel, 24)
    for side in (-1, 1):
        for z in [cut + .9 + 1.7 * k for k in range(int((shoulder - cut) / 1.7))]: x0, x1 = f(z) + .6, reach - .5; heads([(x0 + (x1 - x0) * k / 14, 0) for k in range(15)], T((0, side * .26, z)) @ turned('X', -90 * side), .028)
    return c
def leaf(name, f, half, z0, z1):
    """A brake panel at angle 0, lying flat on the body, with its hinge along the bottom."""
    c = library(name); n = 16; v = []
    for lift in (.05, .22):
        for z in (z0, (z0 + z1) / 2, z1): v += [V(((f(z) + lift) * math.cos(a), (f(z) + lift) * math.sin(a), z)) for a in [math.radians(-half + 2 * half * k / n) for k in range(n + 1)]]
    w = n + 1; f_ = [(o + j * w + k, o + j * w + k + 1, o + (j + 1) * w + k + 1, o + (j + 1) * w + k) for o in (0, 3 * w) for j in range(2) for k in range(n)]; rim = list(range(w)) + [w + n, 2 * w + n] + list(range(3 * w - 2, 2 * w - 1, -1)) + [w]
    f_ += [(rim[k], rim[(k + 1) % len(rim)], rim[(k + 1) % len(rim)] + 3 * w, rim[k] + 3 * w) for k in range(len(rim))]; o = facing(thing('Brake', v, f_, [cream, plain_steel], of=[1] * (2 * n) + [0] * (2 * n) + [1] * len(rim))); bevel(o, .04)
    for z in (z0 + .5, (z0 + z1) / 2, z1 - .5): sweep('Brake rib', [((f(z) - .06) * math.cos(a), (f(z) - .06) * math.sin(a), z) for a in [math.radians(-half * .9 + 1.8 * half * k / 12) for k in range(13)]], round_rect(.16, .20, .03), plain_steel)
    for e in (-.8, 0, .8): a = math.radians(half * e); sweep('Brake rib', [((f(z) - .06) * math.cos(a), (f(z) - .06) * math.sin(a), z) for z in (z0 + .3, z1 - .3)], round_rect(.16, .20, .03), plain_steel, up=(math.cos(a), math.sin(a), 0))
    return c
def brakes(panel_, f, half, z0, z1, places, open_):
    """Brake panels on a body, opened by open_ degrees, with the bay each one folds into and the ram that pushes it."""
    on = wall_of([(f(z0 - .5), z0 - .5), (f(z1 + .5), z1 + .5)]); h = V((f(z0) + .1, 0, z0)); swing = T(h) @ turned('Y', open_) @ T(-h); mid_ = (z0 + z1) / 2
    for q in places:
        copy(panel_, q @ swing); own = lambda turn, z: q @ on(turn, z); patch('Brake bay', -half * 1.03, half * 1.03, z0 - .06, z1 + .06, dark_steel, .012, own, step=.5)
        for e in (.25, .5, .75): trace([(half * k / 8, z0 + (z1 - z0) * e) for k in range(-8, 9)], 'Bay rib', round_rect(.12, .08, .02), plain_steel, own)
        for e in (-.6, 0, .6): p = own(half * e, z0); block('Brake hinge', (.55, .30, .34), plain_steel, place=p, r=.05, at=(0, .08, 0))
        if open_: tip = swing @ V((f(mid_) - .1, 0, mid_ + .3)); foot = V((f(z0 + .9) - .05, 0, z0 + .7)); knee = foot.lerp(tip, .55); rod('Ram', q @ foot, q @ knee, .17, plain_steel, 24); rod('Ram', q @ knee, q @ tip, .10, alu, 20); block('Ram foot', (.5, .4, .5), dark_steel, place=q @ T(foot), r=.05)
def catch_pin(place):
    """A thick pin that points along x. The tower's arms close under these."""
    q = place @ turned('Y', 90); lathe('Catch pin', [(.62, -.5), (.62, .30), (.46, .42), (.46, 1.45), (.70, 1.52), (.70, 1.78), (.60, 1.86), (.0005, 1.86)], plain_steel, 48, place=q); lathe('Catch pin mark', [(.55, 1.865), (.30, 1.875), (.0005, 1.875)], poppy, 40, place=q)
    for y in (-.45, .45): prism('Catch pin web', [(-.4, .5), (.55, .5), (.1, -1.9), (-.4, -1.9)], y - .06, y + .06, plain_steel, place=place)
def hot_ring(r, z0, z1, count=32, skip=2):
    """An open lattice between booster and ship. The ship lights its engines before it lets go, and the fire leaves between the beams. A shield under it turns the fire outward."""
    low, high = z0 + .28, z1 - .30; m = r - .15
    lathe('Ring foot', [(r + .02, z0 - .04), (r + .02, low), (r - .32, low), (r - .32, z0 - .04)], plain_steel, 160); lathe('Ring head', [(r + .01, high), (r + .01, z1), (r - .30, z1), (r - .30, high)], plain_steel, 160)
    for k in range(count):
        for way in (-1, 1):
            turns = [math.radians(360 / count * (k + way * skip * j / 6)) for j in range(7)]; mid = turns[3]
            sweep('Lattice beam', [(m * math.cos(t), m * math.sin(t), low - .04 + (high - low + .08) * j / 6) for j, t in enumerate(turns)], round_rect(.17, .20, .03), plain_steel, up=(math.cos(mid), math.sin(mid), 0))
        q = turned('Z', 360 / count * k)
        for z, s in ((low, 1), (high, -1)): prism('Lattice foot', [(-.30, 0), (.30, 0), (.17, s * .34), (-.17, s * .34)], -.03, .03, plain_steel, place=q @ T((r - .03, 0, z)) @ turned('Z', -90)); heads([(-.16, 0), (.16, 0)], q @ T((r + .015, 0, z - s * .14)) @ turned('Z', 90) @ turned('X', 90), .035)
    shield = [(r - .30, z0 + .02), (r - .9, z0 + .10), (r - 1.9, z0 + .42), (r - 3.0, z0 + 1.02), (r - 3.9, z0 + 1.72), (.35, z0 + 2.15), (.0005, z0 + 2.2)]; lathe('Blast shield', smooth_line(shield, 6), scorched, 128)
    for k in range(count // 2): a = 2 * math.pi * k / (count // 2); sweep('Shield seam', [((x + .01) * math.cos(a), (x + .01) * math.sin(a), z + .015) for x, z in smooth_line(shield[:5], 4)], round_rect(.09, .04, .01), dark_steel, up=(0, 0, 1))
def tail(r, deep, count, at, scale):
    """The ship's underside: a deep skirt with ribs inside, and its engines."""
    plates('Tail wall', [(r - .14, .05), (r - .14, deep + .4)], bay_wall); ribs('Tail ribs', 84, .15, deep, .10, -.10, dark_steel, r - .14); lathe('Tail edge', [(r + .01, .12), (r + .01, 0), (r - .20, 0), (r - .20, .12)], plain_steel, 160); lathe('Tail dome', [(r - .14, deep + .35), (r * .8, deep + .12), (r * .5, deep), (.0005, deep)], dark_steel, 128)
    for z in (1.0, 2.1): lathe('Tail hoop', [(r - .15, z - .05), (r - .30, z - .04), (r - .30, z + .04), (r - .15, z + .05)], dark_steel, 128)
    for k in range(count): copy(space_engine, turned('Z', 360 / count * k + 45) @ T((at, 0, deep)) @ Matrix.Scale(scale, 4))
def jet_gap(a, z): return (a - 7.5, a + 7.5, z - .5, z + .5)
def window_gap(a, z, h): return (a - 15, a + 15, z - h / 2 - .03, z + h / 2 + .03)
def door_gap(a, z, h): return (a - 7.5, a + 7.5, z - h / 2 - .03, z + h / 2 + .03)
def crew_window(f, a, z, w, h, r, inner, door=False):
    """A big window that follows the hull, in a riveted frame. With door it's the frame alone. The skin needs a window_gap there. w is measured on the crew section's inside wall, at the radius inner."""
    def edge(e):
        p = round_rect(w + 2 * e, h + 2 * e, r + e, 8); out = []
        for c, d in zip(p, p[1:] + p[:1]): k = max(1, int(math.dist(c, d) / .08)) if math.dist(c, d) > .3 else 1; out += [(c[0] + (d[0] - c[0]) * i / k, c[1] + (d[1] - c[1]) * i / k) for i in range(k)]
        return out
    def at(x, y, lift): t = math.radians(a) + x / inner; q = f(z + y) + lift; return V((q * math.cos(t), q * math.sin(t), z + y))
    base = edge(0); grow = lambda e: [(x * (1 + 2 * e / w), y * (1 + 2 * e / h)) for x, y in base]; n = len(base)
    rings = [[at(x, y, lift) for x, y in grow(e)] for e, lift in ((0, -.16), (0, .025), (.02, .035), (.18, .035), (.21, -.01))]
    o = thing('Window frame', [p for q in rings for p in q], [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(4) for k in range(n)], dark_steel, smooth=40)
    if o.data.polygons[2 * n].normal.dot(at(0, 0, 0) - V((0, 0, z))) < 0: o.data.flip_normals()
    for x, y in grow(.10)[::2]: lathe('Window rivet', [(.022, 0), (.020, .010), (.0005, .014)], plain_steel, 8, place=frame(at(x, y, .035), at(x, y, 0) - V((0, 0, z + y))) @ LAID)
    if door: return at
    m = 40; cols = [(w + .1) * (k / m - .5) for k in range(m + 1)]; thing('Window glass', [at(x, y, -.13) for x in cols for y in (-h / 2 - .05, h / 2 + .05)], [(2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1) for k in range(m)], glass, smooth=60)
def crew_door(name, f, a, z, w, h, r, inner):
    """The door that shuts the crew's way in from outside, flush with the skin."""
    c = library(name); p = round_rect(w - .02, h - .02, r, 8); on = wall_of([(f(z - h), z - h), (f(z + h), z + h)]); t = lambda x: a + math.degrees(x / inner)
    n = 16; xs = [(w - .02) * (k / n - .5) for k in range(n + 1)]
    def tall(x): e = max(0, abs(x) - ((w - .02) / 2 - r)); return (h - .02) / 2 - r + math.sqrt(max(0, r * r - e * e))
    v = [V((q * math.cos(math.radians(t(x))), q * math.sin(math.radians(t(x))), z + s_ * tall(x))) for x in xs for s_ in (-1, 1) for q in (f(z) - .04,)]; facing(thing('Crew door', v, [(2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1) for k in range(n)], cream, smooth=60))
    q = on(a, z); lathe('Crew door port', [(.21, -.05), (.21, .0), (.15, .0), (.15, -.05)], dark_steel, 48, place=q @ T((0, 0, .5)) @ LAID); lathe('Crew door glass', [(.15, -.03), (.0005, -.03)], glass, 48, place=q @ T((0, 0, .5)) @ LAID); block('Crew door handle', (.34, .05, .07), poppy, place=q, at=(0, -.02, -.05), r=.02); return c
def thrusters(f, on, spots):
    """Clusters of small steering jets, sunk into the skin so nothing sticks out. The skin needs a jet_gap at each spot."""
    deep = .44
    for a, z in spots:
        a0, a1, z0, z1 = jet_gap(a, z); turns = [a0 + 1.875 * k for k in range(9)]
        def at(turn, z, e): r = f(z) - e; return V((r * math.cos(math.radians(turn)), r * math.sin(math.radians(turn)), z))
        edge = [(t, z0) for t in turns] + [(a1, z)] + [(t, z1) for t in reversed(turns)] + [(a0, z)]; n = len(edge)
        facing(thing('Thruster bay', [at(t, h, 0) for t, h in edge] + [at(t, h, deep) for t, h in edge], [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)] + [tuple(range(n, 2 * n))], plain_steel, smooth=20))
        in_ = math.degrees(.047 / f(z)); b0, b1 = a0 + in_, a1 - in_  # The rim stays inside the opening.
        for h in (z0 + .047, z1 - .047): sweep('Thruster rim', [at(b0 + (b1 - b0) * k / 8, h, .04) for k in range(9)], round_rect(.09, .05, .01), dark_steel)
        for t in (b0, b1): sweep('Thruster rim', [at(t, h, .04) for h in (z0 + .01, z, z1 - .01)], round_rect(.09, .05, .01), dark_steel, up=(math.cos(math.radians(t)), math.sin(math.radians(t)), 0))
        for x in (-.32, .32):
            for y in (-.24, .24): nozzle(on(a, z) @ T((x, -.37, y)) @ LAID, .16)
def cargo_door(name, line, a0, a1, z0, z1, swing_):
    """The door cut from the ship's skin, and a function that places it on a ship, opened by 0 to 1."""
    f = wide_at(line); on = wall_of(line); zs = [z0 + .03 + (z1 - z0 - .06) * k / 8 for k in range(9)]; round_ = [a0 + (a1 - a0) * k / 40 for k in range(41)]; c = library(name)
    def at(a, z, e): r = f(z) + e; return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
    plates('Door', [(f(z), z) for z in zs], cream, a0, a1); plates('Door inside', [(f(z) - .14, z) for z in zs], bay_wall, a0, a1)
    for a in (a0, a1): sweep('Door edge', [at(a, z, -.07) for z in zs], round_rect(.12, .15, .02), plain_steel, up=(math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
    for z in (zs[0], zs[-1]): sweep('Door edge', [at(a, z, -.07) for a in round_], round_rect(.15, .12, .02), plain_steel)
    for e in (.2, .4, .6, .8): z = z0 + (z1 - z0) * e; sweep('Door rib', [at(a, z, -.20) for a in round_[2:-2]], round_rect(.14, .11, .02), dark_steel)
    h = at(a1, z0, 0); h.z = 0
    def place(where, open_): copy(c, where @ T(h) @ turned('Z', swing_ * open_) @ T(-h))
    return c, place
def cargo_bay(name, line, a0, a1, z0, z1, roof, spots):
    """The room behind the door, with satellites stacked in it. spots are where the stacks stand."""
    f = wide_at(line); c = library(name); floor = z0 - .15; zs = sorted({floor, z0, z1, roof} | {floor + (roof - floor) * k / 8 for k in range(9)}); wall_ = [(f(z) - .16, z) for z in zs]; plates('Bay wall', wall_, bay_wall, gap=(a0, a1, z0, z1))
    lathe('Bay floor', [(f(floor) - .16, floor), (.0005, floor)], dark_steel, 128); lathe('Bay roof', [(f(roof) - .16, roof), (.0005, roof)], dark_steel, 128); lamp = paint('bay lamp', '#fff1dc', glow=9.)
    def at(a, z, e): r = f(z) + e; return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
    for a in (a0, a1): up_ = (math.cos(math.radians(a)), math.sin(math.radians(a)), 0); sweep('Door frame', [at(a, z, -.10) for z in (z0, (z0 + z1) / 2, z1)], round_rect(.18, .18, .03), plain_steel, up=up_)
    for a in (a0 - 7, a1 + 7): sweep('Bay lamp', [at(a, z, -.34) for z in (z0 + .5, z1 - .5)], round_rect(.08, .05, .02), lamp, up=(math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
    for z in (z0, z1): sweep('Door frame', [at(a0 + (a1 - a0) * k / 40, z, -.10) for k in range(41)], round_rect(.18, .18, .03), plain_steel)
    count = int((z1 - floor - 1.2) / .222)
    for x, y in spots:
        block('Pallet', (2.62, 1.74, .14), alu, r=.02, at=(x, y, floor + .18))
        for k in range(count): copy(bpy.data.collections['Satellite plate packed'], T((x, y, floor + .42 + .222 * k)))
        for i in (-.56, .56):
            for j in (-.955, .955): rod('Tension rod', (x + i, y + j, floor + .1), (x + i, y + j, floor + .47 + .222 * count), .024, red, 14)
    return c
def ship_skin(cuts, door):
    """The ship's paint, in stretches, with the door left out. The outline comes from line and f, as they stand when this is called."""
    low = line[0][1]
    for high, m in cuts: part = [(f(low), low)] + [p for p in line if low < p[1] < high] + [(f(high), high)]; plates('Ship', part, m, gap=door); low = high
