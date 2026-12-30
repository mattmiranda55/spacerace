"""What our stations are made of: rooms, a node, the docking port, a big dome window, trusses, solar wings, radiators and an arm.
A part stands on its place and leaves along z. along() lays one down so it points the way the station flies, which is y. Up is z, away from Earth."""
SCENE, KIND, CAP_OPEN, CREW = 'Crew cabin', 'Cabin ', True, ()  # First the small capsule, to dock with it.
CABIN = HERE = ROOT + 'art/crew-cabin/'
def run(path): exec(compile(open(path + '.py').read(), path, 'exec'), globals()); print(path.split('/')[-1], 'built', flush=True)
for name_ in ('kit', 'shell', 'niche', 'seats'): run(CABIN + name_)
STICKS = [1 if x > 0 else -1 for x, *_ in SEATS]; BODIES = [None] * 4
for name_ in ('place_seats', 'cargo', 'screens', 'outside', 'docking', 'trunk'): run(CABIN + name_)
CAPSULE = [c for c in bpy.data.collections if c.name.startswith('Cabin ')]; capsule_glass = pane_glass
SCENE, KIND, HERE = 'Station', 'Station ', ROOT + 'art/station/'
for name_ in (CABIN + 'kit', CABIN + 'space', ROOT + 'art/satellites/common'): run(name_)

def blanket(name, color, deep=.030, size=4.5, rough=.62, metal=0.):
    """Cloth over a hard shell: it puffs up a little everywhere."""
    m = paint(name, color, rough, metal, edge=.006, wear=.30); t = m.node_tree; n, l = t.nodes, t.links; b = shader(m, 'BSDF_PRINCIPLED'); below = b.inputs['Normal'].links[0].from_socket
    x = n.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value = size; x.inputs['Detail'].default_value = 5; l.new(n.new('ShaderNodeTexCoord').outputs['Object'], x.inputs['Vector'])
    p = n.new('ShaderNodeBump'); p.inputs['Strength'].default_value = .8; p.inputs['Distance'].default_value = deep; l.new(x.outputs[0], p.inputs['Height']); l.new(below, p.inputs['Normal']); l.new(p.outputs[0], b.inputs['Normal']); return m
cloth = [blanket('cloth', '#dddad1'), blanket('cloth warm', '#cfc6b2'), blanket('cloth gray', '#a2a5a8')]; dark_cloth = blanket('dark cloth', '#3a3e44'); soft_cloth = blanket('soft cloth', '#dcd5c5', .03, 2.2, .8)
poppy = paint('poppy', '#d8481f', .42, edge=.002); steel = paint('steel', '#9a9da1', .32, 1., edge=.002); frame_ = paint('frame', '#25282d', .45, .2, edge=.003); warm = paint('warm light', '#ffdcae', glow=5.); lamp_ = paint('port lamp', '#fff6e6', glow=30.); red_lamp = paint('red lamp', '#ff2a12', glow=16.); green_lamp = paint('green lamp', '#2cff6a', glow=12.)
amber = paint('wing back amber', '#7d6248', .5, .1, edge=0); fins = paint('radiator', '#eceded', .34, edge=.002); glass_ = window_glass()

def along(x=0, y=0, z=0): return T((x, y, z)) @ turned('X', -90)
def out_x(x, y, z, way): return T((x, y, z)) @ turned('Y', 90 * way)
def ring(name, r, z, high, thick, m, q, segs=128): return lathe(name, [(r, z), (r + thick, z + .15 * high), (r + thick, z + .85 * high), (r, z + high)], m, segs, place=q)
def slab(name, q, a, b, a0, a1, thick, m, segs=6):
    """A bent plate round z, from (radius, height) a to b and between two angles."""
    w = segs + 1; v = [(r * math.cos(t), r * math.sin(t), z) for r, z in (a, (a[0] + thick, a[1]), (b[0] + thick, b[1]), b) for t in [math.radians(a0 + (a1 - a0) * k / segs) for k in range(w)]]
    f = [(j * w + k, j * w + k + 1, (j + 1) % 4 * w + k + 1, (j + 1) % 4 * w + k) for j in range(4) for k in range(segs)] + [(0, w, 2 * w, 3 * w), (4 * w - 1, 3 * w - 1, 2 * w - 1, w - 1)]
    return facing(thing(name, v, f, m, place=q, smooth=30))
def pick(*n): return int(sum(k * p for k, p in zip(n, (73, 179, 283, 419)))) % 97  # Always the same for the same place.
def rail(q, a, r, z0, z1):
    """A handrail for people outside, on short feet."""
    c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); n = max(1, round((z1 - z0) / .9)); rod('Handrail', (c * (r + .10), s_ * (r + .10), z0), (c * (r + .10), s_ * (r + .10), z1), .017, poppy, 10, q)
    for k in range(n + 1): z = z0 + (z1 - z0) * k / n; rod('Rail foot', (c * (r - .02), s_ * (r - .02), z), (c * (r + .105), s_ * (r + .105), z), .013, steel, 8, q)
def on(q, a, r, z): return q @ turned('Z', a) @ T((r, 0, z)) @ turned('Y', 90)  # A place on a round wall that faces out.
def porthole(q, r=.21):
    lathe('Window ring', [(r + .09, -.05), (r + .09, .03), (r + .07, .05), (r + .02, .05), (r, .02), (r, -.03)], frame_, 48, place=q); lathe('Window glow', [(r, -.02), (.0005, -.02)], warm, 40, place=q); lathe('Window glass', [(r, .012), (.0005, .012)], glass_, 40, place=q)
    for k in range(10): lathe('Window bolt', [(.010, .05), (.010, .058), (.0005, .06)], steel, 6, place=q @ turned('Z', 36 * k) @ T((r + .045, 0, 0)))
def join(q, r=.92):
    """Where two rooms meet."""
    ring('Joint', r - .06, -.10, .20, .06, steel, q); ring('Joint seal', r - .05, -.015, .03, .065, frame_, q)
    for k in range(16): block('Joint latch', (.10, .09, .15), alu, place=q @ turned('Z', 22.5 * k + 5), at=(r + .02, 0, 0), r=.01)

def room(q, long, r=2.1, seed=0, cones=(.75, .75), columns=12, rails=(35, 145, 215, 325), windows=(), skip=(), band=True):
    """A round room: a shell, plates of white cloth over it in rows, a cone at each end, rails and small boxes. skip leaves plates out, as (row, column)."""
    a, b = cones; end_ = .92; lathe('Room', [(end_ - .08, 0), (end_, .02), (end_, .10), (r - .06, a), (r - .06, long - b), (end_, long - .10), (end_, long - .02), (end_ - .08, long)], frame_, 128, place=q)
    rows = max(1, round((long - a - b) / 1.35)); high = (long - a - b) / rows; wide = 360 / columns
    for i in range(rows):
        for k in range(columns):
            if (i, k) in skip: continue
            z = a + high * i; p = pick(i + 1, k + 2, seed + 3); m = cloth[0 if p < 62 else 1 if p < 86 else 2]
            if band and i == rows - 1: m = dark_cloth if k % 3 else cloth[2]
            if p % 4 == 1: unit(.30, .22, .05, cloth[1], on(q, wide * (k + .5), r, z + high * .5)) if not any(abs((wide * (k + .5) - w + 180) % 360 - 180) < 20 for w in [w for _, w in windows] + list(rails)) else None
            slab('Cloth', q, (r - .05, z + .014), (r - .05, z + high - .014), wide * k + .35, wide * (k + 1) - .35, .05, m)
        ring('Hoop', r - .055, a + high * i - .02, .04, .035, steel, q); ring('Stitch', r - .004, a + high * (i + .5) - .008, .016, .006, gray, q)
    for z0, z1, r0, r1 in ((.13, a - .04, end_ + .06, r - .10), (long - b + .04, long - .13, r - .10, end_ + .06)):
        for k in range(columns): slab('Cone cloth', q, (r0, z0), (r1, z1), wide * k + .5, wide * (k + 1) - .5, .03, silver if pick(k, seed, z0 > 1) % 5 else cloth[2], 4)
    if band: ring('Band', r - .01, long - b - high - .05, .10, .014, poppy, q)
    for a_ in rails: rail(q, a_, r, a + .10, long - b - .10)
    for z, a_ in windows: porthole(on(q, a_, r - .005, z))
    for k in range(14 + 5 * rows):  # Small boxes, wires and hold points, spread over the plates.
        p = pick(k + 5, seed + 11, 7); a_ = p * 360 / 97 + 11; z = a + .3 + (pick(k, 3, seed + 1) / 97) * (long - a - b - .7)
        if any(abs((a_ - w + 180) % 360 - 180) < 13 for w in [w for _, w in windows] + list(rails)) or any(abs((a_ - (c + .5) * wide + 180) % 360 - 180) < wide * .9 for _, c in skip): continue
        unit(.24 + .02 * (p % 9), .18 + .02 * (p % 6), .07 + .01 * (p % 8), (white, gray, alu)[p % 3], on(q, a_, r, z))
    for k, a_ in enumerate((48, 228)):
        c = lambda t, z, e=0: q @ V(((r + .02 + e) * math.cos(math.radians(t)), (r + .02 + e) * math.sin(math.radians(t)), z))
        for j in range(3): sweep('Wire', [c(a_ + j * 1.1 + .5 * math.sin(z * 2.1 + j), z) for z in [a + .1 + (long - a - b - .2) * e / 40 for e in range(41)]], circle(.012 + .004 * j, 8), (wire, tape, wire)[j], up=(.13, .21, .97))

def port(q):
    """The way in. A visitor's ring meets it at z = 0, coming from below."""
    lathe('Port ring', [(.53, .30), (.53, .06), (.56, .0), (.74, .0), (.76, .02), (.76, .16), (.72, .20), (.72, .34)], steel, 128, place=q); ring('Port seal', .60, -.006, .012, .05, wire, q)
    for k in range(12): block('Port hook', (.05, .05, .05), frame_, place=q @ turned('Z', 30 * k), at=(.775, 0, .08), r=.006)
    lathe('Neck', [(.72, .30), (.85, .52), (.85, 2.85), (.80, 3.0)], frame_, 96, place=q)
    for k in range(8): slab('Neck cloth', q, (.85, .60), (.85, 1.62), 45 * k + 1, 45 * k + 44, .035, cloth[k % 3 == 0]); slab('Neck cloth', q, (.85, 1.72), (.85, 2.78), 45 * k + 1, 45 * k + 44, .035, cloth[2 if k % 4 == 1 else 0]); slab('Neck cone', q, (.735, .32), (.86, .56), 45 * k + 1, 45 * k + 44, .015, silver, 4)
    ring('Port band', .87, 1.63, .08, .03, poppy, q)
    for a in (45, 135, 225, 315): rail(q, a, .89, .70, 2.70)
    for a in (0, 180):  # Lamps for whoever comes in, and a target to steer by.
        p = on(q, a, .88, .62); block('Lamp box', (.16, .20, .14), frame_, place=p, at=(0, 0, .07), r=.02); lathe('Lamp', [(.055, 0), (.0005, 0)], lamp_, 24, place=q @ turned('Z', a) @ T((.97, 0, .52)) @ turned('X', 180))
    for a, m in ((90, red_lamp), (270, green_lamp)): lathe('Side lamp', [(.03, 0), (.028, .03), (.0005, .045)], m, 20, place=on(q, a, .885, .75))
def cap(q, r=.92): lathe('Cap', [(r + .02, -.02), (r + .02, .10), (r - .06, .16), (.30, .22), (.0005, .22)], steel, 96, place=q); [rod('Cap rib', (.25 * math.cos(t), .25 * math.sin(t), .215), ((r - .1) * math.cos(t), (r - .1) * math.sin(t), .165), .02, alu, 8, q) for t in [math.pi * k / 4 for k in range(8)]]; lathe('Cap wheel', [(.16, .22), (.16, .27), (.12, .27), (.12, .22)], poppy, 40, place=q)

def dome(q, r=1.15, high=.95, lit=True):
    """A big window that bulges out, so a whole head and shoulders fit in it."""
    lathe('Dome foot', [(r + .22, -.30), (r + .22, .04), (r + .17, .10), (r + .03, .10), (r - .02, .06), (r - .02, -.30)], frame_, 128, place=q); ring('Dome band', r + .215, -.04, .05, .02, poppy, q)
    curve_ = lambda e: (r * math.cos(e), .08 + high * math.sin(e)); top = math.radians(68)
    lathe('Dome glass', [curve_(top * k / 12) for k in range(13)], glass_, 96, place=q); m, z = curve_(top); ring('Dome top ring', m - .03, z - .02, .05, .06, frame_, q); lathe('Dome top glass', [(m, z), (m * .5, z + .04), (.0005, z + .05)], glass_, 64, place=q)
    for k in range(8): t = math.radians(45 * k + 22.5); sweep('Dome rib', [((curve_(top * e / 10)[0] + .012) * math.cos(t), (curve_(top * e / 10)[0] + .012) * math.sin(t), curve_(top * e / 10)[1]) for e in range(11)], round_rect(.075, .05, .012, 3), frame_, up=[V((math.cos(t), math.sin(t), .4))] * 11, place=q)
    if lit: lathe('Dome glow', [(r - .05, -.10), (r - .25, -.25), (.0005, -.25)], warm, 64, place=q)
    for k in range(16): lathe('Dome bolt', [(.016, .10), (.016, .113), (.0005, .116)], steel, 6, place=q @ turned('Z', 22.5 * k) @ T((r + .10, 0, 0)))

def truss(q, long, wide=1.25, bay=1.5, boxes=True, seed=0):
    """An open frame of tubes, leaving along z."""
    h = wide / 2; n = max(1, round(long / bay)); step = long / n; c = [(-h, -h), (h, -h), (h, h), (-h, h)]
    for x, y in c: rod('Truss rail', (x, y, 0), (x, y, long), .045, alu, 12, q)
    for i in range(n + 1):
        for k in range(4): rod('Truss bar', (*c[k], step * i), (*c[(k + 1) % 4], step * i), .028, alu, 8, q); block('Truss knot', (.13, .13, .13), gray, place=q, at=(*c[k], step * i), r=.015)
        if i < n:
            for k in range(4): a, b = (c[k], c[(k + 1) % 4]) if (i + k) % 2 else (c[(k + 1) % 4], c[k]); rod('Truss brace', (*a, step * i), (*b, step * (i + 1)), .020, alu, 8, q)
            p = pick(i + 1, seed + 2, 5)
            if boxes and p % 3: block('Truss box', (.55 + .03 * (p % 9), .60, .55 + .05 * (p % 8)), (cloth[0], gold, gray, cloth[1])[p % 4], place=q, at=(.08 * (p % 3 - 1), -.05, step * (i + .5)), r=.03)
    for j in range(4): sweep('Truss wire', [(h - .10 - .04 * j, h - .03 - .02 * math.sin(z * 1.9 + j), z) for z in [long * e / 40 for e in range(41)]], circle(.014, 8), (wire, tape, wire, gray)[j], up=(.2, 1, .1), place=q)

def wing(q, long, wide=2.0, gap=.42, panel_=.80):
    """A solar wing: a thin mast with a folding blanket of cells on each side. It leaves along z and its cells look along y."""
    q = q @ turned('X', 0); h = .13; n = round((long - .5) / panel_); tall = n * panel_
    for t in (90, 210, 330): rod('Mast rail', (h * math.cos(math.radians(t)), h * math.sin(math.radians(t)), 0), (h * math.cos(math.radians(t)), h * math.sin(math.radians(t)), long), .016, alu, 8, q)
    for i in range(round(long / .32)):
        for a, b in ((90, 210), (210, 330), (330, 90)): rod('Mast lace', (h * math.cos(math.radians(a)), h * math.sin(math.radians(a)), .32 * i), (h * math.cos(math.radians(b)), h * math.sin(math.radians(b)), min(long, .32 * (i + 1))), .008, alu, 6, q)
    lathe('Wing joint', [(.24, -.55), (.30, -.50), (.30, -.08), (.24, -.02), (.0005, -.02)], gray, 40, place=q); ring('Wing joint band', .295, -.34, .10, .02, poppy, q)
    for z in (.14, tall + .32): block('Wing bar', (2 * wide + gap + .10, .16, .16), white, place=q, at=(0, 0, z), r=.03)
    for s_ in (-1, 1):
        x = s_ * (gap + wide) / 2; bend = .035; v, uv, f = [], [], []
        for i in range(n + 1): v += [(x - wide / 2, bend * (i % 2 - .5), .23 + panel_ * i), (x + wide / 2, bend * (i % 2 - .5), .23 + panel_ * i)]; uv += [(0, panel_ * i), (wide, panel_ * i)]
        f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n)]; thing('Cells', v, f, cells, place=q, smooth=0, uv=uv); thing('Cells back', [(a, b + .012, c) for a, b, c in v], [tuple(reversed(g)) for g in f], amber, place=q, smooth=0)
        for i in range(n + 1): block('Wing fold', (wide, .022, .018), alu, place=q, at=(x, bend * (i % 2 - .5) + .006, .23 + panel_ * i))
        for e in (-1, 1): rod('Wing wire', (x + e * wide / 2, 0, .14), (x + e * wide / 2, 0, tall + .32), .009, steel, 6, q)

def radiator(q, n=5, wide=2.4, each=1.05):
    """White panels that fold out like a screen and shed heat. It leaves along z and is flat against y."""
    block('Radiator foot', (wide * .8, .30, .30), gray, place=q, at=(0, 0, 0), r=.03); y = .06
    for i in range(n):
        s_ = 1 if i % 2 else -1; a, b = V((0, -y * s_, .20 + each * i)), V((0, y * s_, .20 + each * (i + 1))); m = (a + b) / 2; p = q @ T(m) @ Matrix.Rotation(math.atan2(-(b - a).y, (b - a).z), 4, 'X'); block('Radiator', (wide, .035, each - .05), fins, place=p, r=.008)
        for k in range(9): block('Radiator pipe', (.018, .045, each - .14), alu, place=p, at=((k / 8 - .5) * wide * .92, 0, 0), r=.004)
        for e in (-1, 1): rod('Radiator hinge', q @ (a + V((e * wide * .32 - .1, 0, 0))), q @ (a + V((e * wide * .32 + .1, 0, 0))), .035, steel, 12)
    for e in (-1, 1): rod('Radiator hose', (e * wide * .30, .12, -.25), (e * wide * .30, .02, .25), .03, silver, 10, q)

def arm(points, r=.13):
    """A jointed arm through points, with a hand at the end."""
    p = [V(x) for x in points]
    for a, b in zip(p, p[1:]):
        d = (b - a).normalized(); rod('Arm', a + d * .1, b - d * .1, r, cloth[0], 28)
        for e in (.12, .50, .88): m = a.lerp(b, e); rod('Arm band', m - d * .04, m + d * .04, r + .012, poppy if e == .5 else gray, 28)
    for k, x in enumerate(p[:-1]): d = V((0, 1, 0)) if k % 2 else V((1, 0, 0)); rod('Arm joint', x - d * r * 1.7, x + d * r * 1.7, r * 1.35, gray, 32); rod('Arm joint cap', x - d * r * 1.85, x + d * r * 1.85, r * .8, steel, 24)
    d = (p[-1] - p[-2]).normalized(); q = frame(p[-1], d, (0, 0, 1) if abs(d.z) < .9 else (0, 1, 0)); rod('Hand', p[-1] - d * .15, p[-1] + d * .25, r * .8, gray, 24); [block('Finger', (.05, .28, .07), steel, place=q, at=(e * .08, .36, 0), r=.012) for e in (-1, 1)]
def jets(q):
    """A box with small thrusters round it, to hold the station up."""
    block('Jet box', (.55, .42, .34), white, place=q, at=(0, 0, .17), r=.03)
    for w in (0, 180): nozzle(q @ turned('Z', w) @ T((.30, 0, .18)) @ turned('Y', 90), .07)
    nozzle(q @ T((.12, 0, .36)), .07); nozzle(q @ T((-.12, 0, .36)), .07)
def soft_room(q, long, r):
    """A room of thick cloth that was folded for launch and blown up here, with a web of straps."""
    lobes, nz, nx = 20, 60, 240; v = []
    def fat(z): e = z / long; return .95 + (r - .95) * max(0., 1 - abs(2 * e - 1) ** 3.2) ** .5
    for j in range(nz + 1):
        for i in range(nx): a = 2 * math.pi * i / nx; z = long * j / nz; e = abs(math.sin(a * lobes / 2)) ** .55; g = abs(math.sin(math.pi * z / long * 6)) ** .5; k = fat(z) * (.955 + .035 * e + .010 * g); v.append((k * math.cos(a), k * math.sin(a), z))
    facing(thing('Soft room', v, [(j * nx + i, j * nx + (i + 1) % nx, (j + 1) * nx + (i + 1) % nx, (j + 1) * nx + i) for j in range(nz) for i in range(nx)], soft_cloth, place=q, smooth=80))
    for k in range(lobes): a = 2 * math.pi * k / lobes; sweep('Strap', [((fat(z) * .957 + .008) * math.cos(a), (fat(z) * .957 + .008) * math.sin(a), z) for z in [long * e / 40 for e in range(1, 40)]], round_rect(.09, .014, .004, 2), dark_cloth, up=(math.cos(a), math.sin(a), 0), place=q)
    for z in (0, long): ring('Soft room ring', .90, z - .12, .24, .10, steel, q)
def visitor(q=T((0, -3.70, 0)) @ turned('X', -90)):
    """The small capsule, docked, with its nose cap swung down."""
    for c in CAPSULE: copy(c, q)

def sky(sun, power=3.5, bright=.80, up=0.):
    """Earth lies under the station, and the sun where it's wanted."""
    down, ahead = V((0, 0, -1)), V((0, 1, 0)); here = Matrix((down, ahead, down.cross(ahead))).transposed(); there = Matrix((DOWN, north, DOWN.cross(north))).transposed()
    next(n for n in s.world.node_tree.nodes if n.type == 'VECTOR_ROTATE').inputs['Rotation'].default_value = (there @ here.transposed()).to_euler('XYZ')
    o = bpy.data.objects['Cabin sun']; o.data.energy = power; o.rotation_euler = V(sun).to_track_quat('Z', 'Y').to_euler(); s.view_settings.exposure = bright
