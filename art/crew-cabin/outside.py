"""The capsule from outside: a white cone with scooped engine pods, a hinged nose cap and the heat shield."""
if 'CAP_OPEN' not in globals(): CAP_OPEN = False
shell_white = paint('outer white', '#e9e7e1', .46, grain=.10, grain_size=260, wear=.45)
gray = paint('outer gray', '#85888d', .5, grain=.12, grain_size=260, wear=.4); black = paint('outer black', '#141518', .6, grain=.1, grain_size=300)
red = paint('outer red', '#c23a1c', .45); navy = paint('marking', '#1a2747', .5, edge=0)
tile = paint('heat tile', '#2b2320', .85, grain=.5, grain_size=60, mottle='#3d302a')
metal = paint('outer metal', '#8c8f92', .34, 1.); bell = paint('engine bell', '#4b4643', .38, 1., grain=.05, grain_size=6); soot = paint('soot', '#0b0a09', .9)

def window_glass():
    """Clear from straight on, with a faint reflection."""
    m = paint('window glass', '#ffffff', .02, edge=0); n, l = m.node_tree.nodes, m.node_tree.links; end = shader(m, 'OUTPUT_MATERIAL'); f = n.new('ShaderNodeFresnel'); f.inputs['IOR'].default_value = 1.12
    c = n.new('ShaderNodeBsdfTransparent'); c.inputs[0].default_value = (.94, .97, .98, 1); g = n.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value = .02; x = n.new('ShaderNodeMixShader'); l.new(f.outputs[0], x.inputs[0]); l.new(c.outputs[0], x.inputs[1]); l.new(g.outputs[0], x.inputs[2]); l.new(x.outputs[0], end.inputs[0]); return m
pane_glass = window_glass()

FLAT = Matrix.Rotation(-math.pi / 2, 4, 'X')  # Lays a lathe on a wall, facing out.
def out(turn, z): return wall(turn, z, SKIN)
def radius(z): return math.hypot(*out(0, z).translation.xy)
def patch(name, a0, a1, z0, z1, m, lift=.002, on=out, sides=False):
    """A piece that follows the skin between two angles and two heights."""
    nx, nz = max(1, math.ceil((a1 - a0) / 2.5)), max(1, math.ceil((z1 - z0) / .06)); up = [on(a0 + (a1 - a0) * i / nx, z0 + (z1 - z0) * j / nz) for j in range(nz + 1) for i in range(nx + 1)]; w = nx + 1
    v = [q @ V((0, lift, 0)) for q in up]; f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(nz) for i in range(nx)]
    if sides:
        rim = [i for i in range(w)] + [j * w + nx for j in range(1, nz + 1)] + [nz * w + i for i in range(nx - 1, -1, -1)] + [j * w for j in range(nz - 1, 0, -1)]; at = len(v); v += [up[k] @ V((0, -.01, 0)) for k in rim]; c = len(rim); f += [(rim[k], at + k, at + (k + 1) % c, rim[(k + 1) % c]) for k in range(c)]
    return thing(name, v, f, m)
def words(text, turn, z, size, m, on=out, spread=1.):
    """Paints words on the skin."""
    c = bpy.data.curves.new('Words', 'FONT'); c.body = text; c.font = font; c.size = size; c.space_character = spread; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.resolution_u = 6; o = bpy.data.objects.new('Words', c); INTO.objects.link(o); scene().view_layers[0].update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o, do_unlink=True); r = math.hypot(*on(turn, z).translation.xy)
    for v in me.vertices: v.co = on(turn + math.degrees(v.co.x / r), z + v.co.y) @ V((0, .0020, 0))
    me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new('Words', me); o.visible_shadow = False; INTO.objects.link(o); return o
def trace(pts, name, prof, m, on=out, lift=0., closed=False):
    """Pulls an outline along (angle, height) points on the skin."""
    f = [on(*p) for p in pts]; return sweep(name, [q @ V((0, lift, 0)) for q in f], prof, m, up=[q.col[1].xyz for q in f], closed=closed)
GROOVE = [(-.004, -.001), (.004, -.001), (.004, .0012), (-.004, .0012)]
def outline(turn, w0, w1, z0, z1, r):
    """A rounded shape on the skin, w0 wide at the bottom and w1 at the top."""
    o = [tuple(p) for p in rounded([(-w0 / 2, z0), (w0 / 2, z0), (w1 / 2, z1), (-w1 / 2, z1)], r, 10)]; pts = []
    for a, b in zip(o, o[1:] + o[:1]): n = max(1, int(math.dist(a, b) / .04)); pts += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    return [(turn + math.degrees(x / radius(z)), z) for x, z in pts]
def reach_skin(p, x, z):
    """Goes out from a window along its own direction until it meets the skin."""
    a, b = 0., 1.
    for _ in range(30):
        t = (a + b) / 2; q = p @ V((x, t, z)); a, b = (t, b) if math.hypot(q.x, q.y) < radius(q.z) else (a, t)
    return p @ V((x, a, z))
def aimed(at, d): m = (-V(d)).to_track_quat('Z', 'Y').to_matrix().to_4x4(); m.translation = V(at); return m
def cup(turn, z, r, long=1., tip=0.):
    """A steering thruster's mouth, sunk in the skin."""
    q = out(turn, z) @ Matrix.Rotation(math.radians(tip), 4, 'Y') @ FLAT @ Matrix.Diagonal((1, long, 1, 1))
    lathe('Thruster rim', [(r * 1.22, .001), (r * 1.14, .007), (r, .006), (r * .96, .0)], gray, 40, place=q); lathe('Thruster mouth', [(r, .005), (r * .5, .0025), (.0005, .0025)], soot, 40, place=q)

piece('outside')
skin_shape = lathe('Skin', SKIN + [(r - .022, z) for r, z in reversed(SKIN)], shell_white, 256, closed=True)
HOLE = .44
carve(skin_shape, [lathe('Window hole', [(HOLE - .03, .06), (HOLE, .24), (HOLE + .04, .8)], black, 96, place=p @ FLAT, caps=True) for p in PORTS])
for p in PORTS:
    ways = [2 * math.pi * k / 96 for k in range(96)]; far = [reach_skin(p, HOLE * math.cos(t), HOLE * math.sin(t)) for t in ways]; near = [p @ V((.318 * math.cos(t), .10, .318 * math.sin(t))) for t in ways]
    facing(thing('Window tunnel', near + far, [(k, (k + 1) % 96, (k + 1) % 96 + 96, k + 96) for k in range(96)], black))
    sweep('Window rim', far, round_rect(.034, .014, .005), black, up=[out(math.degrees(math.atan2(q.y, q.x)), q.z).col[1].xyz for q in far], closed=True)
    lathe('Window pane', [(.325, .115), (.0005, .115)], pane_glass, 96, place=p @ FLAT)

# The gray foot, the seams, and the marks.
BAND = [(2.285, -.36), (2.312, -.33), (2.312, -.265), (2.312, -.20), (2.306, -.15), (2.300, -.10), (2.283, -.085)]
lathe('Foot', list(reversed(BAND)) + [(2.22, -.36)], gray, 256)
trace([(a, 2.34) for a in range(0, 360, 3)], 'Seam', GROOVE, line, closed=True)
for a in (-14, 32, 148, 194): trace([(a, 2.34 + 1.1 * k / 16) for k in range(17)], 'Seam', GROOVE, line)
for a in (-14, 32, 148, 194): trace([(a, 2.02 + .32 * k / 6) for k in range(7)], 'Seam', GROOVE, line)
for turn in (-90, 90): words('SPACE RACE', turn, 2.86, .185, navy, spread=1.12); words('01', turn, .13, .36, navy)

# The side hatch, and the long cover over the parachutes above it.
trace(outline(-90, 1.04, .98, .36, 1.70, .20), 'Hatch gap', [(-.007, -.004), (.007, -.004), (.007, .002), (-.007, .002)], soot, closed=True); trace(outline(-90, 1.16, 1.10, .30, 1.76, .25), 'Hatch edge', GROOVE, line, closed=True)
trace(outline(-90, 1.10, .74, 1.84, 2.66, .08), 'Cover gap', [(-.006, -.004), (.006, -.004), (.006, .002), (-.006, .002)], soot, closed=True)
for x0, x1, z0, z1, n in ((.62, .59, .42, 1.64, 9), (.585, .42, 1.92, 2.60, 6)):
    for side_ in (-1, 1):
        for k in range(n): t = k / (n - 1); z = z0 + (z1 - z0) * t; lathe('Rivet', [(.0085, 0), (.007, .003), (.0005, .0035)], gray, 10, place=out(-90 + side_ * math.degrees((x0 + (x1 - x0) * t) / radius(z)), z) @ FLAT)
q = out(-90, 1.03); lathe('Handle cup', [(.085, .001), (.082, .006), (.070, .006), (.066, .001), (.0005, .001)], gray, 56, place=q @ FLAT); sweep('Handle', [(-.058, .012, 0), (0, .016, 0), (.058, .012, 0)], round_rect(.022, .012, .005), red, up=(0, 1, 0), place=q @ Matrix.Rotation(math.radians(25), 4, 'Y'))

def flag(turn, z, tall):
    """Thirteen stripes and fifty stars."""
    wide = tall * 1.9; deg = lambda x: turn + math.degrees(x / radius(z)); base = z - tall / 2
    for k in range(13): patch('Stripe', deg(-wide / 2), deg(wide / 2), base + tall * k / 13, base + tall * (k + 1) / 13, flag_red if k % 2 == 0 else flag_white, .0022)
    patch('Canton', deg(-wide / 2), deg(-wide / 2 + wide * .4), base + tall * 6 / 13, base + tall, flag_blue, .0030); v, f = [], []
    for row in range(9):
        for k in range(6 - row % 2):
            x = -wide / 2 + wide * .4 * (2 * k + 1 + row % 2) / 12; y = base + tall * (1 - 7 / 13 * (row + 1) / 10); at = len(v); r = tall * .0308
            for i in range(10): e = r if i % 2 == 0 else r * .4; a = math.radians(90 + 36 * i); v.append(out(deg(x + e * math.cos(a)), y + e * math.sin(a)) @ V((0, .0042, 0)))
            f.append(tuple(range(at, at + 10)))
    thing('Stars', v, f, flag_white, smooth=0).visible_shadow = False
flag_red, flag_white, flag_blue = paint('flag red', '#a8203a', .5, edge=0), paint('flag white', '#f2f1ec', .5, edge=0), paint('flag blue', '#22305c', .5, edge=0)
for a in (-42, 222): flag(a, 2.56, .23)

# Four pods. Each stays upright while the cone leans in, and two escape engines sit at the top of its scoop.
PODS = (45, 135, 225, 315)
def between(stops, z):
    for (z0, a), (z1, b) in zip(stops, stops[1:]):
        if z <= z1: t = max(0, (z - z0) / (z1 - z0)); return a + (b - a) * t
    return stops[-1][1]
smooth_stops = lambda pts: [tuple(p) for p in curve(pts, 8)]
RISE = smooth_stops([(-.33, .055), (.05, .17), (.45, .275), (.80, .315), (1.15, .27), (1.55, .155), (1.90, .055), (2.15, .0)]); BROAD = smooth_stops([(-.33, .70), (.40, .68), (.90, .61), (1.35, .48), (1.75, .32), (2.02, .16), (2.15, .02)])
def on_pod(turn, s, z, lift=0.): return out(turn + math.degrees(s * between(BROAD, z) / radius(z)), z) @ V((0, between(RISE, z) * max(0, 1 - abs(s) ** 2.7) ** .85 + lift, 0))
def pod_band(turn):
    """Carries the gray foot around the outside of a pod."""
    M = 64; w = M + 1; v, back = [], []
    for r, z in BAND:
        h = max(z, -.33); lift = r - radius(h)
        for i in range(w):
            s = -1 + 2 * i / M; q = out(turn + math.degrees(s * (between(BROAD, h) + .022) / radius(h)), h); v.append(q @ V((0, between(RISE, h) * max(0, 1 - abs(s) ** 2.7) ** .85 + lift * (.35 + .65 * abs(s) ** 6), 0)) + V((0, 0, z - h))); back.append(q @ V((0, -.06, 0)) + V((0, 0, z - h)))
    n = len(BAND); b = n * w; f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(n - 1) for i in range(M)]; f += [tuple(b + k for k in reversed(q)) for q in f]
    rim = list(range(w)) + [j * w + M for j in range(1, n)] + [(n - 1) * w + i for i in range(M - 1, -1, -1)] + [j * w for j in range(n - 2, 0, -1)]; c = len(rim); f += [(rim[(k + 1) % c], rim[k], b + rim[k], b + rim[(k + 1) % c]) for k in range(c)]
    return facing(thing('Pod band', v + back, f, gray, smooth=0))
def bolts(spots, y, place, r=.0085):
    """Bolt heads on a flat wall, in one mesh."""
    v, f = [], []
    for x, z in spots:
        at = len(v)
        for e, h in ((r, 0), (r, .003), (r * .75, .0048)): v += [(x + e * math.cos(2 * math.pi * k / 12), y + h, z + e * math.sin(2 * math.pi * k / 12)) for k in range(12)]
        f += [(at + j * 12 + k, at + j * 12 + (k + 1) % 12, at + (j + 1) * 12 + (k + 1) % 12, at + (j + 1) * 12 + k) for j in range(2) for k in range(12)] + [tuple(range(at + 24, at + 36))]
    return facing(thing('Bolts', v, f, metal, place=place))
def spaced(pts, step):
    """Points along a closed outline, about a step apart, with one at each corner."""
    return [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for a, b in zip(pts, pts[1:] + pts[:1]) for n in [max(1, round(math.dist(a, b) / step))] for k in range(n)]
def scoop_panels(F):
    """Three bolted panels on the wall behind the engines, and a small cover."""
    box = lambda x0, x1, z0, z1: [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]; dome = lambda r, foot: [(-r, foot), (r, foot)] + [(r * math.cos(math.radians(a)), .20 + (r + .02) * math.sin(math.radians(a))) for a in range(0, 181, 15)]
    prism('Panel gap', box(-.375, .375, -.45, .20), .010, .0155, line, place=F)
    for x0, x1 in ((-.385, -.006), (.006, .385)):
        prism('Scoop panel', rounded(box(x0, x1, -.46, -.036), .018, 5), .012, .023, gray, place=F); bolts(spaced(box(x0 + .024, x1 - .024, -.436, -.060), .085), .023, F)
    prism('Scoop panel', dome(.372, -.024), .012, .023, gray, place=F); bolts(spaced(dome(.346, .002)[:3] + dome(.346, .002)[3::2], .095), .023, F)
    prism('Cover gap', round_rect(.172, .132, .022), .022, .0238, line, place=F @ Matrix.Translation((-.195, 0, -.25))); prism('Cover', round_rect(.160, .120, .018), .022, .029, shell_white, place=F @ Matrix.Translation((-.195, 0, -.25))); bolts([(-.195 + i * .062, -.25 + j * .042) for i in (-1, 1) for j in (-1, 1)], .029, F, .006)
def pod(turn):
    N, M = 56, 48; w = M + 1; zs = [-.33 + 2.47 * j / N for j in range(N + 1)]; ss = [-1 + 2 * i / M for i in range(w)]
    v = [on_pod(turn, s, z, -.004) for z in zs for s in ss] + [out(turn + math.degrees(s * between(BROAD, z) / radius(z)), z) @ V((0, -.06, 0)) for z in zs for s in ss]; b = len(zs) * w
    f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(N) for i in range(M)]; f += [tuple(b + k for k in reversed(q)) for q in f]
    rim = [i for i in range(w)] + [j * w + M for j in range(1, N + 1)] + [N * w + i for i in range(M - 1, -1, -1)] + [j * w for j in range(N - 1, 0, -1)]; f += [(rim[(k + 1) % len(rim)], rim[k], b + rim[k], b + rim[(k + 1) % len(rim)]) for k in range(len(rim))]
    o = facing(thing('Pod', v, f, shell_white, smooth=0)); F = out(turn, .40)
    arch = [(-.43, -1.2), (.43, -1.2)] + [(x * .40, .20 + .42 * h) for x, h in [(math.cos(math.radians(a)), math.sin(math.radians(a))) for a in range(0, 181, 5)]]
    carve(o, [prism('Scoop', arch, .014, 1.2, gray, place=F)]); carve(pod_band(turn), [prism('Scoop', [(x * .988, z) for x, z in arch], .038, 1.2, gray, place=F)])
    scoop_panels(F)
    for k in (-1, 1):
        d = F.to_3x3() @ V((k * .05, .20, -1)).normalized(); at = F @ V((k * .165, .115, .43))
        lathe('Escape engine', [(.052, .06), (.056, .0), (.082, -.07), (.112, -.17), (.128, -.27), (.121, -.27), (.104, -.17), (.074, -.07), (.046, .0), (.0005, .01)], bell, 56, place=aimed(at, d)); lathe('Engine throat', [(.100, -.15), (.050, -.02), (.0005, -.01)], metal, 40, place=aimed(at, d))
for a in PODS: pod(a)
for a in (-90, 90):
    for k in (-1, 1): cup(a + k * 24.5, .92, .050, 1.5, k * 14); cup(a + k * 24.5, 1.13, .050, 1.5, k * 14); cup(a + k * 28.5, 1.52, .034)
for a in (-4, 184): cup(a, .52, .050, 1.5); cup(a + 6, .52, .050, 1.5)

# The heat shield.
R0 = 4.6; lift_at = lambda r: -.80 + (R0 - math.sqrt(R0 * R0 - r * r)) * .62
lathe('Heat shield', [(2.27, -.355), (2.275, -.39), (2.24, -.45)] + [(max(2.17 * (1 - k / 40), .0005), lift_at(2.17 * (1 - k / 40))) for k in range(41)], tile, 192)
for r in (.44, .88, 1.32, 1.76): lathe('Tile gap', [(r - .006, lift_at(r) - .0025), (r + .006, lift_at(r) - .0025)], soot, 160)
for i, (r0, r1, count) in enumerate(((.44, .88, 10), (.88, 1.32, 18), (1.32, 1.76, 26), (1.76, 2.16, 34))):
    for k in range(count): a = 2 * math.pi * (k + .5 * (i % 2)) / count; sweep('Tile gap', [V((r * math.cos(a), r * math.sin(a), lift_at(r) - .0025)) for r in [r0 + (r1 - r0) * j / 5 for j in range(6)]], [(-.006, 0), (.006, 0), (.006, .001), (-.006, .001)], soot, up=(0, 0, -1))
