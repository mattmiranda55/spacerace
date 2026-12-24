"""The cabin's walls, ceiling, windows, lamps and floor."""
WALL = [(1.12, .0), (1.24, .025), (1.46, .13), (1.66, .33), (1.77, .6), (1.79, .86), (1.73, 1.12), (1.59, 1.46), (1.44, 1.78), (1.33, 2.01)]
INNER = [tuple(p) for p in curve(WALL, 8)]
SKIN = [tuple(p) for p in curve([(2.28, -.34), (2.285, -.20), (2.15, .30), (1.99, .90), (1.86, 1.40), (1.70, 2.0), (1.51, 2.6), (1.31, 3.1), (1.13, 3.47)], 8)]  # The outside, see outside.py.

def wall(turn, z, shape=INNER):
    """The place on the wall at an angle from east and a height: its y points out of the cabin."""
    i = next(k for k in range(1, len(shape)) if shape[k][1] >= z); (r0, z0), (r1, z1) = shape[i - 1], shape[i]; r = r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    a = math.radians(turn); d = V((z1 - z0, r0 - r1)).normalized(); return frame((r * math.cos(a), r * math.sin(a), z), (d.x * math.cos(a), d.x * math.sin(a), d.y))

white = paint('white panel', '#d9dadd', .36, grain=.10, grain_size=900, wear=.35)
dark = paint('dark panel', '#25282d', .48, grain=.25, grain_size=1400)
darker = paint('black', '#0d0e10', .55)
rubber = paint('rubber', '#141517', .8)
steel = paint('steel', '#b9bcc0', .24, 1.)
brass = paint('brass', '#b58a46', .28, 1.)
orange = paint('orange', '#d4501c', .45)
line = paint('seam', '#6d6c69', .8, edge=0)
light = paint('light', '#fffaf4', glow=15.)
soft = paint('soft light', '#fff8f0', glow=12.)

piece('shell')
OUTER = [(.52, 3.38), (1.10, 3.38)] + [(r - .03, z) for r, z in reversed(SKIN) if -.25 < z < 3.35] + [(1.12, -.3)]
COVE = [(1.40, 2.035), (1.40, 2.11), (1.27, 2.10)]
CEILING = [tuple(p) for p in curve([(1.25, 2.085), (1.16, 2.11), (.98, 2.19), (.76, 2.26), (.52, 2.29)], 6)]
hull = lathe('Shell', INNER + COVE + CEILING + OUTER, white, 192, closed=True)

tools = []
PORTS = [wall(a, 1.44) for a in (10, 170)]
for p in PORTS:
    flare = [(.50, -.30), (.50, -.085)] + [(.305 + .195 * (1 - math.sin(q)), -.085 + .125 * (1 - math.cos(q))) for q in [math.pi / 2 * k / 12 for k in range(1, 13)]] + [(.305, .075), (.38, .11), (1.1, .8)]
    tools.append(lathe('Window cut', flare, white, 96, place=p @ Matrix.Rotation(-math.pi / 2, 4, 'X'), caps=True))
NICHE = rounded([(-.60, 1.30), (.60, 1.30), (.80, 1.99), (-.80, 1.99)], [.12, .12, .07, .07], 8)
tools.append(prism('Niche cut', NICHE, .25, 2.351, dark, slant=.439))
LAMPS = [wall(a, 1.80) for a in (37, 143)]
for p in LAMPS: tools.append(prism('Lamp cut', round_rect(.25, .085, .03), -.2, .07, darker, place=p))
carve(hull, tools)

piece('windows')
for p in PORTS:
    q = p @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    lathe('Window seal', [(.307, .035), (.290, .045), (.283, .07), (.283, .10), (.32, .10)], rubber, 96, place=q)
    lathe('Window ring', [(.307, .024), (.300, .021), (.293, .027), (.291, .042), (.307, .050)], brass, 96, place=q, closed=True)
    # A grab handle on the side nearest the nose of the cabin, standing off the wall.
for side, p in zip((1, -1), PORTS):
    w = wall(10 - 21 if side > 0 else 170 + 21, 1.42)
    path = rounded([(0, .02, -.15), (0, -.075, -.125), (0, -.075, .125), (0, .02, .15)], .05, 8, False)
    sweep('Grab handle', path, round_rect(.034, .022, .01), dark, up=(1, 0, 0), place=w)
    for z in (-.15, .15): prism('Grab handle foot', round_rect(.062, .070, .016), -.007, .006, steel, place=w @ Matrix.Translation((0, 0, z)))
    sweep('Grab handle grip', [(0, -.0755, z) for z in (-.075, -.04, 0, .04, .075)], round_rect(.040, .028, .012), orange, up=(1, 0, 0), place=w)
for p in LAMPS:
    block('Lamp', (.10, .012, .05), light, place=p, r=.004, at=(.045, .05, 0))
    for k in range(5): block('Lamp fin', (.012, .03, .06), darker, place=p, at=(-.10 + k * .022, .045, 0))

piece('seams')
def seam(pts):
    """A thin groove drawn on the wall. pts are (angle, height)."""
    f = [wall(*p) for p in pts]; sweep('Seam', [m @ V((0, -.0006, 0)) for m in f], [(-.0014, 0), (.0014, 0), (.0014, .0004), (-.0014, .0004)], line, up=[-m.col[1].xyz for m in f])
heights = [.06 + .04 * k for k in range(24)]
seam([(a, .985) for a in range(-73, 254, 3)])
for a in (-150, -118, -62, -30, 12, 48, 90, 132, 168): seam([(a, z) for z in heights if z <= .985] + [(a, .985)])
for a in (-28, 208): seam([(a, .985 + (2.0 - .985) * k / 20) for k in range(21)])

piece('ceiling')
lathe('Cove light', [(1.385, 2.045), (1.385, 2.10)], light, 128)
lathe('Hatch ring', [(.53, 2.30), (.545, 2.275), (.53, 2.255), (.49, 2.25), (.455, 2.262), (.45, 2.33), (.53, 2.33)], dark, 128, closed=True)
lathe('Hatch', [(.45, 2.30), (.40, 2.295), (.385, 2.31), (.20, 2.335), (.185, 2.315), (.165, 2.31), (.150, 2.32), (.150, 2.36)], dark, 96)
lathe('Hatch rim', [(.186, 2.314), (.176, 2.303), (.160, 2.303), (.151, 2.316)], brass, 96)
lathe('Hatch glass', [(.151, 2.345), (.0005, 2.345)], darker, 64)
for k in range(12): a = math.radians(30 * k + 15); lathe('Hatch bolt', [(.0005, 0), (.010, 0), (.012, .006), (.012, .02)], steel, 12, place=Matrix.Translation((.425 * math.cos(a), .425 * math.sin(a), 2.287)))
for k in range(3):
    a = math.radians(120 * k + 90); t = Matrix.Translation((.292 * math.cos(a), .292 * math.sin(a), 2.32)) @ Matrix.Rotation(a, 4, 'Z')
    sweep('Hatch handle', rounded([(0, -.07, 0), (0, -.07, -.05), (0, .07, -.05), (0, .07, 0)], .02, 6, False), circle(.009, 12), orange, up=(1, 0, 0), place=t)

piece('floor')
lathe('Floor light', [(1.12, -.055), (1.035, -.055)], soft, 128)
lathe('Floor', [(.0005, .0), (1.01, .0), (1.02, -.006), (1.025, -.03), (1.025, -.09)], dark, 128)
lathe('Floor trim', [(1.012, .001), (1.016, .006), (1.026, .006), (1.030, .0), (1.030, -.03)], steel, 128)
for k in range(-23, 24):
    y = k * .041; x = math.sqrt(max(.985 ** 2 - y * y, 0)) - .012
    if x > .06: block('Floor rib', (2 * x, .021, .012), rubber, r=.004, at=(0, y, .005))

s = scene()
w = s.world = bpy.data.worlds.get('Cabin space') or bpy.data.worlds.new('Cabin space'); w.use_nodes = True
t = w.node_tree; t.nodes.clear(); n, l = t.nodes, t.links
def math_node(op, a, b=None, c=None):
    m = n.new('ShaderNodeMath'); m.operation = op
    for i, q in enumerate((a, b, c)):
        if q is None: continue
        if isinstance(q, (int, float)): m.inputs[i].default_value = q
        else: l.new(q, m.inputs[i])
    return m.outputs[0]
def ramp(at, stops):
    r = n.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].position, e[0].color = stops[0][0], linear(stops[0][1]); e[1].position, e[1].color = stops[-1][0], linear(stops[-1][1])
    for p, c in stops[1:-1]: e.new(p).color = linear(c)
    l.new(at, r.inputs[0]); return r.outputs[0]
turned = n.new('ShaderNodeVectorRotate'); turned.rotation_type = 'EULER_XYZ'; l.new(n.new('ShaderNodeTexCoord').outputs['Generated'], turned.inputs['Vector']); co = turned.outputs[0]  # look.py turns the sky for pictures from outside.
SUN = V((.93, .10, .36)).normalized()
DOWN = V((-.36, .36, -.86)).normalized()  # Where Earth's middle is.
FAR = 1.157  # How far that is, in Earth radii, from an orbit 100 km up.
def vector(op, a, b, out='Vector'):
    m = n.new('ShaderNodeVectorMath'); m.operation = op
    for i, q in enumerate((a, b)):
        if isinstance(q, (V, float)): m.inputs['Scale' if op == 'SCALE' and i else i].default_value = q
        else: l.new(q, m.inputs['Scale' if op == 'SCALE' and i else i])
    return m.outputs[out]
dot = n.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = DOWN; l.new(co, dot.inputs[0]); up = dot.outputs['Value']
# Where each line of sight meets the ground, measured from Earth's middle.
reach = math_node('SUBTRACT', math_node('MULTIPLY', up, FAR), math_node('SQRT', math_node('MAXIMUM', math_node('SUBTRACT', 1., math_node('MULTIPLY', FAR * FAR, math_node('SUBTRACT', 1., math_node('MULTIPLY', up, up)))), 0.)))
spot = vector('SUBTRACT', vector('SCALE', co, reach), DOWN * FAR)
north = V((-.62, .78, 0)); north = (north - DOWN * north.dot(DOWN)).normalized(); east = north.cross(-DOWN)
place_on = n.new('ShaderNodeCombineXYZ')
for i, d in enumerate((east, north)): l.new(math_node('ADD', math_node('DIVIDE', vector('DOT_PRODUCT', spot, d, 'Value'), 1.04), .5), place_on.inputs[i])
pic = n.new('ShaderNodeTexImage'); pic.image = bpy.data.images.load(ROOT + 'art/crew-cabin/displays/earth.png', check_existing=True); pic.image.reload(); pic.extension = 'EXTEND'; l.new(place_on.outputs[0], pic.inputs[0])
day = n.new('ShaderNodeCombineColor'); lit = math_node('MULTIPLY', math_node('MAXIMUM', vector('DOT_PRODUCT', spot, SUN, 'Value'), .02), .62)
for i in range(3): l.new(lit, day.inputs[i])
edge = n.new('ShaderNodeMapRange'); edge.inputs['From Min'].default_value = .485; edge.inputs['From Max'].default_value = .503; l.new(up, edge.inputs['Value'])
air = ramp(edge.outputs[0], [(0, '#000000'), (.45, '#12397a'), (.85, '#8cc4f5'), (1, '#dcefff')])
inside = n.new('ShaderNodeMapRange'); inside.inputs['From Min'].default_value = .502; inside.inputs['From Max'].default_value = .506; l.new(up, inside.inputs['Value'])
star = n.new('ShaderNodeTexVoronoi'); star.inputs['Scale'].default_value = 90; l.new(co, star.inputs['Vector'])
stars = ramp(star.outputs['Distance'], [(.0, '#ffffff'), (.07, '#000000')])
def mix(f, a, b, kind='MIX'):
    m = n.new('ShaderNodeMix'); m.data_type = 'RGBA'; m.blend_type = kind; i = [x for x in m.inputs if x.enabled]
    if isinstance(f, (int, float)): i[0].default_value = f
    else: l.new(f, i[0])
    l.new(a, i[1]); l.new(b, i[2]); return next(o for o in m.outputs if o.enabled)
slant = math_node('POWER', math_node('ADD', vector('DOT_PRODUCT', spot, co, 'Value'), 1.), 5.); haze = n.new('ShaderNodeRGB'); haze.outputs[0].default_value = linear('#4f8fd6')
ground = mix(slant, mix(1., pic.outputs[0], day.outputs[0], 'MULTIPLY'), haze.outputs[0])
sky = mix(1., stars, air, 'ADD'); whole = mix(inside.outputs[0], sky, ground)
bg = n.new('ShaderNodeBackground'); bg.inputs['Strength'].default_value = 1.2; l.new(whole, bg.inputs[0]); l.new(bg.outputs[0], n.new('ShaderNodeOutputWorld').inputs[0])

o = bpy.data.objects.get('Cabin sun') or bpy.data.objects.new('Cabin sun', bpy.data.lights.new('Cabin sun', 'SUN'))
if o.name not in s.collection.objects: s.collection.objects.link(o)
o.data.energy = 3.5; o.data.angle = math.radians(.5); o.data.color = linear('#fff0dc')[:3]; o.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler()

piece('wall details')
def fastener(turn, z): lathe('Fastener', [(.0085, .004), (.0085, -.0015), (.0070, -.0028), (.0035, -.0028), (.0030, -.0012), (.0005, -.0012)], steel, 16, place=wall(turn, z) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
for a in range(-174, 187, 12):
    if (a + 90) % 360 not in range(-17, 18) and (a + 90) % 360 < 343: fastener(a, 1.012)
for a in (-150, -118, -62, -30, 12, 48, 132, 168):
    for z in (.30, .62, .90): fastener(a + 1.1, z)
for a in (30, 150): 
    for k in range(6): prism('Air vent', round_rect(.17, .011, .005), -.0012, .006, darker, place=wall(a, .74 + k * .024))
    prism('Air vent plate', round_rect(.215, .175, .016), -.0008, .004, white, place=wall(a, .80))
for a in (-14, 194):
    edge = [tuple(p) for p in rounded([(-.23, -.18), (.23, -.18), (.23, .18), (-.23, .18)], .045, 8)]; edge = [q for p, r in zip(edge, edge[1:] + edge[:1]) for q in (p, ((p[0] + r[0]) / 2, (p[1] + r[1]) / 2))]
    f = [wall(a + math.degrees(x / 1.77), .66 + z) for x, z in edge]; sweep('Locker seal', [m.translation for m in f], round_rect(.010, .007, .003), rubber, up=[-m.col[1].xyz for m in f], closed=True)
    p = wall(a, .78); prism('Locker latch plate', round_rect(.085, .036, .010), -.004, .01, darker, place=p); prism('Locker latch', round_rect(.060, .014, .005), -.009, .0, orange, place=p)

padding = paint('wall padding', '#b8b3a7', .88, grain=.55, grain_size=1300, edge=0, wear=.3)
label = paint('label', '#3a3d42', .7, edge=0)
def pad(a0, a1, z0, z1, thick=.028, quilt=.10):
    """A stitched cushion on the wall, between two angles and two heights."""
    wide = 1.65 * math.radians(a1 - a0); tall = (z1 - z0) * 1.05; nx, nz = max(24, int(wide / .008)), max(16, int(tall / .008)); r = .05; v = []
    cx, cz = max(1, round(wide / quilt)), max(1, round(tall / quilt))
    for j in range(nz + 1):
        for i in range(nx + 1):
            s, t = i / nx, j / nz; x, z = (s - .5) * wide, (t - .5) * tall
            # Square corners are pulled in, so the outline is round.
            ex, ez = max(0, abs(x) - (wide / 2 - r)), max(0, abs(z) - (tall / 2 - r)); m = max(ex, ez); q = math.hypot(ex, ez)
            if q > 1e-6: x = math.copysign(abs(x) - ex + ex * m / q, x); z = math.copysign(abs(z) - ez + ez * m / q, z)
            e = min(1, max(0, (r - m) / .022)); rise = thick * math.sqrt(1 - (1 - e) ** 2)
            u, w = (s * cx) % 1, (t * cz) % 1; d = min(min(u, 1 - u) * wide / cx, min(w, 1 - w) * tall / cz); rise *= .62 + .38 * min(d / .024, 1) ** .55
            v.append(wall(math.degrees(x / 1.65) + (a0 + a1) / 2, (z0 + z1) / 2 + z / 1.05) @ V((0, .002 - rise, 0)))
    o = thing('Wall pad', v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)], padding, smooth=80)
    if o.data.polygons[0].normal.dot(v[0]) > 0: o.data.flip_normals()
piece('wall padding')
pad(50, 88.5, .16, .95); pad(91.5, 130, .16, .95); pad(66, 114, 1.03, 1.235)
for a, b in ((-60, -31), (211, 240)): pad(a, b, 1.04, 1.93); pad(a, b, .22, .93)
import glob
font = bpy.data.fonts.load(sorted(glob.glob(ROOT + 'game/Assets/Menus/Fonts/Jost*.ttf'))[0], check_existing=True)
def mark(text, place, size, m=None, align='CENTER'):
    """Words painted on something, facing its -y."""
    c = bpy.data.curves.new('Mark', 'FONT'); c.body = text; c.font = font; c.size = size; c.align_x = align; c.align_y = 'CENTER'; c.materials.append(m or label); o = bpy.data.objects.new('Mark', c); INTO.objects.link(o); o.matrix_world = place @ Matrix.Rotation(math.pi / 2, 4, 'X'); return o
piece('marks')
for a, t in ((-14, 'STOWAGE 1'), (194, 'STOWAGE 2')): mark(t, wall(a, .725) @ Matrix.Translation((0, -.002, 0)), .020)
for a, t in ((30, 'CABIN AIR'), (150, 'CABIN AIR')): mark(t, wall(a, .700) @ Matrix.Translation((0, -.003, 0)), .013)
