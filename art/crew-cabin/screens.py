"""The flight panel in front of the middle seats: three flat screens, blocks of buttons and the abort handle.
The pictures on the screens come from displays/draw.sh."""
housing = paint('panel housing', '#3a3e44', .42, grain=.2, grain_size=1400, edge=.004)
board = paint('panel board', '#121317', .38, grain=.15, grain_size=1400, edge=.002)
ledge = paint('panel ledge', '#33363b', .5, grain=.2, grain_size=1400)
tray = paint('button block', '#0a0b0d', .40, grain=.1, edge=.0015)

def picture(name, glow, rough=.13, coat=1.):
    """Glass with one of the drawn displays lit behind it."""
    m = paint('display ' + name, '#030508', rough, coat=coat, edge=0); n, l = m.node_tree.nodes, m.node_tree.links; t = n.new('ShaderNodeTexImage')
    t.image = bpy.data.images.load(ROOT + 'art/crew-cabin/displays/' + name + '.png', check_existing=True); t.image.reload(); t.extension = 'EXTEND'
    b = shader(m, 'BSDF_PRINCIPLED'); l.new(t.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow; return m
def pane(name, w, h, m, place, y, u=(0, 1)):
    o = thing(name, [(-w / 2, y, -h / 2), (w / 2, y, -h / 2), (w / 2, y, h / 2), (-w / 2, y, h / 2)], [(0, 1, 2, 3)], m, place=place, smooth=0); uv = o.data.uv_layers.new(name='UVMap')
    for loop in o.data.loops: uv.data[loop.index].uv = [(u[0], 0), (u[1], 0), (u[1], 1), (u[0], 1)][loop.vertex_index]
    return o

piece('screens')
EYE = V((0, .80, 1.40)); MID = V((0, .3236, 1.800)); OUT = (MID - EYE).normalized(); PANEL = frame(MID, OUT, (0, 0, 1))
FACE = -.030  # The front of the housing.
WIDTH = 1.36
side = rounded([(-.030, -.165), (-.030, .150), (.0, .165), (.035, .150), (.085, .06), (.085, -.09), (.03, -.165)], [.006, .008, .01, .03, .04, .05, .02], 5)
turn = Matrix.Rotation(math.pi / 2, 4, 'Z')
b = prism('Panel', [(a[0], a[1]) for a in side], -WIDTH / 2, WIDTH / 2, housing, place=PANEL @ turn); m = b.modifiers.new('Edge', 'BEVEL'); m.width = .008; m.segments = 3; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(60)
W, H = .405, .244
front = PANEL @ Matrix.Translation((0, FACE, .012)); prism('Board', round_rect(WIDTH - .024, H + .036, .012), -.004, .006, board, place=front)
for x, name in ((-.437, 'attitude'), (0, 'orbit'), (.437, 'cabin')):
    s = front @ Matrix.Translation((x, 0, 0)); prism('Screen frame', round_rect(W + .010, H + .010, .006), -.0062, .0, darker, place=s); pane('Screen', W, H, picture(name, .9), s, -.0066)
for x in (-.2185, .2185):
    for z in (-.124, .124): lathe('Board screw', [(.0036, .0), (.0036, .0012), (.0005, .0012)], steel, 16, place=front @ Matrix.Translation((x, -.004, z)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    # A tablet with the checklist, clipped above the gap between two screens.
    s = front @ Matrix.Translation((x, -.012, .236)) @ Matrix.Rotation(math.radians(9), 4, 'X'); prism('Tablet', round_rect(.124, .182, .010), -.004, .004, white, place=s); pane('Tablet screen', .110, .1585, picture('tablet' if x < 0 else 'timeline', .8, .4, 0.), s, -.0045)
    block('Tablet clip', (.040, .030, .060), darker, place=s, at=(0, .016, -.078), r=.005)

# Below the screens: a lip to rest a hand on, then the buttons under clear covers.
LEDGE = PANEL @ Matrix.Translation((0, FACE, -.150)) @ Matrix.Rotation(math.radians(-38), 4, 'X')
block('Ledge', (WIDTH - .04, .030, .125), ledge, place=LEDGE, at=(0, .010, -.049), r=.006)
for k in (-1, 1): block('Hand rest', (.46, .030, .011), ledge, place=LEDGE, at=(k * .365, -.014, .006), r=.004)
keys = picture('deck', 1.0, .42, 0.)
for x, w, guard in ((-.532, .128, 1), (-.375, .160, 0), (-.2125, .148, 1), (.220, .166, 0), (.385, .140, 0), (.538, .128, 1)):
    s = LEDGE @ Matrix.Translation((x, -.005, -.050)); prism('Button block', round_rect(w, .092, .006), -.006, .002, tray, place=s)
    if x != .385: pane('Buttons', w - .006, .085, keys, s, -.0063, ((x - w / 2 + .003 + .6) / 1.2, (x + w / 2 - .003 + .6) / 1.2))
    if guard: prism('Guard', round_rect(w - .010, .005, .002), -.009, .0, orange, place=s @ Matrix.Translation((0, 0, -.046)))
s = LEDGE @ Matrix.Translation((.385, -.011, -.050)); lathe('Door latch', [(.013, .0), (.013, .003), (.009, .005), (.0005, .005)], steel, 28, place=s @ Matrix.Translation((-.048, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
s = LEDGE @ Matrix.Translation((-.100, -.005, -.050)); prism('Standby frame', round_rect(.058, .066, .006), -.006, .002, tray, place=s); pane('Standby', .046, .046, picture('standby', .9), s, -.0063)
s = LEDGE @ Matrix.Translation((.100, -.005, -.050)); prism('Standby frame', round_rect(.058, .066, .006), -.006, .002, tray, place=s); lathe('Knob', [(.019, .006), (.019, .010), (.015, .012), (.014, .026), (.012, .028), (.0005, .028)], housing, 36, place=s @ Matrix.Rotation(math.pi / 2, 4, 'X')); prism('Knob mark', round_rect(.002, .012, .0005), -.0285, -.027, orange, place=s @ Matrix.Translation((0, 0, .006)))
q = LEDGE @ Matrix.Translation((0, -.005, -.050)); prism('Abort rim', round_rect(.115, .092, .010), -.004, .004, brass, place=q); prism('Abort plate', round_rect(.105, .082, .007), -.006, .002, tray, place=q)
sweep('Abort handle', rounded([(-.036, 0, 0), (-.036, -.040, 0), (.036, -.040, 0), (.036, 0, 0)], .014, 7, False), circle(.0078, 16), orange, up=(0, 0, 1), place=q)
sweep('Hand rail', rounded([(-.655, .02, -.118), (-.655, -.040, -.118), (.655, -.040, -.118), (.655, .02, -.118)], .03, 8, False), circle(.011, 16), housing, up=(0, 0, 1), place=LEDGE)

# The back, which faces the cabin: a vent, and two posts from the ceiling.
for k in range(7): prism('Vent', round_rect(.082, .020, .005), .0835, .0862, darker, place=PANEL @ Matrix.Translation((-.27 + k * .09, 0, -.012)))
prism('Back plate', round_rect(.16, .030, .006), .082, .0868, case, place=PANEL @ Matrix.Translation((.0, 0, -.058)))
for k in (-1, 1):
    a = PANEL @ V((k * .47, .02, .14)); b = V((a.x, a.y - .06, 2.225)); rod('Post', a, b, .013, darker)
    d = (b - a).normalized(); lathe('Post collar', [(.013, -.115), (.017, -.11), (.024, -.05), (.036, -.012), (.050, .02)], rubber, 40, place=frame(b, d, (0, 1, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    lathe('Post hinge', [(.0005, -.03), (.026, -.03), (.026, .03), (.0005, .03)], steel, 32, place=Matrix.Translation(a) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))

piece('hatch')
def on_wall(outline, name, prof, m, lift=0.):
    f = [wall(-90 + math.degrees(x / 1.62), z) for x, z in outline]; sweep(name, [q @ V((0, lift, 0)) for q in f], prof, m, up=[-q.col[1].xyz for q in f], closed=True)
def rect(w, z0, z1, r): return [(p[0], p[1] + (z0 + z1) / 2) for p in [tuple(q) for q in rounded([q for a, b in zip([(-w / 2, -(z1 - z0) / 2), (w / 2, -(z1 - z0) / 2), (w / 2, (z1 - z0) / 2), (-w / 2, (z1 - z0) / 2)], range(4)) for q in [a]], r, 10)]]
def fine(o, step=.03):
    out = []
    for a, b in zip(o, o[1:] + o[:1]): n = max(1, int(math.dist(a, b) / step)); out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    return out
on_wall(fine(rect(.92, .46, 1.60, .20)), 'Hatch seal', round_rect(.022, .012, .005), rubber); on_wall(fine(rect(.80, .52, 1.54, .16)), 'Hatch seam', [(-.0014, 0), (.0014, 0), (.0014, .0004), (-.0014, .0004)], line, -.0006)
q = wall(-90, .98); lathe('Lever hub', [(.075, .0), (.075, .012), (.066, .020), (.030, .022), (.026, .045), (.0005, .047)], steel, 48, place=q @ Matrix.Rotation(math.pi / 2, 4, 'X'))
sweep('Lever', rounded([(0, -.036, 0), (.10, -.040, .015), (.27, -.060, .015)], .03, 6, False), round_rect(.030, .018, .008), housing, up=(0, 0, 1), place=q); sweep('Lever grip', [(.17, -.0483, .015), (.275, -.0607, .015)], round_rect(.036, .024, .011), orange, up=(0, 0, 1), place=q)
for z in (.70, 1.0, 1.30): block('Hatch hinge', (.05, .035, .11), steel, place=wall(-90 - 18.5, z), at=(0, -.012, 0), r=.008)
mark('OPEN', wall(-90, .98) @ Matrix.Translation((.20, -.002, -.075)), .026, orange)
q = wall(-90, .98) @ Matrix.Rotation(math.pi / 2, 4, 'X')
for a, b in ((-62, -14),): thing('Arrow', [(e * math.cos(math.radians(t)), e * math.sin(math.radians(t)), .002) for t in [a + (b - a) * k / 20 for k in range(21)] for e in (.125, .137)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(20)], orange, place=q, smooth=0)
thing('Arrow tip', [((.131 + d) * math.cos(math.radians(t)), (.131 + d) * math.sin(math.radians(t)), .002) for t, d in ((-62, -.018), (-62, .018), (-75, 0))], [(0, 1, 2)], orange, place=q, smooth=0)
