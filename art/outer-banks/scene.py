exec(open(ROOT + 'art/outer-banks/common.py').read())
s = stage('Outer Banks', 'AgX')
def look(v):
    try: s.view_settings.look = v
    except TypeError as e: print(e)
look('AgX - Medium High Contrast')
t = s.world.node_tree; n = t.nodes; bg = next(x for x in n if x.type == 'BACKGROUND'); k = n.new('ShaderNodeTexSky')
print([i.identifier for i in k.bl_rna.properties['sky_type'].enum_items])
for v in ('MULTIPLE_SCATTERING', 'NISHITA'):
    try: k.sky_type = v; break
    except TypeError: pass
k.sun_elevation = math.radians(6); k.sun_rotation = math.radians(128); k.sun_disc = False
t.links.new(k.outputs[0], bg.inputs['Color']); bg.inputs['Strength'].default_value = .16
el, ro = math.radians(13), math.radians(128)
sun(s, (math.sin(ro) * math.cos(el), math.cos(ro) * math.cos(el), math.sin(el)), '#FFBE82', 4.8, .53)

white = mottle(mat('White paint', '#E4E4E0', .38), '#D5D6D3', '#EDEDE9', 1.2, 8, .02, (1, 1, .25)); sooty = mottle(mat('Sooty paint', '#A8A6A1', .55), '#57544F', '#D2D0CB', 1.5, 9, .03, (2.2, 2.2, .16), .3, .75)
black = mottle(mat('Carbon', '#1A1B1D', .5), '#141517', '#26282B', 3, 8, .03); metal = mottle(mat('Steel', '#8C8F92', .32, 1), '#73777B', '#A5A8AA', 4, 8, .02); bell = mat('Bell', '#4A4038', .35, 1); seam = mat('Seam', '#8C8D8B', .6)
conc = mottle(mat('Concrete', '#8E8B84', .92), '#77746E', '#A09D95', .35, 12, .12); dark = mottle(mat('Scorched', '#45423E', .95), '#2C2A28', '#6B6862', .6, 12, .12); road = mottle(mat('Tarmac', '#4A4A48', .95), '#3C3C3B', '#565553', .5, 12, .1)
paint = mottle(mat('Tower paint', '#7E8487', .55, .3), '#666C70', '#8F9598', 1.5, 8); rust = mat('Pipe', '#B9B7AF', .4, .6); yellow = mat('Safety yellow', '#C99A1D', .55); glass = mat('Lamp', '#FFE2B0', glow=6)
grass = mottle(mat('Grass', '#4F5A33', 1), '#3F4B2A', '#7B7848', .03, 14, .5, (1, 1, 1), .36, .66)
sea = mat('Sea', '#16303C', .16); node(sea, 'BSDF_PRINCIPLED').inputs['Specular IOR Level'].default_value = .5
w = sea.node_tree.nodes; tx = w.new('ShaderNodeTexNoise'); tx.inputs['Scale'].default_value = .25; bn = w.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = .25; sea.node_tree.links.new(tx.outputs[0], bn.inputs['Height']); sea.node_tree.links.new(bn.outputs[0], node(sea, 'BSDF_PRINCIPLED').inputs['Normal'])
eye = s.camera.location; away = Vector((-46, 110, 0)).normalized(); right = Vector((away.y, -away.x, 0))

sand = mottle(mat('Sand', '#C9B48E', .95), '#BBA57E', '#DCC9A5', .5, 12, .12); scrub = mottle(mat('Scrub', '#6B6B3E', 1), '#5A5E34', '#9A8B5C', .12, 14, .3, (1, 1, 1), .4, .62); wet = mottle(mat('Wet sand', '#8D7B60', .35), '#7D6C53', '#9C8A6D', .2)
def out(x, y): return (x - eye.x) * away.x + (y - eye.y) * away.y
def far(x, y): return math.hypot(x, y)
def smooth(a, b, v): v = min(1, max(0, (v - a) / (b - a))); return v * v * (3 - 2 * v)
# LaunchPad.cs has the trench's way out, mouth and depth too. Seen from above, the model is turned 247.3 degrees from Unity's east.
WAY, MOUTH, DEEP, HALF = math.radians(150 - 247.3), 19, 3, 2.3; TX, TY = math.cos(WAY), math.sin(WAY)
def trench(a, b, z=0): return Vector((a * TX - b * TY, a * TY + b * TX, z))
def by_trench(x, y): return x * TX + y * TY, abs(y * TX - x * TY)
# Where boosters land: 150 m north of the pad.
LX, LY = (150 * math.cos(math.radians(90 - 247.3)), 150 * math.sin(math.radians(90 - 247.3)))
def from_landing(x, y): return math.hypot(x - LX, y - LY)
def from_line(x, y, ex, ey): u = min(1, max(0, (x * ex + y * ey) / (ex * ex + ey * ey))); return math.hypot(x - u * ex, y - u * ey)
def from_track(x, y): return from_line(x, y, LX, LY)
# The heavy lifter's pad: 260 m south of this one, on a road that leaves the main one. heavy_pad.py builds it, and GroundSite.HeavyPad has its place too.
def by_compass(east, north): return Vector((math.cos(math.radians(-247.3)) * east - math.sin(math.radians(-247.3)) * north, math.sin(math.radians(-247.3)) * east + math.cos(math.radians(-247.3)) * north))
HEAVY_AT, FORK, FORK_END = by_compass(0, -260), by_compass(-98, -50), by_compass(-28, -230)
def from_heavy(x, y): return math.hypot(x - HEAVY_AT.x, y - HEAVY_AT.y)
def from_fork(x, y): return from_line(x - FORK.x, y - FORK.y, FORK_END.x - FORK.x, FORK_END.y - FORK.y)
ROAD = math.radians(207 - 247.3); RX, RY = 202 * math.cos(ROAD), 202 * math.sin(ROAD)
def hollow(x, y): a, b = by_trench(x, y); half = 3.4 + max(0, a - MOUTH) * .17; return (DEEP + .06) * (1 - smooth(34, 66, a)) * (1 - smooth(half, half + 6, b)) if a > 10 else 0
def ground(x, y):
    if far(x, y) < 18: return -4.5  # Room for the trench.
    n1, n2 = noise.noise(Vector((x * .017, y * .026, 3))), noise.noise(Vector((x * .06, y * .08, 9)))
    dune = max(0, .35 + n1 * 1.3) * 4.2 + n2 * .7
    near = smooth(24, 60, far(x, y)) * smooth(24, 50, from_landing(x, y)) * smooth(3, 14, from_track(x, y)); road = smooth(5, 16, from_line(x, y, RX, RY)) * smooth(5, 16, from_fork(x, y)) * smooth(46, 90, from_heavy(x, y))
    a, b = by_trench(x, y); near *= 1 if a < 0 else max(smooth(14, 34, b), smooth(70, 100, a))
    line = smooth(150, 185, out(x, y)) * (1 - smooth(215, 250, out(x, y))) * (2.4 + 4.5 * n1)
    beach = smooth(235, 330, out(x, y)); edge = 1 - smooth(340, 440, max(abs(x), abs(y)))
    return .06 - far(x, y) ** 2 / 1274200 - .18 * edge + edge * (near * road * dune * (1 - smooth(200, 250, out(x, y))) * .62 + line) - beach * 2.2 - hollow(x, y)
def cover(x, y):
    """How much grows here, from 0 on bare sand to 1."""
    v = .5 + noise.noise(Vector((x * .045, y * .06, 21))) * 1.1 + noise.noise(Vector((x * .2, y * .2, 5))) * .5; return min(1, max(0, v)) * (1 - smooth(225, 240, out(x, y))) * smooth(21, 26, far(x, y)) * smooth(19, 25, from_landing(x, y)) * smooth(2.5, 5, from_track(x, y)) * smooth(40, 52, from_heavy(x, y)) * smooth(3, 5.5, from_fork(x, y)) * (1 if hollow(x, y) < .1 else .25)
S, N = 900, 200
def painted(o, value):
    c = o.data.color_attributes.new('Cover', 'FLOAT_COLOR', 'POINT')
    for v, d in zip(o.data.vertices, c.data): d.color = value(v.co.x, v.co.y)
dune = mat('Dune', '#C9B48E', .95); MADE['Dune'].update(blend=['Sand', 'Scrub', 'Wet sand'])
t = dune.node_tree; l = t.links; p = node(dune, 'BSDF_PRINCIPLED'); at = t.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Cover'; sp = t.nodes.new('ShaderNodeSeparateColor'); l.new(at.outputs[0], sp.inputs[0])
def noisy(a, b, scale):
    k, r = t.nodes.new('ShaderNodeTexNoise'), t.nodes.new('ShaderNodeValToRGB'); k.inputs['Scale'].default_value = scale; k.inputs['Detail'].default_value = 12; co = t.nodes.new('ShaderNodeTexCoord'); l.new(co.outputs['Object'], k.inputs['Vector']); l.new(k.outputs[0], r.inputs[0]); e = r.color_ramp.elements; e[0].position, e[1].position = .35, .65; e[0].color, e[1].color = linear(a), linear(b); return r.outputs[0], k.outputs[0]
def mixed(f, a, b): m = t.nodes.new('ShaderNodeMixRGB'); l.new(f, m.inputs[0]); l.new(a, m.inputs[1]); l.new(b, m.inputs[2]); return m.outputs[0]
c1, _ = noisy('#BBA57E', '#DCC9A5', .5); c2, _ = noisy('#5A5E34', '#9A8B5C', .3); c3, _ = noisy('#7D6C53', '#9C8A6D', .2); _, rough = noisy('#000000', '#FFFFFF', 1.7)
ad = t.nodes.new('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; l.new(rough, ad.inputs[0]); ad.inputs[1].default_value = 1.6; ad.inputs[2].default_value = -1.3
su = t.nodes.new('ShaderNodeMath'); su.operation = 'MULTIPLY_ADD'; l.new(sp.outputs[0], su.inputs[0]); su.inputs[1].default_value = 1.6; l.new(ad.outputs[0], su.inputs[2]); su.use_clamp = True
l.new(mixed(sp.outputs[1], mixed(su.outputs[0], c1, c2), c3), p.inputs['Base Color'])
def look_of(x, y): return cover(x, y), smooth(272, 300, out(x, y)), 0, 1
# The trench needs a finer grid than the dunes, so the middle is its own piece. Its edge follows the big one's, which leaves no gaps.
STEP, HOLE, FINE = S / N, 18, 6
def edge(x, y):
    if max(abs(x), abs(y)) < HOLE * STEP - .01: return ground(x, y)
    side = abs(abs(x) - HOLE * STEP) < .01; v = y if side else x; lo = math.floor(v / STEP + 1e-6) * STEP; f = (v - lo) / STEP
    ends = [ground(x, k) if side else ground(k, y) for k in (lo, lo + STEP)]; return ends[0] * (1 - f) + ends[1] * f
big = land(s, 'Dunes', S, N, ground, dune)
import bmesh; bm = bmesh.new(); bm.from_mesh(big.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if max(abs(c) for c in f.calc_center_median().xy) < HOLE * STEP], context='FACES'); bm.to_mesh(big.data); bm.free(); painted(big, look_of)
painted(land(s, 'Dunes near', 2 * HOLE * STEP, 2 * HOLE * FINE, edge, dune), look_of)
g = Build(s, 'Sea oats'); random.seed(3); blade = mottle(mat('Blade', '#7B7A45', 1), '#5E6636', '#A0935A', .2); oat = mat('Oat', '#C3A468', 1); n = 0
while n < 15000:
    a, d = random.uniform(0, 2 * math.pi), 22 + 190 * random.random() ** 1.7; x, y = d * math.cos(a), d * math.sin(a)
    if from_line(x, y, RX, RY) < 5 or from_fork(x, y) < 5 or random.random() > cover(x, y) ** 1.3: continue
    n += 1; z = ground(x, y) - .08; tall = random.uniform(.5, 1.1)
    for _ in range(4): t = random.uniform(0, math.pi); f = Vector((math.cos(t), math.sin(t), 0)) * .035; q = Vector((x + random.gauss(0, .14), y + random.gauss(0, .14), z)); g.hull([q - f, q + f, q + Vector((random.gauss(.18, .16), random.gauss(0, .16), tall * random.uniform(.7, 1.1)))], [(0, 1, 2)], blade)
    if random.random() < .22:
        q = Vector((x, y, z)); e = q + Vector((.22, 0, tall * 1.5)); f = Vector((.004, .009, 0)); g.hull([q - f, q + f, e], [(0, 1, 2)], oat)
        for j in range(4): c = e.lerp(e + Vector((.2, 0, -.02)), j / 3) - Vector((0, 0, .02 * j * j)); k = Vector((0, .02 + .008 * (j % 2), .012)); g.hull([c - k, c + k, c + Vector((.1, .015, -.07))], [(0, 1, 2)], oat)
g.done()
w = Build(s, 'Sand fence'); slat = mottle(mat('Slat', '#8F7E68', .95), '#7A6A56', '#A89880', 1.5); random.seed(5)
for x0, y0, x1, y1 in ((-40, 2, -72, 20), (34, -10, 66, 2), (30, 6, 74, 28)):
    L = math.hypot(x1 - x0, y1 - y0); m = int(L / .16); last = None
    for k in range(m):
        t = k / m; x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + math.sin(t * 9) * .5; z = ground(x, y); h = 1.15 + random.gauss(0, .04); lean = random.gauss(0, .03)
        if random.random() > .06: w.beam((x, y, z - .2), (x + lean, y + lean, z + h), .027, slat)
        if k % 16 == 0:
            w.beam((x, y + .06, z - .3), (x, y + .06, z + 1.35), .06, slat, 6); here = Vector((x, y, z))
            if last is not None: [w.beam(last + Vector((0, 0, u)), here + Vector((0, 0, u)), .008, seam, 3) for u in (.3, .95)]
            last = here
w.done()
tr = Build(s, 'Pines'); needles = mottle(mat('Needles', '#3E5230', 1), '#2F4327', '#5C6B3A', .3); bark = mottle(mat('Bark', '#6B5443', 1), '#523F33', '#83695A', 2, 8, .1, (1, 1, .3)); random.seed(12); n = 0
while n < 70:
    along, side = random.uniform(95, 200), random.choice((random.uniform(-150, -34), random.uniform(70, 170))); q = eye + away * along + right * side; x, y = q.x, q.y
    if far(x, y) < 55 or from_landing(x, y) < 40 or from_track(x, y) < 9 or math.hypot(x + 36, y - 44) < 19 or math.hypot(x - 25, y - 70) < 26: continue
    n += 1; h = random.uniform(9, 17); z = ground(x, y) - .3; top = Vector((x + random.gauss(.8, .5), y, z + h)); base = Vector((x, y, z)); tr.beam(base, top, .2 + h * .008, bark, 7, .07)
    for k in range(12):
        t = .42 + .58 * k / 11; c = base.lerp(top, t); a = k * 2.4 + random.random(); reach = (1.2 - t) * h * .3 + .5; tip = c + Vector((math.cos(a) * reach + .35, math.sin(a) * reach, random.uniform(.2, .8))); tr.beam(c, tip, .06, bark, 3, .02)
        for _ in range(60): u, v, l = random.uniform(0, 2 * math.pi), random.uniform(-.35, 1.2), random.uniform(.8, 1.5); d = Vector((math.cos(u) * math.cos(v), math.sin(u) * math.cos(v), math.sin(v) * .7)) * l; e = tip + Vector((random.gauss(0, .5), random.gauss(0, .5), random.gauss(0, .25))); f = d.cross(Vector((0, 0, 1))).normalized() * .22; tr.hull([e - f, e + f, e + d], [(0, 1, 2)], needles)
tr.done()
# About as tall as the one at Cape Hatteras, with its spiral.
lh = Build(s, 'Lighthouse'); q = eye + away * 205 + right * 45; H = (q.x, q.y, ground(q.x, q.y) - .5); lw, lb = mottle(mat('Lighthouse white', '#E8E4DA', .7), '#D8D3C8', '#F1EEE6', .4), mottle(mat('Lighthouse black', '#1C1D1F', .6), '#17181A', '#2A2B2E', .4); brick = mottle(mat('Brick', '#8A4A36', .85), '#76402F', '#9C5641', .8)
lh.lathe([(6.6, 0), (6.6, 2.6), (6.0, 3.0), (6.0, 6.6), (5.4, 7.0)], 8, brick, H, False); rows = 96
first = len(lh.v)
for j in range(rows + 1):
    for k in range(64): a = 2 * math.pi * (k / 64 - 1.5 * j / rows); rr = 4.7 - 1.9 * j / rows; lh.v.append((H[0] + rr * math.cos(a), H[1] + rr * math.sin(a), H[2] + 7 + 41 * j / rows))
for j in range(rows):
    for k in range(64): u = (k + 1) % 64; lh.face((first + j * 64 + k, first + j * 64 + u, first + (j + 1) * 64 + u, first + (j + 1) * 64 + k), lb if (k // 16) % 2 else lw, True)
lh.lathe([(2.9, 48), (4.1, 49.4), (4.1, 49.8), (2.3, 49.8), (2.3, 52.2), (3.1, 52.6), (3.1, 52.9), (1.9, 52.9)], 48, lb, H); lh.lathe([(1.75, 52.9), (1.75, 56)], 16, mat('Lantern', '#FFC98A', glow=2), H); lh.lathe([(2.0, 56), (1.5, 57.2), (.3, 58.4), (.05, 60)], 32, lb, H)
for z, r0 in ((50.9, 4.05), (53.9, 3.05)): lh.lathe([(r0, z), (r0, z + .08), (r0 - .06, z + .08), (r0 - .06, z)], 48, lb, H, cap=False)
for k in range(8): a = k * math.pi / 4; lh.beam((H[0] + 1.8 * math.cos(a), H[1] + 1.8 * math.sin(a), H[2] + 52.9), (H[0] + 1.8 * math.cos(a), H[1] + 1.8 * math.sin(a), H[2] + 56), .09, lb)
lh.done()

cream = mottle(mat('Cream paint', '#E9DFC8', .36), '#DDD2BA', '#F0E8D5', 1.1, 8, .02, (1, 1, .25)); orange = mottle(mat('Orange paint', '#C8431C', .38), '#B23A17', '#D35227', 1.4, 8, .02, (1, 1, .3)); redlead = mottle(mat('Red lead', '#8F3018', .62), '#74250F', '#A83E22', 1.1, 10, .06); brass = mottle(mat('Brass', '#B98A3E', .3, 1), '#A67A34', '#CC9C4C', 3); steel = mottle(mat('Bare steel', '#C4BFB6', .4, 1), '#ADA9A2', '#DAD5CB', 2.2, 8, .02, (1, 1, .2)); teal = mottle(mat('Teal paint', '#1E5F61', .42), '#195254', '#256F70', 1.5, 8, .02); warm = mat('Lit window', '#FF9A3D', glow=1.5); ribbed = mottle(mat('Ribbed steel', '#8FA09B', .45, .6), '#7D8F8A', '#A2B1AC', .5, 8)

def clouds(name, z, scale, lo, hi, color, power, stretch):
    b = Build(s, name); b.v = [(-26000, -2000, z), (26000, -2000, z), (26000, 42000, z), (-26000, 42000, z)]; m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; n = t.nodes; n.clear()
    out, mix, clear, glow = (n.new(k) for k in ('ShaderNodeOutputMaterial', 'ShaderNodeMixShader', 'ShaderNodeBsdfTransparent', 'ShaderNodeEmission')); glow.inputs[0].default_value = linear(color); glow.inputs[1].default_value = power
    co, mp, tx, r = (n.new(k) for k in ('ShaderNodeTexCoord', 'ShaderNodeMapping', 'ShaderNodeTexNoise', 'ShaderNodeValToRGB')); mp.inputs['Scale'].default_value = stretch; tx.inputs['Scale'].default_value = scale; tx.inputs['Detail'].default_value = 12; tx.inputs['Roughness'].default_value = .62
    e = r.color_ramp.elements; e[0].position, e[1].position = lo, hi; e[0].color = (0, 0, 0, 1); e[1].color = (.8, .8, .8, 1)
    for a, c in ((co.outputs['Object'], mp.inputs[0]), (mp.outputs[0], tx.inputs[0]), (tx.outputs[0], r.inputs[0]), (r.outputs[0], mix.inputs[0]), (clear.outputs[0], mix.inputs[1]), (glow.outputs[0], mix.inputs[2]), (mix.outputs[0], out.inputs[0])): t.links.new(a, c)
    m.surface_render_method = 'BLENDED'; b.face((0, 1, 2, 3), m); o = b.done(); o.visible_shadow = False
clouds('High cloud', 3600, .00045, .5, .72, '#FFD9BC', .62, (1, 3.2, 1)); clouds('Low cloud', 1900, .0011, .56, .74, '#E9A98C', .5, (1, 2.6, 1))

p = Build(s, 'Pad'); RIM, PIT, OPEN = 19, 1.35, 9
def block(b, quad, z0, z1, m):
    """A solid piece with straight sides. z1 can be one height or one for each corner."""
    top = z1 if hasattr(z1, '__len__') else [z1] * 4; b.hull([(q.x, q.y, z0) for q in quad] + [(q.x, q.y, h) for q, h in zip(quad, top)], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)
def spoke(turn, r): return trench(r * math.cos(turn), r * math.sin(turn))
def open_at(turn, r): return r * math.cos(turn) > OPEN and abs(r * math.sin(turn)) < HALF
near_cut, far_cut = math.asin(HALF / RIM), math.atan2(HALF, OPEN)
turns = sorted({round(v, 6) for v in [2 * math.pi * k / 96 - math.pi for k in range(97)] + [c * k for c in (near_cut, far_cut) for k in (-1, 1)]})
for t0, t1 in zip(turns, turns[1:]):
    c = abs(t0 + t1) / 2; pieces = [[(PIT, PIT), (RIM, RIM)]]
    if c < far_cut: pieces = [[(PIT, PIT), (OPEN / math.cos(t0), OPEN / math.cos(t1))]]
    if near_cut < c < far_cut: pieces.append([(HALF / abs(math.sin(t0)), HALF / abs(math.sin(t1))), (RIM, RIM)])
    for (i0, i1), (o0, o1) in pieces: block(p, [spoke(t0, i0), spoke(t0, o0), spoke(t1, o1), spoke(t1, i1)], -.7, .16, conc)
    if c > near_cut: block(p, [spoke(t0, RIM - .5), spoke(t0, RIM), spoke(t1, RIM), spoke(t1, RIM - .5)], -4, -.7, conc)
def ring(r0, r1, z, m, n=96):
    for k in range(n):
        t0, t1 = 2 * math.pi * k / n - math.pi, 2 * math.pi * (k + 1) / n - math.pi
        if not (open_at(t0, r1) or open_at(t1, r1)): block(p, [spoke(t0, r0), spoke(t0, r1), spoke(t1, r1), spoke(t1, r0)], .15, z, m)
ring(1.2, 1.55, .18, metal); ring(1.5, 5.4, .17, dark); ring(6.6, 7.0, .175, orange); ring(8.5, 8.57, .175, dark); ring(13.8, 13.87, .175, dark)
for k in range(16):
    a = 2 * math.pi * (k + .5) / 16
    if min(a, 2 * math.pi - a) > .25: p.beam(spoke(a, 5.5) + Vector((0, 0, .165)), spoke(a, 18.6) + Vector((0, 0, .165)), .022, dark)
p.box((RX * 110 / 202, RY * 110 / 202, -1), (184, 7.5, 1.02), road, ROAD)
way = FORK_END - FORK; p.box((*(FORK + FORK_END) / 2, -1), (way.length + 6, 6.5, 1.07), road, math.atan2(way.y, way.x))
for k in range(20):
    a = 2 * math.pi * (k + .5) / 20
    if min(a, 2 * math.pi - a) < .2: continue
    q = spoke(a, 18); p.lathe([(.2, .1), (.2, .32), (.13, .36)], 16, orange, q); p.ball((q.x, q.y, .42), .13, warm, 12, 6)
# The trench: walls, a floor, and a ramp under the engines that turns the flame.
for side in (-1, 1):
    block(p, [trench(-2.6, side * HALF), trench(MOUTH, side * HALF), trench(MOUTH, side * (HALF + .5)), trench(-2.6, side * (HALF + .5))], -4, -.02, dark)
    block(p, [trench(MOUTH - .1, side * HALF), trench(33, side * (HALF + 2.6)), trench(33, side * (HALF + 3.1)), trench(MOUTH - .1, side * (HALF + .5))], -4, [.1, -2.5, -2.5, .1], conc)
    p.beam(trench(OPEN, side * (HALF + .12), .2), trench(MOUTH, side * (HALF + .12), .2), .07, yellow, 8)
block(p, [trench(-2.6, -HALF), trench(34, -HALF - 2.7), trench(34, HALF + 2.7), trench(-2.6, HALF)], -4.2, -DEEP, dark)
curve = [(-2.6 + 5.4 * u, -DEEP + 2.5 * (1 - u) ** 2) for u in [k / 12 for k in range(13)]]; p.slab(curve + [(2.8, -4), (-2.6, -4)], 2 * HALF, metal, lambda q: trench(q.x, q.y, q.z))
block(p, [trench(OPEN - .25, -HALF), trench(OPEN + .02, -HALF), trench(OPEN + .02, HALF), trench(OPEN - .25, HALF)], -.9, .2, yellow)
p.done()

# The deluge: a stack on each side of the rocket pours water onto the pad. LaunchPad.cs has the lip's place, height and width too.
LIP, LIP_UP, LIP_WIDE = 8.2, 5.6, 2.5
D2 = Build(s, 'Water stacks')
for turn in (0, 180):
    a = math.radians(turn - 247.3); at = lambda u, v, z=0, a=a: Vector((u * math.cos(a) - v * math.sin(a), u * math.sin(a) + v * math.cos(a), z))
    def piece(u0, u1, v, z0, z1, m): block(D2, [at(u0, -v), at(u1, -v), at(u1, v), at(u0, v)], z0, z1, m)
    piece(8.5, 11.0, 1.75, .1, .95, conc); piece(8.42, 11.08, 1.83, .8, .97, yellow)
    for v in (-1.5, 1.5):
        for u in (8.8, 10.7): D2.box(at(u, v, .95), (.22, .22, 5.3), paint, a)
        for z in (2.5, 4.1, 6.15): D2.beam(at(8.8, v, z), at(10.7, v, z), .08, paint)
        D2.beam(at(8.8, v, .95), at(10.7, v, 2.5), .05, paint); D2.beam(at(10.7, v, 2.5), at(8.8, v, 4.1), .05, paint); D2.beam(at(8.8, v, 4.1), at(10.7, v, 6.15), .05, paint)
    for u in (8.8, 10.7): D2.beam(at(u, -1.5, 6.15), at(u, 1.5, 6.15), .08, paint)
    for z in (2.5, 4.1): D2.beam(at(10.7, -1.5, z), at(10.7, 1.5, z), .08, paint)
    for v in (-.62, .62):
        bend = [at(10.0, v, .95), at(10.0, v, 4.9)] + [at(10.0 - .72 * (1 - math.cos(c)), v, 4.9 + .72 * math.sin(c)) for c in [math.pi / 2 * k / 8 for k in range(1, 9)]]
        for q0, q1 in zip(bend, bend[1:]): D2.beam(q0, q1, .36, white, 24)
        for q in bend[2:-1]: D2.ball(q, .36, white, 24, 12)
        for z in (1.5, 3.2): D2.lathe([(.46, z - .06), (.46, z + .06)], 24, metal, at(10.0, v))
        D2.beam(at(10.0, v, 1.25), at(12.0, v, 1.25), .3, white, 20); D2.ball(at(12.0, v, 1.25), .3, white, 20, 10); D2.beam(at(12.0, v, 1.25), at(12.0, v, .1), .3, white, 20); D2.lathe([(.42, .15), (.42, .3)], 24, metal, at(12.0, v))
    # Round pipes in, one wide flat mouth out.
    back, front = [at(9.4, -1.05), at(9.4, 1.05)], [at(LIP, -LIP_WIDE / 2), at(LIP, LIP_WIDE / 2)]
    def mouth(back, front, b0, b1, f0, f1, m): D2.hull([(q.x, q.y, z) for (l, r), z0, z1 in ((back, b0, b1), (front, f0, f1)) for q, z in ((l, z0), (r, z0), (r, z1), (l, z1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)
    mouth(back, front, 5.24, 6.0, LIP_UP - .14, LIP_UP + .16, white); mouth([at(LIP + .3, -LIP_WIDE / 2 - .03), at(LIP + .3, LIP_WIDE / 2 + .03)], [at(LIP - .02, -LIP_WIDE / 2 - .05), at(LIP - .02, LIP_WIDE / 2 + .05)], LIP_UP - .22, LIP_UP + .28, LIP_UP - .18, LIP_UP + .2, orange)
D2.done()

W = Build(s, 'Water tanks')
for x, y in ((-31, -1.5), (-33.5, 5)):
    W.lathe([(2.9, -1), (2.9, .35)], 48, conc, (x, y, 0)); W.lathe([(2.45, .35), (2.5, .45), (2.5, 8.6)] + [(2.5 * math.cos(math.pi / 2 * k / 10) + .01, 8.6 + 1.1 * math.sin(math.pi / 2 * k / 10)) for k in range(1, 11)], 64, white, (x, y, 0)); W.lathe([(2.53, 7.4), (2.53, 8.1)], 64, orange, (x, y, 0), cap=False)
    for u in (-.25, .25): W.beam((x + 2.62, y + u, .4), (x + 2.62, y + u, 9), .03, metal, 6)
    for k in range(20): W.beam((x + 2.62, y - .25, .7 + k * .42), (x + 2.62, y + .25, .7 + k * .42), .02, metal, 4)
W.beam((-33.5, 5, .7), (-31, -1.5, .7), .3, white, 20); W.beam((-31, -1.5, .7), (-19.3, -1.5, .7), .3, white, 20); W.ball((-19.3, -1.5, .7), .3, white, 20, 10); W.beam((-19.3, -1.5, .7), (-18.4, -1.5, -.6), .3, white, 20)
for x in (-27, -23, -20): W.box((x, -1.5, -.6), (.3, .9, 1.1), conc)
W.done()

G = Build(s, 'Landing pad'); LZ = -150 ** 2 / 1274200; at = (LX, LY, LZ)
G.lathe([(17, -1.5), (17, .1), (16.8, .17), (.01, .17)], 96, conc, at)
for r0, r1, m in ((14.6, 15.2, white), (9.4, 10.2, orange), (3.4, 4.0, white)): G.lathe([(r0, .165), (r1, .165), (r1, .182), (r0, .182), (r0, .165)], 96, m, at, cap=False)
G.lathe([(.01, .165), (2.4, .165), (2.4, .178), (.01, .178)], 48, dark, at, cap=False)
for k in range(4): a = math.pi / 2 * k + WAY; G.box((LX + 7.0 * math.cos(a), LY + 7.0 * math.sin(a), LZ + .1), (4.4, .6, .08), white, a)
for k in range(16): a = 2 * math.pi * (k + .5) / 16; q = (LX + 16.2 * math.cos(a), LY + 16.2 * math.sin(a), LZ); G.lathe([(.2, .1), (.2, .32), (.13, .36)], 16, orange, q); G.ball((q[0], q[1], q[2] + .42), .13, warm, 12, 6)
mid = Vector((LX, LY, 0)) / 2; G.box((mid.x, mid.y, -.9), (150 - 17 - RIM + 1, 4.2, .99), road, math.atan2(LY, LX))
G.done()

T = Build(s, 'Tower'); X, Y = -10.9, 5.4
truss(T, (X, Y), 4.4, .12, 26.4, 3.285, .15, redlead, 2.5)
for j in range(1, 8): z = .12 + 3.285 * j; w = 4.4 - 1.9 * j / 8; T.box((X, Y, z - .05), (w, w, .08), redlead)
for z in (6.69, 16.55):
    w = 4.4 - 1.9 * (z - .12) / 26.28; T.lathe([(w * .72, z), (w * .8, z + .1), (w * .8, z + .22), (w * .7, z + .26)], 64, cream, (X, Y, 0)); T.lathe([(w * .78, z + 1.2), (w * .78, z + 1.26), (w * .765, z + 1.26), (w * .765, z + 1.2)], 64, brass, (X, Y, 0), cap=False)
    for k in range(16): a = 2 * math.pi * k / 16; T.beam((X + w * .772 * math.cos(a), Y + w * .772 * math.sin(a), z + .2), (X + w * .772 * math.cos(a), Y + w * .772 * math.sin(a), z + 1.2), .022, brass, 6)
for i in range(3): T.beam((X + 1.9 - .3 * i, Y - 2.15, .2), (X + 1.1 - .3 * i, Y - 1.45, 19), .06, steel, 10)
T.lathe([(1.0, 26.2), (3.3, 26.9), (3.5, 27.1), (3.3, 27.3)], 96, cream, (X, Y, 0)); T.lathe([(3.02, 27.3), (3.2, 28.6)], 48, mat('Tower glass', '#0E1A1E', .06), (X, Y, 0), False); T.lathe([(2.2, 27.35), (2.2, 28.55)], 32, warm, (X, Y, 0))
for k in range(24): a = 2 * math.pi * k / 24; T.beam((X + 3.05 * math.cos(a), Y + 3.05 * math.sin(a), 27.3), (X + 3.23 * math.cos(a), Y + 3.23 * math.sin(a), 28.6), .05, cream, 6); a += .13; T.beam((X + 3.07 * math.cos(a), Y + 3.07 * math.sin(a), 27.5), (X + 3.2 * math.cos(a), Y + 3.2 * math.sin(a), 28.4), .15, warm)
T.lathe([(3.45, 28.6), (3.6, 28.72), (3.4, 28.9), (1.6, 29.45), (.5, 29.75), (.3, 30.1)], 96, orange, (X, Y, 0)); T.ball((X, Y, 30.4), .42, brass, 32, 16); T.beam((X, Y, 30.7), (X, Y, 35), .07, brass, 10, .02)
T.done()
for name, z in (('Arm low', 6.69), ('Arm high', 16.55)):
    A = Build(s, name); a, e = Vector((0, 0, z + .45)), Vector((-R - .12 - X, -Y, z + .45)); e -= (e - a).normalized() * .0
    for up in (0, .75): A.beam(a + Vector((0, 0, up)), e + Vector((0, 0, up * .5)), .09, cream, 10)
    for q in range(10): u, v = a.lerp(e, q / 10), a.lerp(e, (q + 1) / 10); A.beam(u + Vector((0, 0, .75 * (1 - q / 20))), v, .04, cream, 6)
    A.beam(e - Vector((.1, 0, .25)), e + Vector((.02, 0, .65)), .2, orange, 16); prev = a - Vector((0, 0, .15))
    for q in range(1, 25): u = q / 24; pt = a.lerp(e, u) - Vector((0, 0, .15 + 3.4 * u * (1 - u))); A.beam(prev, pt, .07, black, 8); prev = pt
    A.lathe([(.25, z), (.25, z + 1.5)], 24, orange); o = A.done(); o.location = (X, Y, 0)

K = Build(s, 'Posts')
for k in range(4): a = k * math.pi / 2; K.lathe([(.2, .1), (.2, .3), (.13, .4)], 16, redlead, (1.75 * math.cos(a), 1.75 * math.sin(a), 0)); K.beam((1.75 * math.cos(a), 1.75 * math.sin(a), .2), (.86 * math.cos(a), .86 * math.sin(a), BASE + 1.1), .11, redlead, 10, .07); K.beam((1.05 * math.cos(a), 1.05 * math.sin(a), BASE + 1.0), (.8 * math.cos(a), .8 * math.sin(a), BASE + 1.0), .09, brass, 12)
K.done()
K = Build(s, 'Posts wide')  # For the 4.6 m rocket, which is held higher up.
for k in range(4):
    a = k * math.pi / 2; q = lambda r, z: (r * math.cos(a), r * math.sin(a), z); K.lathe([(.42, .1), (.42, .34), (.28, .5)], 20, redlead, q(4.3, 0)); K.beam(q(4.3, .3), q(2.95, BASE + 2.3), .24, redlead, 12, .16)
    K.beam(q(3.02, BASE + 2.4), q(2.64, BASE + 2.4), .17, brass, 16); K.beam(q(4.9, .2), q(3.3, BASE + 1.75), .09, steel, 10)
K.done()

h = Build(s, 'Buildings'); D = Vector((-36, 44, 0))
h.lathe([(11.5, -1), (11.5, 1.6), (11.0, 1.8)], 96, conc, D); h.lathe([(10.2, 1.8), (10.2, 3.3)], 96, mat('Dome glass', '#0E1A1E', .06), D); h.lathe([(9.6, 1.8), (9.6, 3.2)], 64, warm, D)
for k in range(48): a = 2 * math.pi * k / 48; h.beam((D.x + 10.25 * math.cos(a), D.y + 10.25 * math.sin(a), 1.7), (D.x + 10.25 * math.cos(a), D.y + 10.25 * math.sin(a), 3.4), .1, cream, 6); a += .065; h.box((D.x + 10.23 * math.cos(a), D.y + 10.23 * math.sin(a), 2.0), (.04, .95, 1.1), warm, a)
h.lathe([(11.4, 3.3), (11.5, 3.5), (11.2, 3.7)] + [(10.9 * math.cos(math.pi / 2 * j / 16) + .01, 3.7 + 4.6 * math.sin(math.pi / 2 * j / 16)) for j in range(17)], 96, cream, D); h.lathe([(.5, 8.2), (.12, 9.6), (.03, 14)], 16, brass, D)
arch = [(9.5 * math.cos(math.pi * k / 40), 8.0 * math.sin(math.pi * k / 40)) for k in range(41)]; put = lambda q: (25 + q.x * .9 - q.y * .35, 62 + q.y * .9 + q.x * .35, q.z - .3)
for i in range(30): u = 1 + (.012 if i % 2 else 0); h.slab([(x * u, z * u) for x, z in arch], 1.0, ribbed, lambda q, i=i: put(Vector((q.x, q.y + i - 14, q.z))))
h.slab([(x * 1.05, z * 1.05) for x, z in arch], .7, orange, lambda q: put(Vector((q.x, q.y - 14.9, q.z)))); h.slab([(x * .97, z * .97) for x, z in arch], .8, teal, lambda q: put(Vector((q.x, q.y - 15.0, q.z)))); h.slab([(-5, 0), (5, 0), (5, 5.6), (-5, 5.6)], .9, warm, lambda q: put(Vector((q.x, q.y - 15.05, q.z))))
for i in range(-2, 3): h.slab([(i * 2.4 - .12, 0), (i * 2.4 + .12, 0), (i * 2.4 + .12, 5.7), (i * 2.4 - .12, 5.7)], 1.1, teal, lambda q: put(Vector((q.x, q.y - 15.05, q.z))))
for x, y in ((29, 24), (37, 28)):
    h.ball((x, y, 5.2), 3.3, cream, 64, 32); h.lathe([(3.34, 5.0), (3.34, 5.4)], 64, orange, (x, y, 0), cap=False)
    for k in range(6): a = 1.05 * k; h.beam((x + 3.6 * math.cos(a), y + 3.6 * math.sin(a), -.2), (x + 2.9 * math.cos(a), y + 2.9 * math.sin(a), 4.2), .12, paint, 10)
for x, y in ((-19.5, -14), (-4, 22.5)): h.beam((x, y, 0), (x, y, 8), .11, cream, 12, .06); h.lathe([(.12, 8.0), (.75, 8.2), (.78, 8.28), (.2, 8.6)], 32, orange, (x, y, 0)); h.lathe([(.6, 8.1), (.6, 8.18)], 24, warm, (x, y, 0))
h.done()
v = Build(s, 'Truck'); vx, vy, an = -20, 30, .5; tyre, chrome = mat('Tyre', '#141414', .9), mat('Chrome', '#D5D5D5', .12, 1); at = lambda x, y, z: (vx + x * math.cos(an) - y * math.sin(an), vy + x * math.sin(an) + y * math.cos(an), z)
side = [(-2.5, .55), (2.45, .55), (2.5, .95), (2.3, 1.2), (1.1, 1.28), (.75, 1.95), (-.45, 2.0), (-.6, 1.3), (-2.5, 1.25)]; v.slab(side, 1.75, teal, lambda q: at(q.x, q.y, q.z)); v.slab([(-2.45, 1.2), (-.68, 1.25), (-.68, 1.32), (-2.45, 1.27)], 1.5, black, lambda q: at(q.x, q.y, q.z))
v.slab([(.98, 1.33), (.7, 1.88), (-.38, 1.9), (-.45, 1.35)], 1.78, mat('Truck glass', '#0F1719', .06), lambda q: at(q.x, q.y, q.z)); v.slab([(.8, 1.93), (-.5, 1.98), (-.5, 2.06), (.7, 2.04)], 1.72, cream, lambda q: at(q.x, q.y, q.z)); v.slab([(-2.5, .9), (2.5, .9), (2.5, .97), (-2.5, .97)], 1.79, chrome, lambda q: at(q.x, q.y, q.z))
for x in (2.55, -2.55): v.beam(at(x, -.92, .62), at(x, .92, .62), .09, chrome, 12)
for y in (-.62, .62): v.beam(at(2.38, y, 1.02), at(2.53, y, 1.02), .13, warm, 16)
for x in (-1.6, 1.6):
    for y in (-.8, .8): v.beam(at(x, y - .13, .56), at(x, y + .13, .56), .41, tyre, 28); v.beam(at(x, y - .15, .56), at(x, y + .15, .56), .2, chrome, 20)
v.done(.05)
f = Build(s, 'People'); suit, hat = mat('Coverall', '#E8E1D0', .8), mat('Hard hat', '#C8431C', .35); person(f, (-23.5, 27.6, 0), suit, hat); person(f, (-22.6, 28.0, 0), mat('Coverall teal', '#26595B', .85), hat); f.done()
exec(open(ROOT + 'art/outer-banks/parts.py').read())
