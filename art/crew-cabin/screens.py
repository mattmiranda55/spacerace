"""The flight panel in front of the middle seats: three screens, a row of switches and the abort handle."""
housing = paint('panel housing', '#3a3e44', .42, grain=.2, grain_size=1400, edge=.004)
glass = paint('screen glass', '#071a22', .10, coat=1., edge=0); b = shader(glass, 'BSDF_PRINCIPLED'); b.inputs['Emission Color'].default_value = linear('#0b3a48'); b.inputs['Emission Strength'].default_value = .55
ink = {k: paint('screen ' + k, c, glow=g) for k, c, g in (('cream', '#fff1d6', 2.2), ('teal', '#3fb3b8', 1.8), ('deep', '#14586a', 1.2), ('gold', '#f0b43c', 2.2), ('red', '#f0643a', 2.4), ('land', '#c98a35', 1.0))}
ledge = paint('panel ledge', '#1b1d21', .5, grain=.2, grain_size=1400)

piece('screens')
EYE = V((0, .80, 1.40)); MID = V((0, .27, 1.795)); OUT = (MID - EYE).normalized(); PANEL = frame(MID, OUT, (0, 0, 1))
FACE = -.030  # The front of the housing.
side = rounded([(-.030, -.165), (-.030, .150), (.0, .165), (.035, .150), (.085, .06), (.085, -.09), (.03, -.165)], [.006, .008, .01, .03, .04, .05, .02], 5)
turn = Matrix.Rotation(math.pi / 2, 4, 'Z')
b = prism('Panel', [(a[0], a[1]) for a in side], -.62, .62, housing, place=PANEL @ turn); m = b.modifiers.new('Edge', 'BEVEL'); m.width = .008; m.segments = 3; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(60)
W, H = .372, .235
SCREENS = [PANEL @ Matrix.Translation((x, FACE, .018)) for x in (-.398, 0, .398)]
lift = [0]
def flat(name, pts, m, s):
    lift[0] = (lift[0] + 1) % 9; y = -.0052 - lift[0] * .00004; return thing(name, [(x, y, z) for x, z in pts], [tuple(range(len(pts)))], m, place=s, smooth=0)
def arc(s, x, z, r, a, b, w, m, n=48):
    lift[0] = (lift[0] + 1) % 9; y = -.0052 - lift[0] * .00004; q = [math.radians(a + (b - a) * k / n) for k in range(n + 1)]
    v = [(x + e * math.cos(t), y, z + e * math.sin(t)) for t in q for e in (r - w / 2, r + w / 2)]; thing('Arc', v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(n)], m, place=s, smooth=0)
def disc(s, x, z, r, m): arc(s, x, z, r / 2, 0, 360, r, m)
def path(s, pts, w, m):
    lift[0] = (lift[0] + 1) % 9; y = -.0052 - lift[0] * .00004; pts = [V((p[0], p[1])) for p in pts]; v = []
    for i, p in enumerate(pts): t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); n = V((-t.y, t.x)) * w / 2; v += [(p.x + n.x, y, p.y + n.y), (p.x - n.x, y, p.y - n.y)]
    thing('Line', v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(len(pts) - 1)], m, place=s, smooth=0)
def word(s, text, x, z, size, m, align='CENTER'):
    c = bpy.data.curves.new('Word', 'FONT'); c.body = text; c.font = font; c.size = size; c.align_x = align; c.align_y = 'CENTER'; c.materials.append(m); o = bpy.data.objects.new('Word', c); INTO.objects.link(o)
    o.matrix_world = s @ Matrix.Translation((x, -.0056, z)) @ Matrix.Rotation(math.pi / 2, 4, 'X')
for s in SCREENS:
    prism('Screen frame', round_rect(W + .016, H + .016, .014), -.002, .01, darker, place=s); prism('Screen', round_rect(W, H, .009), -.005, .0, glass, place=s)
cream, teal, deep, gold, red, land = (ink[k] for k in ('cream', 'teal', 'deep', 'gold', 'red', 'land'))

# Left: which way is up, with speed and height either side.
s = SCREENS[0]; r = .078; tip = 14
half = lambda a, b: [(r * math.cos(math.radians(a + (b - a) * k / 40)), r * math.sin(math.radians(a + (b - a) * k / 40))) for k in range(41)]
flat('Sky', half(tip, tip + 180), deep, s); flat('Ground', half(tip + 180, tip + 360), land, s)
c, n = math.cos(math.radians(tip)), math.sin(math.radians(tip))
for d, w in ((0, r), (.022, .022), (-.022, .022), (.043, .034), (-.043, .034)): path(s, [(-w * c - d * n, -w * n + d * c), (w * c - d * n, w * n + d * c)], .0016 if d else .0022, cream)
arc(s, 0, 0, r + .003, 0, 360, .003, cream, 96); path(s, [(-.045, 0), (-.016, 0), (0, -.012), (.016, 0), (.045, 0)], .004, gold)
for k in range(24): a = math.radians(15 * k); e = r + (.014 if k % 6 else .018); path(s, [((r + .008) * math.cos(a), (r + .008) * math.sin(a)), (e * math.cos(a), e * math.sin(a))], .0014, teal)
for x, big, unit, f in ((-.138, '7.8', 'KM/S', .8), (.138, '100', 'KM', .62)):
    arc(s, x, .0, .036, -60, 240, .004, deep); arc(s, x, .0, .036, 240 - 300 * f, 240, .004, gold); word(s, big, x, .003, .025, cream); word(s, unit, x, -.028, .010, teal)

# Middle: the orbit.
s = SCREENS[1]; disc(s, -.02, -.01, .052, deep); arc(s, -.02, -.01, .053, 0, 360, .0025, teal, 96); arc(s, -.02, -.01, .058, 20, 160, .0012, teal)
for x, z, a, b in ((-.035, .008, .016, .010), (-.004, -.022, .013, .016), (-.030, -.035, .012, .006)): flat('Coast', [(x + a * math.cos(t) * (1 + .25 * math.sin(3 * t)), z + b * math.sin(t) * (1 + .2 * math.cos(2 * t))) for t in [2 * math.pi * k / 24 for k in range(24)]], teal, s)
orbit = lambda t: (-.012 + .098 * math.cos(t) * .966 - .080 * math.sin(t) * .259, -.006 + .098 * math.cos(t) * .259 + .080 * math.sin(t) * .966)
path(s, [orbit(math.radians(k)) for k in range(40, 401, 3)], .0016, cream); path(s, [orbit(math.radians(k)) for k in range(-60, 41, 3)], .0030, gold)
x, z = orbit(math.radians(40)); disc(s, x, z, .0062, gold); arc(s, x, z, .011, 0, 360, .0014, gold)
for t in (100, 280): x, z = orbit(math.radians(t)); disc(s, x, z, .0036, cream)
word(s, '00:42:17', .172, .096, .020, cream, 'RIGHT'); word(s, 'ORBIT 1', -.172, .096, .013, teal, 'LEFT')

# Right: tanks, valves and thrusters.
s = SCREENS[2]
for k, x in enumerate((-.13, -.06)):
    path(s, rounded([(x - .02, -.055, 0), (x + .02, -.055, 0), (x + .02, .06, 0), (x - .02, .06, 0), (x - .02, -.056, 0)], [0, .015, .015, .015, 0], 6, False), .0024, cream); h = (.082, .066)[k]
    flat('Level', [(p[0] + x, p[1] - .055 + .003 + h / 2) for p in round_rect(.034, h, .008)], (teal, gold)[k], s); path(s, [(x, -.055), (x, -.082), (.0, -.082)], .0020, cream); disc(s, x, -.070, .0048, gold)
path(s, [(.0, -.082), (.0, .075)], .0020, cream)
for k in range(6):
    z = -.07 + k * .029; path(s, [(.0, z), (.075, z)], .0016, cream); disc(s, .036, z, .0046, (teal, red)[k == 4]); arc(s, .087, z, .0095, 0, 360, .0018, (teal, red)[k == 4]); path(s, [(.0975, z), (.145, z)], .0016, deep); flat('Jet', [(.145, z + .004), (.158, z + .007), (.158, z - .007), (.145, z - .004)], (deep, red)[k == 4], s)

# Below the screens: a ledge to rest a hand on, switches, and the abort handle under its guard.
LEDGE = PANEL @ Matrix.Translation((0, FACE, -.150)) @ Matrix.Rotation(math.radians(-38), 4, 'X')
b = block('Ledge', (1.16, .030, .085), ledge, place=LEDGE, at=(0, .010, -.030), r=.006)
for i in range(18):
    x = -.545 + i * .0605 + (.0 if i < 9 else .061)
    if abs(x) < .075: continue
    q = LEDGE @ Matrix.Translation((x, -.005, -.024))
    if i % 3 == 2:
        prism('Key', round_rect(.030, .024, .004), -.006, .004, housing, place=q); prism('Key light', round_rect(.018, .004, .001), -.0068, -.003, (gold, teal, cream)[i // 3 % 3], place=q @ Matrix.Translation((0, 0, .004)))
    else:
        lathe('Switch base', [(.0085, .0), (.0085, .004), (.0055, .006), (.0005, .006)], steel, 20, place=q @ Matrix.Rotation(math.pi / 2, 4, 'X')); up = 1 if i % 4 else -1
        rod('Switch', (0, -.004, 0), (0, -.024, .009 * up), .0028, steel, 12, place=q); lathe('Switch tip', [(.0005, -.0045), (.0045, 0), (.0005, .0045)], steel, 14, place=q @ Matrix.Translation((0, -.025, .0095 * up)))
        for k in (-1, 1): prism('Switch guard', [(a[0], a[1]) for a in rounded([(0, -.013), (-.022, -.013), (-.022, .013), (0, .013)], [0, .010, .010, 0], 5)], k * .0145 - .0012, k * .0145 + .0012, steel, place=q @ turn)
q = LEDGE @ Matrix.Translation((0, -.005, -.026)); prism('Abort plate', round_rect(.115, .055, .010), -.004, .004, brass, place=q)
sweep('Abort handle', rounded([(-.036, 0, 0), (-.036, -.040, 0), (.036, -.040, 0), (.036, 0, 0)], .014, 7, False), circle(.0078, 16), orange, up=(0, 0, 1), place=q)
sweep('Hand rail', rounded([(-.60, .02, -.085), (-.60, -.045, -.085), (.60, -.045, -.085), (.60, .02, -.085)], .03, 8, False), circle(.011, 16), housing, up=(0, 0, 1), place=LEDGE)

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
q = wall(-90, .98) @ Matrix.Rotation(math.pi / 2, 4, 'X'); lift[0] = 0
for a, b in ((-62, -14),): thing('Arrow', [(e * math.cos(math.radians(t)), e * math.sin(math.radians(t)), .002) for t in [a + (b - a) * k / 20 for k in range(21)] for e in (.125, .137)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(20)], orange, place=q, smooth=0)
thing('Arrow tip', [((.131 + d) * math.cos(math.radians(t)), (.131 + d) * math.sin(math.radians(t)), .002) for t, d in ((-62, -.018), (-62, .018), (-75, 0))], [(0, 1, 2)], orange, place=q, smooth=0)
