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
k.sun_elevation = math.radians(6); k.sun_rotation = math.radians(232); k.sun_disc = False
t.links.new(k.outputs[0], bg.inputs['Color']); bg.inputs['Strength'].default_value = .16
el, ro = math.radians(13), math.radians(232)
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
def ground(x, y):
    n1, n2 = noise.noise(Vector((x * .017, y * .026, 3))), noise.noise(Vector((x * .06, y * .08, 9)))
    dune = max(0, .35 + n1 * 1.3) * 4.2 + n2 * .7
    near = smooth(24, 60, far(x, y)); road = smooth(5, 16, abs(x - 3)) if y < 0 else 1
    line = smooth(150, 185, out(x, y)) * (1 - smooth(215, 250, out(x, y))) * (2.4 + 4.5 * n1)
    beach = smooth(235, 330, out(x, y))
    return -.12 + near * road * dune * (1 - smooth(200, 250, out(x, y))) * .62 + line - beach * 5.2
def cover(x, y):
    """How much grows here, from 0 on bare sand to 1."""
    v = .5 + noise.noise(Vector((x * .045, y * .06, 21))) * 1.1 + noise.noise(Vector((x * .2, y * .2, 5))) * .5; return min(1, max(0, v)) * (1 - smooth(225, 240, out(x, y))) * smooth(21, 26, far(x, y))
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
painted(land(s, 'Dunes', S, N, ground, dune), lambda x, y: (cover(x, y), smooth(272, 300, out(x, y)), 0, 1)); land(s, 'Sea', 24000, 2, lambda x, y: -3.6, sea)
foam = mat('Foam', '#F2EEE4', .8); b = Build(s, 'Surf')
for row, w in ((318, 1.6), (331, 2.6), (352, 1.4)):
    for k in range(-150, 150):
        q = lambda t, e: eye + away * (row + e + 5 * noise.noise(Vector((t * .11, row, 0)))) + right * t * 5; h = w * (.5 + abs(noise.noise(Vector((k * .23, row, 4)))) * 1.6); a, c, d, e = q(k, 0), q(k + 1, 0), q(k + 1, h * 2), q(k, h * 2)
        for v in (a, c, d, e): v.z = -3.45
        b.hull([a, c, d, e], [(0, 1, 2, 3)], foam)
b.done()
g = Build(s, 'Sea oats'); random.seed(3); blade = mottle(mat('Blade', '#7B7A45', 1), '#5E6636', '#A0935A', .2); oat = mat('Oat', '#C3A468', 1); n = 0
while n < 15000:
    a, d = random.uniform(0, 2 * math.pi), 22 + 190 * random.random() ** 1.7; x, y = d * math.cos(a), d * math.sin(a)
    if abs(x - 3) < 5 and y < 0 or random.random() > cover(x, y) ** 1.3: continue
    n += 1; z = ground(x, y) - .08; tall = random.uniform(.5, 1.1)
    for _ in range(4): t = random.uniform(0, math.pi); f = Vector((math.cos(t), math.sin(t), 0)) * .035; q = Vector((x + random.gauss(0, .14), y + random.gauss(0, .14), z)); g.hull([q - f, q + f, q + Vector((random.gauss(.18, .16), random.gauss(0, .16), tall * random.uniform(.7, 1.1)))], [(0, 1, 2)], blade)
    if random.random() < .22:
        q = Vector((x, y, z)); e = q + Vector((.22, 0, tall * 1.5)); f = Vector((.004, .009, 0)); g.hull([q - f, q + f, e], [(0, 1, 2)], oat)
        for j in range(4): c = e.lerp(e + Vector((.2, 0, -.02)), j / 3) - Vector((0, 0, .02 * j * j)); k = Vector((0, .02 + .008 * (j % 2), .012)); g.hull([c - k, c + k, c + Vector((.1, .015, -.07))], [(0, 1, 2)], oat)
g.done()
w = Build(s, 'Sand fence'); slat = mottle(mat('Slat', '#8F7E68', .95), '#7A6A56', '#A89880', 1.5); random.seed(5)
for x0, y0, x1, y1 in ((-24, -14, -58, 6), (22, -17, 60, -6), (30, 2, 74, 26)):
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
    if far(x, y) < 55 or math.hypot(x + 36, y - 44) < 19 or math.hypot(x - 25, y - 70) < 26: continue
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

p = Build(s, 'Pad')
p.lathe([(19, -1), (19, .1), (18.7, .16)], 96, conc); p.box((3, -110, -1), (7.5, 184, 1.02), road)
for q in (8.5, 13.8): p.lathe([(q, .15), (q, .175), (q + .07, .175), (q + .07, .15)], 96, dark, cap=False)
for k in range(16): a = 2 * math.pi * k / 16; p.beam((3.4 * math.cos(a), 3.4 * math.sin(a), .165), (18.6 * math.cos(a), 18.6 * math.sin(a), .165), .022, dark)
p.lathe([(7.0, .16), (7.0, .185)], 96, orange); p.lathe([(6.6, .18), (6.6, .2)], 96, conc); p.lathe([(5.4, .19), (5.4, .21)], 64, dark)
p.lathe([(3.4, .16), (2.9, .75), (1.6, 1.45), (1.25, 2.0), (1.5, BASE)], 64, mat('Mount', '#5A6165', .4, .7)); p.lathe([(1.54, BASE - .22), (1.54, BASE - .06)], 64, brass)
for k in range(20):
    a = 2 * math.pi * (k + .5) / 20; q = (18.0 * math.cos(a), 18.0 * math.sin(a), 0); p.lathe([(.2, .1), (.2, .32), (.13, .36)], 16, orange, q); p.ball((q[0], q[1], .42), .13, warm, 12, 6)
for i in range(3): p.beam((-6, -1.2 - i * .4, .4), (-30, -5 - i * .4, .4), .13, rust, 12)
p.done()

T = Build(s, 'Tower'); X, Y = -6.4, 3.2
truss(T, (X, Y), 4.4, .12, 26.4, 3.285, .15, redlead, 2.5)
for j in range(1, 8): z = .12 + 3.285 * j; w = 4.4 - 1.9 * j / 8; T.box((X, Y, z - .05), (w, w, .08), redlead)
for z in (9.98, 19.84):
    w = 4.4 - 1.9 * (z - .12) / 26.28; T.lathe([(w * .72, z), (w * .8, z + .1), (w * .8, z + .22), (w * .7, z + .26)], 64, cream, (X, Y, 0)); T.lathe([(w * .78, z + 1.2), (w * .78, z + 1.26), (w * .765, z + 1.26), (w * .765, z + 1.2)], 64, brass, (X, Y, 0), cap=False)
    for k in range(16): a = 2 * math.pi * k / 16; T.beam((X + w * .772 * math.cos(a), Y + w * .772 * math.sin(a), z + .2), (X + w * .772 * math.cos(a), Y + w * .772 * math.sin(a), z + 1.2), .022, brass, 6)
    a, e = Vector((X + 1.2, Y - .7, z + .45)), Vector((-R - .12, .3, z + .45))
    for up in (0, .75): T.beam(a + Vector((0, 0, up)), e + Vector((0, 0, up * .5)), .09, cream, 10)
    for q in range(6): u, v = a.lerp(e, q / 6), a.lerp(e, (q + 1) / 6); T.beam(u + Vector((0, 0, .75 * (1 - q / 12))), v, .04, cream, 6)
    T.beam(e - Vector((.1, 0, .25)), e + Vector((.02, 0, .65)), .2, orange, 16)
    prev = a - Vector((0, 0, .15))
    for q in range(1, 15): u = q / 14; pt = a.lerp(e, u) - Vector((0, 0, .15 + 3.4 * u * (1 - u))); T.beam(prev, pt, .07, black, 8); prev = pt
for i in range(3): T.beam((X + 1.9 - .3 * i, Y - 2.15, .2), (X + 1.1 - .3 * i, Y - 1.45, 19), .06, steel, 10)
T.lathe([(1.0, 26.2), (3.3, 26.9), (3.5, 27.1), (3.3, 27.3)], 96, cream, (X, Y, 0)); T.lathe([(3.02, 27.3), (3.2, 28.6)], 48, mat('Tower glass', '#0E1A1E', .06), (X, Y, 0), False); T.lathe([(2.2, 27.35), (2.2, 28.55)], 32, warm, (X, Y, 0))
for k in range(24): a = 2 * math.pi * k / 24; T.beam((X + 3.05 * math.cos(a), Y + 3.05 * math.sin(a), 27.3), (X + 3.23 * math.cos(a), Y + 3.23 * math.sin(a), 28.6), .05, cream, 6); a += .13; T.beam((X + 3.07 * math.cos(a), Y + 3.07 * math.sin(a), 27.5), (X + 3.2 * math.cos(a), Y + 3.2 * math.sin(a), 28.4), .15, warm)
T.lathe([(3.45, 28.6), (3.6, 28.72), (3.4, 28.9), (1.6, 29.45), (.5, 29.75), (.3, 30.1)], 96, orange, (X, Y, 0)); T.ball((X, Y, 30.4), .42, brass, 32, 16); T.beam((X, Y, 30.7), (X, Y, 35), .07, brass, 10, .02)
T.done()

r = Build(s, 'Rocket'); B = (0, 0, BASE); C = lambda z0, z1, m, g=0: r.lathe([(R + g, z0), (R + g, z1)], 128, m, B)
for i in range(9):
    a = 2 * math.pi * i / 8; q = (0, 0) if i == 8 else (.53 * math.cos(a), .53 * math.sin(a)); r.lathe([(.2, -.35), (.17, -.15), (.1, .15), (.08, .3)], 24, bell, (q[0], q[1], BASE), cap=False)
C(.15, TANKS, black); C(TANKS, 3.4, orange); C(3.4, 3.55, brass, .012); C(3.55, 7.9, steel); C(7.9, 12.5, cream)
r.lathe([(R, 12.5 + .6 * j) for j in range(4)], 128, lambda k, j: black if (k // 16 + j) % 2 else cream, B)
C(PROBE, DECOUPLER, brass, .02); r.lathe([(R + (.012 if j % 2 else 0), DECOUPLER + (TANK2 - DECOUPLER) * j / 40) for j in range(41)], 128, steel, B); C(TANK2, GUIDE, cream); C(GUIDE, SHELL, black, .005)
q = nose(R + .02, 24, 1.8); r.lathe(q[:11], 128, cream, B); r.lathe(q[10:], 128, orange, B); r.lathe([(.05, TOP - .12), (.012, TOP + 1.1)], 16, brass, B)
for z in (1.51, 5.7, 7.9, 10.2, 12.5, TANK2, 17.7, SHELL + .03, 20.5): r.lathe([(R + .022, z), (R + .022, z + .022)], 128, seam, B, cap=False)
for k in range(56):
    a = 2 * math.pi * k / 56
    for z in (3.75, 5.55, 7.75): r.box(((R + .003) * math.cos(a), (R + .003) * math.sin(a), BASE + z), (.012, .025, .025), seam, a)
r.box((R * math.cos(-1.95), R * math.sin(-1.95), BASE + 1.7), (.14, .18, 10.6), cream, -1.95)
for put in around(4, -.375):
    r.slab([(R - .03, 5.3), (R + .22, 4.3), (R + .8, 2.5), (R + 1.2, .6), (R + 1.28, -.35), (R + 1.02, -.35), (R + .65, .85), (R - .03, 1.55)], .13, cream, put); r.slab([(R + 1.03, 1.45), (R + 1.2, .6), (R + 1.28, -.35), (R + 1.02, -.35), (R + .85, .2)], .145, orange, put)
    r.beam(put(Vector((R + 1.15, 0, -.35))), put(Vector((R + 1.15, 0, -.62))), .1, steel, 12); r.beam(put(Vector((R + 1.15, 0, -.7))), put(Vector((R + 1.15, 0, -.62))), .3, steel, 24)
for put in around(4, .41):
    for i in range(6): r.beam(put(Vector((R + .1, -.4 + i * .16, 12.75))), put(Vector((R + .1, -.4 + i * .16, 13.95))), .022, brass); r.beam(put(Vector((R + .1, -.4, 12.75 + i * .24))), put(Vector((R + .1, .4, 12.75 + i * .24))), .022, brass)
r.done()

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
for x, y in ((-21, -11), (21, 8)): h.beam((x, y, 0), (x, y, 8), .11, cream, 12, .06); h.lathe([(.12, 8.0), (.75, 8.2), (.78, 8.28), (.2, 8.6)], 32, orange, (x, y, 0)); h.lathe([(.6, 8.1), (.6, 8.18)], 24, warm, (x, y, 0))
h.done()
v = Build(s, 'Truck'); vx, vy, an = 10.6, -9.2, .5; tyre, chrome = mat('Tyre', '#141414', .9), mat('Chrome', '#D5D5D5', .12, 1); at = lambda x, y, z: (vx + x * math.cos(an) - y * math.sin(an), vy + x * math.sin(an) + y * math.cos(an), z)
side = [(-2.5, .55), (2.45, .55), (2.5, .95), (2.3, 1.2), (1.1, 1.28), (.75, 1.95), (-.45, 2.0), (-.6, 1.3), (-2.5, 1.25)]; v.slab(side, 1.75, teal, lambda q: at(q.x, q.y, q.z)); v.slab([(-2.45, 1.2), (-.68, 1.25), (-.68, 1.32), (-2.45, 1.27)], 1.5, black, lambda q: at(q.x, q.y, q.z))
v.slab([(.98, 1.33), (.7, 1.88), (-.38, 1.9), (-.45, 1.35)], 1.78, mat('Truck glass', '#0F1719', .06), lambda q: at(q.x, q.y, q.z)); v.slab([(.8, 1.93), (-.5, 1.98), (-.5, 2.06), (.7, 2.04)], 1.72, cream, lambda q: at(q.x, q.y, q.z)); v.slab([(-2.5, .9), (2.5, .9), (2.5, .97), (-2.5, .97)], 1.79, chrome, lambda q: at(q.x, q.y, q.z))
for x in (2.55, -2.55): v.beam(at(x, -.92, .62), at(x, .92, .62), .09, chrome, 12)
for y in (-.62, .62): v.beam(at(2.38, y, 1.02), at(2.53, y, 1.02), .13, warm, 16)
for x in (-1.6, 1.6):
    for y in (-.8, .8): v.beam(at(x, y - .13, .56), at(x, y + .13, .56), .41, tyre, 28); v.beam(at(x, y - .15, .56), at(x, y + .15, .56), .2, chrome, 20)
v.done(.05)
f = Build(s, 'People'); suit, hat = mat('Coverall', '#E8E1D0', .8), mat('Hard hat', '#C8431C', .35); person(f, (5.6, -9.4, .17), suit, hat); person(f, (6.5, -9.0, .17), mat('Coverall teal', '#26595B', .85), hat); f.done()
shoot(s, 'outer-banks')

dg = bpy.context.evaluated_depsgraph_get(); total = 0
for o in s.collection.all_objects:
    if o.type == 'MESH': k = sum(len(p.vertices) - 2 for p in o.data.polygons); total += k; print(o.name, k)
print('triangles before bevels', total, 'materials', len({m.material.name for o in s.collection.all_objects for m in o.material_slots}))

bpy.context.window_manager.windows[0].scene = s

import json
json.dump(list(MADE.values()), open(OUT + 'materials.json', 'w'), indent=1)
