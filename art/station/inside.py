"""Inside our station: a node with a big window in its floor, a long lab behind it, and the round living room at its side.
Drawn before the parts in pieces.py, so its doorways are still wider than their ports. y runs along it, up is z. Pictures: SET="SHOW = 'lab,dome,home'" art/on-mini.sh art/station/inside.py art/shoot.py."""
exec(compile(open(ROOT + 'art/station/parts.py').read(), 'parts.py', 'exec'), globals())
# The crew: the light suit with the helmet, gloves off, floating.
A = {'ROOT': ROOT, '__name__': 'astronaut'}; exec(compile(open(ROOT + 'art/astronaut/build.py').read(), 'build.py', 'exec'), A)
A['Still'] = lambda seconds, how: how; exec(compile(open(ROOT + 'art/astronaut/float.py').read(), 'float.py', 'exec'), A); A['stand']().show()
def crew(name, pose):
    w = bpy.context.window_manager.windows[0]; w.scene = A['scene'](); pose.show(); bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get()
    hidden = {o.name for o in bpy.data.collections['Astronaut helmet'].objects if not o.name.startswith('Neck')}
    parts = [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in A['RIG'].children if o.name not in hidden]; w.scene = scene(); c = library(name); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in parts]; return c
loose = A['loose']; REST = crew('rest', loose([(.24, .36, -.16), (.27, .30, -.20)], t=.1)); REACH = crew('reach', loose([(.10, .46, -.05), (.16, .42, -.14)], bend=(22, 34), knees=(40, 62), grip=.45, head=2, t=.4)); LOOK = crew('look', loose([(.30, .28, -.05), (.34, .22, .02)], bend=(10, 20), knees=(38, 50), head=-26, apart=14, t=.7))

rack_white = paint('rack white', '#e3e0d8', .5, grain=.10, grain_size=700, edge=.004, wear=.35); rack_gray = paint('rack gray', '#9da0a1', .48, grain=.10, edge=.004, wear=.35); rack_dark = paint('rack dark', '#34383d', .5, grain=.15, edge=.003, wear=.2); seam = paint('seam', '#1c1e21', .7, edge=0)
canvas_ = blanket('bag', '#ded8c9', .010, 7, .9); bag_gray = blanket('gray bag', '#84898c', .010, 7, .9); bag_blue = blanket('blue bag', '#4b6076', .010, 7, .9); web = paint('webbing', '#26282b', .8, grain=.4, grain_size=1800, edge=0); padded = blanket('padding', '#d6cebc', .012, 5, .85)
wood = paint('table top', '#a9794a', .5, grain=.3, grain_size=90, edge=.004, wear=.3, mottle='#96683c'); strip = paint('strip light', '#fff7ea', glow=26.); soft_glow = paint('soft light', '#ffdba8', glow=11.); grow = paint('grow light', '#ff9ad8', glow=14.); leaf = paint('leaf', '#3f8a34', .55, edge=0); leaf2 = paint('young leaf', '#78b545', .55, edge=0); soil = paint('soil', '#3a2c20', .95, edge=0)
paper = paint('paper', '#eceadf', .8, edge=0); rubber_ = paint('rubber', '#1d1e20', .7, edge=.002); yellow = paint('yellow', '#d9a21b', .5, edge=.001); teal = paint('teal', '#2d7f86', .55, edge=.001); red_ = paint('bottle red', '#b3271c', .35, edge=.002); silver_pouch = paint('pouch', '#c9ccce', .28, .85, grain=.8, grain_size=120, edge=0)
def picture(name, glow, rough=.13):
    m = paint('display ' + name, '#030508', rough, coat=1., edge=0); n, l = m.node_tree.nodes, m.node_tree.links; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(ROOT + 'art/crew-cabin/displays/' + name + '.png', check_existing=True); t.extension = 'EXTEND'
    b = shader(m, 'BSDF_PRINCIPLED'); l.new(t.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow; return m
SHOWN = {n: picture(n, 1.3) for n in ('attitude', 'cabin', 'orbit', 'timeline', 'land')}
def tone(*n): return pick(*n)

# A wall's place: x runs along the room, z across the wall, and y points out through it.
FACE, TALL, WIDE_ = 1.08, 1.80, 1.03  # How far each wall is from the middle, how tall a rack is and how much room it takes along the wall.
WAYS = {'left': ((-1, 0, 0), (0, 0, 1)), 'right': ((1, 0, 0), (0, 0, 1)), 'top': ((0, 0, 1), (1, 0, 0)), 'floor': ((0, 0, -1), (1, 0, 0))}
def wall(side, y, face=FACE): out, up = WAYS[side]; return frame(V(out) * face + V((0, y, 0)), out, up)

def handle(p, x, z, tall, deep=.045, m=None): sweep('Handle', rounded([(x, 0, z - tall / 2), (x, -deep, z - tall / 2), (x, -deep, z + tall / 2), (x, 0, z + tall / 2)], .015, 4, False), circle(.007, 8), m or steel, up=(1, 0, 0), place=p)
def grab(p, long, m=None):
    """A handrail along x."""
    sweep('Grab rail', rounded([(-long / 2, 0, 0), (-long / 2, -.075, 0), (long / 2, -.075, 0), (long / 2, 0, 0)], .03, 6, False), round_rect(.030, .018, .007), m or poppy, place=p)
    for x in (-long / 2, long / 2): block('Grab foot', (.055, .012, .055), steel, place=p, at=(x, -.004, 0), r=.004)
def drawer(p, w, h, seed):
    """One box of equipment, with something of its own on its face."""
    kind = tone(seed, 4, 9) % 7; m = (rack_white, rack_gray, rack_white, rack_dark)[tone(seed, 2) % 4]; block('Box', (w, .05, h), m, place=p, at=(0, .02, 0), r=.005); [handle(p, x * (w / 2 - .03), 0, h * .6) for x in (-1, 1)]
    for x in (-1, 1): [lathe('Screw', [(.008, 0), (.008, .004), (.0005, .005)], steel, 8, place=p @ T((x * (w / 2 - .012), -.005, z * (h / 2 - .014))) @ turned('X', 90)) for z in (-1, 1)]
    if kind == 0 and h > .2 or h > .34: t = min(h - .06, .27); prism('Screen edge', round_rect(t * 1.5 + .025, t + .025, .01), -.014, 0, rack_dark, place=p); pane('Screen', t * 1.5, t, SHOWN[('cabin', 'orbit', 'timeline', 'attitude')[seed % 4]], p, -.0145)
    elif kind == 1:
        for i in range(4): prism('Slot', round_rect(w - .22, .011, .004), -.007, 0, seam, place=p @ T((0, 0, -h * .27 + h * .18 * i)))
    elif kind == 2:
        for i in range(3): t = p @ T((-.17 + .17 * i, -.004, 0)) @ turned('X', 90); lathe('Gauge', [(.045, 0), (.045, .012), (.038, .014), (.038, .008)], rack_dark, 28, place=t); lathe('Gauge face', [(.038, .008), (.0005, .008)], paper, 28, place=t); block('Gauge hand', (.004, .030, .003), poppy, place=t @ turned('Z', 60 - 47 * i - seed % 40), at=(0, .012, .010))
    elif kind == 3:
        for i in range(8): lathe('Switch', [(.010, 0), (.010, .004), (.004, .006), (.004, .022), (.0005, .024)], steel, 10, place=p @ T((-.24 + .068 * i, -.004, .025)) @ turned('X', 90)); prism('Switch light', circle(.006, 10), -.008, 0, (green_lamp, soft_glow, green_lamp, red_lamp)[(seed + i * i) % 4], place=p @ T((-.24 + .068 * i, 0, -.035)))
    elif kind == 4: prism('Latch', round_rect(.08, .032, .008), -.016, 0, poppy, place=p); [prism('Label', round_rect(.13, .035, .003), -.006, 0, (paper, teal)[seed % 2], place=p @ T((x, 0, h * .22))) for x in (-.24, .24)]
    elif kind == 5:
        for i in range(4): lathe('Plug', [(.024, 0), (.024, .03), (.013, .036), (.0005, .036)], rack_dark, 16, place=p @ T((-.21 + .14 * i, -.004, 0)) @ turned('X', 90))
        for i, m_ in ((0, poppy), (1, wire), (2, teal)): a = -.21 + .14 * i; b = a + .14; sweep('Lead', curve([p @ V((a, -.04, 0)), p @ V((a + .02, -.13, -.05 - .02 * i)), p @ V((b - .02, -.13, -.06)), p @ V((b, -.04, 0))], 6), circle(.008, 8), m_)
    else: lathe('Fan ring', [(.085, 0), (.085, .012), (.072, .014), (.072, .002)], rack_dark, 40, place=p @ turned('X', 90)); lathe('Fan hole', [(.072, .004), (.0005, .004)], seam, 32, place=p @ turned('X', 90)); [rod('Fan guard', p @ V((.075 * math.cos(t), -.012, .075 * math.sin(t))), p @ V((-.075 * math.cos(t), -.012, -.075 * math.sin(t))), .003, steel, 6) for t in (.3, 1.35, 2.4)]
def bag(p, size, m=None, straps=2, tag=True):
    x, y, z = size; block('Bag', size, m or canvas_, place=p, at=(0, -y / 2, 0), r=min(size) * .24)
    for k in range(straps):
        u = x * ((k + 1) / (straps + 1) - .5) * 1.15; sweep('Strap', rounded([(u, 0, -z / 2 - .004), (u, -y - .004, -z / 2 - .004), (u, -y - .004, z / 2 + .004), (u, 0, z / 2 + .004)], min(size) * .24, 6, False), round_rect(.034, .006, .002, 2), web, up=(1, 0, 0), place=p); block('Buckle', (.05, .012, .04), steel, place=p, at=(u, -y - .008, .02), r=.003)
    if tag: prism('Tag', round_rect(.10, .055, .004), -y - .004, -y + .02, paper, place=p @ T((x * .02, 0, -z * .26)))
def laptop(p, show):
    """Its screen faces -y of its place and its keys lie flat below."""
    block('Screen lid', (.36, .014, .25), rack_dark, place=p, at=(0, .007, .13), r=.008); pane('Laptop screen', .335, .215, SHOWN[show], p, -.0015 + 0, (0, 1)).location += p.to_3x3() @ V((0, 0, .132)); k = p @ turned('X', -8); block('Keys', (.36, .24, .016), rack_dark, place=k, at=(0, -.125, -.004), r=.006); block('Key block', (.31, .11, .004), seam, place=k, at=(0, -.085, .006), r=.001)
def reach_arm(a, b, m=None):
    """A bent bracket from the wall to what it holds."""
    a, b = V(a), V(b); k = (a + b) / 2 + V((0, .08, -.10)); [rod('Bracket', x, y, .010, m or steel, 10) for x, y in ((a, k), (k, b))]; [rod('Bracket joint', x - V((0, .018, 0)), x + V((0, .018, 0)), .017, rack_dark, 14) for x in (a, k, b)]
def hang(points, r=.009, m=None): sweep('Loose cable', curve(points, 10), circle(r, 8), m or wire, up=(.13, .21, .97))

def rack(p, kind, seed):
    """One place on a wall. p's middle is the rack's middle, on its face."""
    w, t = WIDE_ - .035, TALL
    def shell_(deep=.62, m=rack_white):
        for x in (-1, 1): block('Rack side', (.035, deep, t), m, place=p, at=(x * (w / 2 - .0175), deep / 2, 0), r=.004)
        for z in (-1, 1): block('Rack end', (w, deep, .035), m, place=p, at=(0, deep / 2, z * (t / 2 - .0175)), r=.004)
        block('Rack back', (w, .02, t), m, place=p, at=(0, deep, 0))
    if kind == 'gear':
        block('Rack', (w, .60, t), rack_dark, place=p, at=(0, .335, 0)); z = -t / 2 + .02; i = 0
        while z < t / 2 - .10:
            h = (.18, .26, .15, .36, .21)[tone(seed, i) % 5]; h = min(h, t / 2 - .02 - z)
            if t / 2 - .02 - z - h < .12: h = t / 2 - .02 - z
            if tone(seed, i, 5) % 5 == 0 and h < .30: [drawer(p @ T((x * w * .245, 0, z + h / 2)), w * .49 - .02, h - .02, seed * 7 + i + (x > 0) * 3) for x in (-1, 1)]
            else: drawer(p @ T((0, 0, z + h / 2)), w - .03, h - .02, seed * 5 + i)
            z += h; i += 1
    elif kind == 'stow':
        shell_(.55); rows = 4
        for i in range(rows):
            z = -t / 2 + t / rows * (i + .5)
            if (seed + i) % 3 == 0: [bag(p @ T((x * w * .235, .34, z)), (w * .44, .36 + .04 * (tone(seed, i) % 3), t / rows - .07), (canvas_, bag_gray, bag_blue)[tone(seed, i, int(x > 0)) % 3], 1) for x in (-1, 1)]
            else: bag(p @ T((0, .36, z)), (w - .12, .37 + .04 * (tone(seed, i) % 4), t / rows - .06), (canvas_, canvas_, bag_gray, bag_blue)[tone(seed, i) % 4])
        for x in (-.30, .30): sweep('Bungee', curve([p @ V((x, .0, -t / 2)), p @ V((x + .06, -.07, -t / 4)), p @ V((x - .05, -.07, t / 4)), p @ V((x, .0, t / 2))], 10), circle(.006, 6), poppy)
    elif kind == 'doors':
        block('Rack', (w, .60, t), seam, place=p, at=(0, .32, 0)); n = 3 + seed % 2
        for i in range(n):
            z = -t / 2 + t / n * (i + .5); block('Door', (w - .02, .03, t / n - .014), rack_white if (seed + i) % 4 else rack_gray, place=p, at=(0, .012, z), r=.012); [prism('Door latch', round_rect(.045, .10, .010), -.014, .0, poppy if tone(seed, i) % 3 == 0 else rack_dark, place=p @ T((x * (w / 2 - .07), 0, z))) for x in (-1, 1)]
            prism('Door label', round_rect(.20, .05, .004), -.006, 0, paper, place=p @ T((-.16, 0, z + t / n * .32))); prism('Door label', round_rect(.05, .05, .004), -.006, 0, (teal, yellow, poppy)[tone(seed, i, 2) % 3], place=p @ T((.02, 0, z + t / n * .32)))
            if tone(seed, i, 8) % 2: q = p @ T((.16, -.004, z - .05)) @ turned('Y', 4 - seed % 9); block('Note', (.15, .003, .20), paper, place=q); block('Note clip', (.05, .012, .02), yellow, place=q, at=(0, -.004, .10))
    elif kind == 'panel':
        block('Rack', (w, .60, t), rack_gray, place=p, at=(0, .335, 0)); n = 3
        for i in range(n): block('Pad', (w - .03, .06, t / n - .03), padded, place=p, at=(0, .03, -t / 2 + t / n * (i + .5)), r=.026)
        for z in (-t / 6, t / 6): prism('Hook strip', round_rect(w * .7, .03, .003), -.004, .02, rack_dark, place=p @ T((0, 0, z)))
    elif kind == 'bench':
        shell_(.50); block('Bench', (w - .07, .62, .035), rack_gray, place=p, at=(0, .18, -.16), r=.008); rod('Bench rail', p @ V((-w / 2 + .05, -.15, -.15)), p @ V((w / 2 - .05, -.15, -.15)), .012, poppy, 12); block('Bench lamp', (w - .20, .05, .02), strip, place=p, at=(0, .10, .84)); block('Tool board', (w - .07, .02, .86), rack_dark, place=p, at=(0, .47, .42))
        for i in range(9): x = -.38 + .095 * i; h = .14 + .012 * (tone(seed, i) % 9); rod('Tool', p @ V((x, .44, .62)), p @ V((x, .44, .62 - h)), .008, steel, 10); rod('Tool grip', p @ V((x, .44, .62)), p @ V((x, .44, .72)), .014, (poppy, yellow, teal, rack_dark)[tone(i, seed) % 4], 12)
        laptop(p @ T((-.20, .22, -.135)), 'orbit'); block('Vise', (.10, .16, .10), teal, place=p, at=(.30, .10, -.09), r=.015); rod('Vise bar', p @ V((.30, -.06, -.09)), p @ V((.30, .02, -.09)), .010, steel, 10); [block('Part', (.05 + .01 * i, .05, .03), (alu, gold, gray)[i], place=p @ turned('Z', 17 * i), at=(.10 + .05 * i, .20 + .02 * i, -.128), r=.004) for i in range(3)]
        for i in range(2): block('Bench drawer', (w - .08, .03, .31), rack_white, place=p, at=(0, .012, -.36 - .33 * i), r=.01); handle(p @ turned('Y', 90) @ T((.36 + .33 * i, 0, 0)), 0, 0, .30)
        rod('Bench lens arm', p @ V((.40, .40, .30)), p @ V((.22, .02, .24)), .008, steel, 10); lathe('Bench lens', [(.085, -.008), (.095, -.008), (.095, .008), (.085, .008)], rack_dark, 40, place=p @ T((.16, -.03, .20)) @ turned('X', 60), closed=True); lathe('Bench lens glass', [(.085, 0), (.0005, .004)], glass_, 32, place=p @ T((.16, -.03, .20)) @ turned('X', 60))
    elif kind == 'plants':
        shell_(.55, rack_gray)
        for i in range(3):
            z = -t / 2 + .06 + .58 * i; block('Tray', (w - .09, .40, .09), rack_white, place=p, at=(0, .26, z + .045), r=.01); block('Soil', (w - .13, .36, .01), soil, place=p, at=(0, .26, z + .092)); block('Grow lamp', (w - .16, .22, .015), grow, place=p, at=(0, .28, z + .52)); block('Grow lamp box', (w - .09, .32, .03), rack_dark, place=p, at=(0, .28, z + .545), r=.005)
            for k in range(6):
                for j in range(2):
                    x, y = -.38 + .152 * k + .02 * j, .16 + .19 * j; tall = .12 + .003 * (tone(seed, i, k, j) % 40) + (.08 if i == 1 else 0)
                    for e in range(7): a = e * 2.4 + tone(i, k, j); r = (.05 + .012 * (e % 3)); f = p @ T((x, y, z + .095)); q = f @ V((r * math.cos(a), r * math.sin(a), tall * (.45 + .09 * e))); c_ = f @ V((0, 0, tall * .2)); d = (q - c_).normalized(); s_ = d.cross(V((.2, .3, .9))).normalized() * (.022 + .004 * (e % 2)); m_ = c_.lerp(q, .6) + V((0, 0, .012)); thing('Leaf', [c_, m_ - s_, q, m_ + s_], [(0, 1, 2, 3)], leaf if (e + k) % 3 else leaf2, smooth=60)
    elif kind == 'galley':
        shell_(.50); block('Galley back', (w - .07, .02, t - .07), rack_gray, place=p, at=(0, .20, 0))
        for x, z, c in ((-.22, .52, 0), (.24, .52, 1)): block('Oven', (.42, .30, .50), rack_dark, place=p, at=(x, .16, z), r=.012); prism('Oven door', round_rect(.30, .34, .03), -.012, .03, rack_white, place=p @ T((x - .03, 0, z))); prism('Oven glass', round_rect(.22, .22, .02), -.014, 0, seam, place=p @ T((x - .03, 0, z + .02))); [lathe('Oven knob', [(.017, 0), (.015, .02), (.0005, .021)], poppy if k == 0 else steel, 16, place=p @ T((x + .165, .01, z + .15 - .07 * k)) @ turned('X', 90)) for k in range(4)]
        block('Water box', (w - .10, .22, .26), rack_white, place=p, at=(0, .13, .08), r=.012); [lathe('Water tap', [(.016, 0), (.016, .06), (.008, .07), (.008, .10), (.0005, .10)], m_, 16, place=p @ T((x, .02, .08)) @ turned('X', 90)) for x, m_ in ((-.10, poppy), (.10, teal))]
        for i in range(8): x, z = -.36 + .24 * (i % 4), -.22 - .21 * (i // 4); q = p @ T((x, .09, z)) @ turned('Z', -6 + 3 * (tone(i, 4) % 5)); block('Food', (.19, .045, .15), silver_pouch if i % 3 else yellow, place=q, r=.018); prism('Food label', round_rect(.10, .06, .003), -.026, 0, paper, place=q)
        sweep('Food band', [p @ V((-.46, .05, -.20)), p @ V((.46, .05, -.20))], round_rect(.03, .006, .002, 2), web, up=(0, 0, 1)); sweep('Food band', [p @ V((-.46, .05, -.42)), p @ V((.46, .05, -.42))], round_rect(.03, .006, .002, 2), web, up=(0, 0, 1)); block('Bin door', (w - .08, .03, .26), rack_white, place=p, at=(0, .02, -.72), r=.02)
    elif kind == 'glovebox':
        block('Rack', (w, .60, t), rack_dark, place=p, at=(0, .34, 0)); drawer(p @ T((0, 0, .72)), w - .03, .30, seed); [drawer(p @ T((0, 0, z)), w - .03, h, seed + i) for i, (z, h) in enumerate(((-.50, .30), (-.76, .20)))]; q = p @ T((0, -.02, .10)); block('Glove box', (w - .05, .30, .90), rack_white, place=q, at=(0, .02, 0), r=.05); prism('Glove window', round_rect(.74, .34, .05), -.142, -.10, seam, place=q @ T((0, 0, .20))); prism('Glove light', round_rect(.64, .24, .03), -.1435, -.12, picture('land', .5), place=q @ T((0, 0, .20))) if 0 else prism('Glove light', round_rect(.64, .05, .02), -.1435, -.12, soft_glow, place=q @ T((0, 0, .29)))
        for x in (-.21, .21): u = q @ T((x, -.13, -.20)) @ turned('X', 90); lathe('Glove ring', [(.125, 0), (.125, .03), (.10, .035), (.10, .0)], steel, 48, place=u); lathe('Glove', [(.10, .02), (.095, .06), (.075, .09), (.05, .08), (.0005, .06)], rubber_, 40, place=u)
    elif kind == 'bunk':
        shell_(.62, padded); block('Bunk back', (w - .07, .03, t - .07), padded, place=p, at=(0, .58, 0), r=.01); x0 = -.10; block('Sleeping bag', (.56, .20, 1.45), bag_blue if seed % 2 else teal, place=p, at=(x0, .46, -.08), r=.09); block('Pillow', (.36, .12, .24), canvas_, place=p, at=(x0, .46, .70), r=.05); [sweep('Bag strap', [p @ V((x0 - .30, .56, z)), p @ V((x0 - .27, .37, z)), p @ V((x0 + .27, .37, z)), p @ V((x0 + .30, .56, z))], round_rect(.04, .006, .002, 2), web, up=(0, 0, 1)) for z in (-.45, .15)]
        rod('Bag zip', p @ V((x0, .355, -.70)), p @ V((x0, .355, .50)), .006, yellow, 8); block('Bunk lamp', (.05, .10, .26), soft_glow, place=p, at=(.44, .40, .62), r=.01); laptop(p @ T((.30, .20, .10)) @ turned('Z', -38) @ turned('X', 12), 'timeline'); [block('Photo', (.003, .10, .13), (paper, teal, yellow, poppy)[k], place=p @ T((-.472, .20 + .13 * (k % 2), .35 + .17 * (k // 2))) @ turned('X', 5 * (k - 1))) for k in range(4)]
        for z in (-1, 1): block('Bunk edge', (w, .04, .05), rack_white, place=p, at=(0, .0, z * (t / 2 - .025)), r=.01)

START, STOP = 7.72, 15.96
LAYOUT = {'left': ['gear', 'bench', 'gear', 'plants', 'stow', 'gear', 'doors', 'bunk'], 'right': ['galley', 'gear', 'glovebox', 'gear', 'doors', 'gear', 'stow', 'bunk'], 'top': ['panel', 'stow', 'doors', 'gear', 'panel', 'stow', 'doors', 'stow'], 'floor': ['doors', 'panel', 'stow', 'doors', 'gear', 'panel', 'doors', 'stow']}
piece('lab')
for side_, kinds in LAYOUT.items():
    for i, kind in enumerate(kinds): rack(wall(side_, START + WIDE_ * (i + .5)), kind, 3 * i + {'left': 1, 'right': 5, 'top': 9, 'floor': 14}[side_])
def corners(y0, y1, n):
    """The slanted corners: lamps along the upper two, pipes and cables along the lower two."""
    for sx in (-1, 1):
        for sz in (-1, 1):
            m = V((sx * .99, 0, sz * .99)); out = V((sx, 0, sz)).normalized(); q = lambda y: frame(m + V((0, y, 0)), out, V((0, 1, 0))); long = (y1 - y0) / n; block('Corner', (.262, .03, y1 - y0), rack_gray, place=q((y0 + y1) / 2), at=(0, .03, 0))
            for i in range(n):
                p = q(y0 + long * (i + .5))
                if sz > 0: block('Lamp box', (.16, .05, long * .80), rack_white, place=p, at=(0, .005, 0), r=.012); block('Lamp', (.10, .012, long * .74), strip, place=p, at=(0, -.022, 0), r=.004); prism('Vent', round_rect(.20, .07, .01), .004, .02, seam, place=p @ T((0, 0, long * .46)))
                else: [block('Pipe clip', (.25, .06, .03), rack_dark, place=p, at=(0, .0, e * long * .3), r=.006) for e in (-1, 1)]
            if sz < 0:
                for j, (u, r, mm) in enumerate(((-.09, .022, steel), (-.045, .013, wire), (-.018, .011, poppy), (.008, .013, wire), (.050, .026, silver), (.098, .015, teal))): sweep('Corner pipe', [q(y0 + (y1 - y0) * e / 60) @ V((u + .004 * math.sin(e * .9 + j * 2), -.012, 0)) for e in range(61)], circle(r, 10), mm, up=out)
corners(START, STOP, 8)
for y in [START + WIDE_ * i for i in range(9)]:
    for side_ in WAYS: block('Rack post', (.03, .05, TALL), steel if side_ in ('left', 'right') else rack_gray, place=wall(side_, y), at=(0, .02, 0), r=.004)
for side_, y, z, long in (('left', 9.3, .92, 1.6), ('left', 13.0, .92, 1.7), ('right', 10.6, .92, 1.8), ('right', 14.2, -.92, 1.6), ('left', 11.2, -.92, 1.8), ('floor', 10.3, .92, 1.5), ('floor', 13.4, -.92, 1.6), ('top', 11.7, .92, 1.7)): grab(wall(side_, y) @ T((0, -.004, z)), long)
for side_, y, z in (('right', 8.77, .05), ('left', 12.87, .1), ('right', 12.87, -.1)): grab(wall(side_, y) @ T((0, -.004, z)) @ turned('Y', 90), .55)
for x, y, show, turn_ in ((-.70, 10.55, 'cabin', 62), (.72, 12.2, 'attitude', -68), (.66, 8.62, 'timeline', -60)): reach_arm((math.copysign(1.06, x), y + .10, .15), (x * 1.05, y + .02, .07)); laptop(T((x, y, .04)) @ turned('Z', turn_) @ turned('X', 8), show)
hang([(-1.05, 9.9, .35), (-.80, 10.05, .05), (-.74, 10.4, .02), (-.70, 10.55, .05)]); hang([(1.05, 11.8, -.3), (.84, 11.9, -.24), (.80, 12.1, -.02), (.75, 12.2, .05)], .008, teal); hang([(-1.05, 8.2, .60), (-.86, 8.5, .34), (-.90, 9.0, .40), (-1.04, 9.3, .72)], .010, poppy); hang([(1.05, 9.9, .74), (.86, 10.3, .60), (.84, 10.9, .66), (1.05, 11.3, .80)], .012); hang([(-1.05, 11.2, .7), (-.60, 11.5, .90), (.1, 11.7, .95), (.95, 12.0, .72)], .013, silver)
def tether(a, b, m=None): hang([a, V(a).lerp(V(b), .4) + V((.05, 0, .06)), b], .004, m or poppy)
bag(T((-.62, 13.55, .80)) @ turned('X', -90) @ turned('Y', 14), (.46, .30, .34), bag_gray, 1); tether((-.62, 13.5, 1.05), (-.60, 13.5, .95))
block('Camera', (.13, .09, .10), rack_dark, place=T((.52, 9.65, .58)) @ turned('Z', 30) @ turned('X', 20), r=.012); lathe('Lens', [(.042, 0), (.042, .10), (.048, .105), (.048, .14), (.040, .14), (.036, .10), (.0005, .10)], rubber_, 32, place=T((.52, 9.65, .58)) @ turned('Z', 30) @ turned('X', 20) @ T((0, -.04, 0)) @ turned('X', 90)); tether((.54, 9.7, .62), (.98, 9.9, .92), web)
for a, k in ((90, 0), (97, 1)): block('Checklist', (.17, .012, .23), paper, place=T((-.98, 12.1 + .22 * k, .42)) @ turned('Z', a) @ turned('X', 4 + 5 * k), r=.002)
for x, y, z in ((.98, 13.5, .80), (-.98, 14.3, .55)): lathe('Fire bottle', [(.0005, 0), (.065, .01), (.07, .05), (.07, .36), (.045, .42), (.02, .44), (.02, .49), (.0005, .49)], red_, 32, place=T((x * .92, y, z - .5)))
# The far wall, with its hatch and what hangs round it.
def bulkhead(y, way, hole=.62, shut=True, high=.0):
    """A wall across the room with a round hatch in it. way is which side the room is on."""
    q = T((0, y, high)) @ turned('X', 90 * way); face = lathe('Bulkhead', [(hole, 0), (1.95, 0), (1.95, -.05), (hole, -.05)], rack_white, 96, place=q, closed=True); lathe('Hatch rim', [(hole - .02, -.10), (hole - .02, .05), (hole + .02, .07), (hole + .09, .07), (hole + .11, .05), (hole + .11, 0)], rack_dark, 96, place=q); lathe('Hatch rim band', [(hole + .112, .012), (hole + .125, .012), (hole + .125, .030), (hole + .112, .030)], poppy, 96, place=q, closed=True)
    for k in range(20): lathe('Rim bolt', [(.011, .07), (.011, .078), (.0005, .08)], steel, 6, place=q @ turned('Z', 18 * k) @ T((hole + .055, 0, 0)))
    if shut:
        lathe('Hatch', [(hole - .03, -.03), (hole - .03, .015), (hole - .08, .03), (.22, .05), (.20, .035), (.0005, .035)], rack_gray, 96, place=q); lathe('Hatch window', [(.13, .036), (.13, .06), (.10, .062), (.10, .04)], rack_dark, 40, place=q); lathe('Hatch window dark', [(.10, .045), (.0005, .045)], seam, 32, place=q)
        for k in range(6): q_ = q @ turned('Z', 60 * k + 15); block('Hatch rib', (.32, .05, .03), rack_white, place=q_, at=(.40, 0, .04), r=.008); block('Hatch dog', (.09, .06, .04), steel, place=q_, at=(hole - .05, 0, .05), r=.008)
        sweep('Hatch wheel', [(.20 * math.cos(2 * math.pi * k / 40), .20 * math.sin(2 * math.pi * k / 40), .13) for k in range(40)], circle(.013, 12), poppy, closed=True, place=q); [rod('Hatch spoke', q @ V((.12 * math.cos(a), .12 * math.sin(a), .06)), q @ V((.20 * math.cos(a), .20 * math.sin(a), .13)), .009, steel, 10) for a in (.5, 2.07, 3.64, 5.21)]
piece('far wall'); lathe('Lab hull', [(1.96, START - .2), (1.96, STOP + .1)], seam, 96, place=along()); lathe('Node hull', [(1.30, 3.4), (1.96, 3.5), (1.96, 3.9)], seam, 96, place=along()); bulkhead(STOP, 1)
for x, z, w, h, m_ in ((-.86, -.80, .36, .42, canvas_), (.86, -.82, .36, .38, bag_gray), (.88, .82, .32, .36, bag_blue)): bag(T((x, STOP - .02, z)), (w, .26, h), m_, 1)
STICKERS = ((-.78, .82, .075, teal, yellow), (-.94, .66, .06, poppy, paper), (-.62, .93, .06, yellow, rack_dark), (.60, .96, .065, paper, teal))
for x, z, r, m1, m2 in STICKERS: q = T((x, STOP - .002, z)) @ turned('X', 90); lathe('Crew badge', [(r, 0), (r, .004), (r * .82, .005)], m1, 40, place=q); lathe('Crew badge', [(r * .82, .005), (.0005, .005)], m2, 40, place=q); prism('Badge star', [(r * (.62 if k % 2 == 0 else .26) * math.sin(math.pi * k / 4), r * (.62 if k % 2 == 0 else .26) * math.cos(math.pi * k / 4)) for k in range(8)], -.008, 0, m1, place=T((x, STOP - .002, z)))
# A toy rocket on a string by the way in: it shows when there's no weight.
toy = T((.34, 8.35, .62)) @ turned('X', 38) @ turned('Y', 32); piece('toy'); lathe('Toy rocket', [(.0005, 0), (.030, .0), (.036, .04), (.036, .13), (.028, .18), (.0005, .215)], paper, 32, place=toy); lathe('Toy nose', [(.0305, .170), (.022, .195), (.0005, .220)], poppy, 32, place=toy); [prism('Toy fin', [(.030, .0), (.066, -.02), (.066, .02), (.034, .065)], -.004, .004, poppy, place=toy @ turned('Z', 120 * k)) for k in range(3)]; tether((.40, 8.33, 1.06), toy @ V((0, 0, .21)))

# The node: a way out on each side, and the big window in its floor.
piece('node'); N0, N1, MID_Y, GAP = 3.55, 7.50, 5.2, .66
def plate(side, hole, m=None):
    """A wall of padded panels round an opening."""
    p = wall(side, MID_Y); w = N1 - N0; off = (N0 + N1) / 2 - MID_Y; off = off if side in ('top', 'right') else -off
    if (p.to_3x3() @ V((1, 0, 0))).y < 0: off = -((N0 + N1) / 2 - MID_Y)
    else: off = (N0 + N1) / 2 - MID_Y
    o = block('Node wall', (w, .06, TALL + .02), m or rack_white, place=p, at=(off, .03, 0)); carve(o, [lathe('Hole', [(hole, -.3), (hole, .3)], rack_white, 96, place=p @ turned('X', 90), caps=True)])
    lathe('Node rim', [(hole + .11, -.004), (hole + .10, .035), (hole + .02, .045), (hole - .01, .03), (hole - .01, -.10)], rack_dark, 96, place=p @ turned('X', 90)); lathe('Node rim band', [(hole + .112, 0), (hole + .127, 0), (hole + .127, .014), (hole + .112, .014)], poppy, 96, place=p @ turned('X', 90), closed=True); [lathe('Node bolt', [(.011, .043), (.011, .050), (.0005, .052)], steel, 6, place=p @ turned('Y', 15 * k) @ T((hole + .06, 0, 0)) @ turned('X', 90)) for k in range(24)]; return p, off, w
DOME_R = .84
for side_, hole in (('left', GAP), ('right', GAP), ('top', GAP), ('floor', DOME_R)):
    p, off, w = plate(side_, hole)
    for e in (-1, 1):  # Padding and bags in what is left beside the opening.
        x0 = e * (hole + .16); x1 = off + e * (w / 2 - .03); wide_ = abs(x1 - x0)
        for z in (-.45, .45): block('Pad', (wide_, .05, .86), padded, place=p, at=((x0 + x1) / 2, -.018, z), r=.022)
        if side_ != 'floor' and wide_ > .7: bag(p @ T(((x0 + x1) / 2, -.03, -.42)), (min(.62, wide_ - .1), .20, .46), (canvas_, bag_blue, bag_gray)[tone(int(e > 0), len(side_)) % 3]); q = p @ T(((x0 + x1) / 2, -.045, .40)); prism('Screen edge', round_rect(.46, .32, .015), -.02, .02, rack_dark, place=q); pane('Screen', .42, .28, SHOWN[('orbit', 'cabin', 'attitude')[tone(len(side_), int(e > 0)) % 3]], q, -.0205)
corners(N0, N1, 3)
for e in (-1, 1): grab(wall('floor', MID_Y) @ T((0, -.03, 0)) @ turned('Y', 90 if e > 0 else -90) @ T((0, 0, -1.10)), 1.0); grab(wall('top', MID_Y) @ T((e * 1.05, -.03, 0)) @ turned('Y', 90), .8)
floor_ = T((0, MID_Y, 0)); lathe('Dome wall', [(DOME_R - .002, -FACE - .10), (DOME_R - .002, -1.62), (1.00, -1.80), (1.12, -1.96), (1.12, -2.12)], padded, 96, place=floor_)
for k in range(8): a = math.radians(45 * k); bent = [(DOME_R - .03, -1.12), (DOME_R - .03, -1.62), (.97, -1.80)]; sweep('Dome seam', [floor_ @ V((r * math.cos(a), r * math.sin(a), z)) for r, z in bent], round_rect(.03, .02, .006), rack_dark, up=(math.cos(a), math.sin(a), 0))
sweep('Dome lamp', [floor_ @ V((.835 * math.cos(math.radians(3 * k)), .835 * math.sin(math.radians(3 * k)), -1.30)) for k in range(120)], round_rect(.018, .03, .006), soft_glow, closed=True); sweep('Dome rail', [floor_ @ V((.77 * math.cos(math.radians(3 * k)), .77 * math.sin(math.radians(3 * k)), -1.52)) for k in range(120)], circle(.013, 12), poppy, closed=True); [rod('Dome rail foot', floor_ @ V((.77 * math.cos(math.radians(45 * k + 22)), .77 * math.sin(math.radians(45 * k + 22)), -1.52)), floor_ @ V((.84 * math.cos(math.radians(45 * k + 22)), .84 * math.sin(math.radians(45 * k + 22)), -1.52)), .009, steel, 10) for k in range(8)]
dome(T((0, 5.2, -2.0)) @ turned('X', 180), 1.15, .95, False)
piece('node ends')
q = wall('top', MID_Y) @ T((0, -.0, 0)) @ turned('X', 90); lathe('Top hatch', [(GAP - .02, -.06), (GAP - .02, .0), (GAP - .07, .02), (.0005, .02)], rack_gray, 96, place=q); [block('Hatch rib', (.44, .05, .03), rack_white, place=q @ turned('Z', 60 * k), at=(.34, 0, .03), r=.008) for k in range(6)]; sweep('Hatch wheel', [(.17 * math.cos(2 * math.pi * k / 40), .17 * math.sin(2 * math.pi * k / 40), .10) for k in range(40)], circle(.012, 12), poppy, closed=True, place=q)
bulkhead(N0, -1, .56, False); bulkhead(N1 + .10, 1, .80, False); bulkhead(N1 + .13, -1, .80, False)
lathe('Neck inside', [(.54, 0), (.54, 3.5)], padded, 64, place=along(0, 0, 0)); q = T((0, .1, 0)) @ turned('X', -90); lathe('Port lid', [(.54, 0), (.0005, 0)], rack_gray, 48, place=q); lathe('Neck lamp', [(.53, .35), (.51, .35), (.51, .42), (.53, .42)], soft_glow, 64, place=along(), closed=True)
q = out_x(-FACE, MID_Y, 0, -1); lathe('Side way', [(GAP - .002, .10), (GAP - .002, 1.0), (.80, 1.0), (1.55, 1.3), (1.55, 4.5), (.0005, 4.6)], rack_white, 64, place=q); block('Side room lamp', (.12, 2.4, .02), strip, place=T((-3.8, MID_Y, 1.40)) @ turned('Z', 90)); [bag(T((-4.6, MID_Y + y, z)) @ turned('Z', 90), (.62, .5, .52), m_) for y, z, m_ in ((-.5, -.6, canvas_), (.3, -.7, bag_gray), (.2, .1, canvas_), (-.55, .1, bag_blue))]

lathe('Side way', [(GAP - .002, .10), (GAP - .002, .70), (.96, .98)], padded, 96, place=out_x(FACE, MID_Y, 0, 1))

# The living room: thick cloth held up by air, with a table in the middle and beds round the wall.
piece('home'); HOME, LONG, BIG = out_x(2.0, 5.2, 0, 1), 6.2, 2.72; CX = 5.1
def fat(z): e = z / LONG; return .95 + (BIG - .95) * max(0., 1 - abs(2 * e - 1) ** 3.2) ** .5
nz, nx, lobes = 60, 240, 20; v = []
for j in range(nz + 1):
    for i in range(nx): a = 2 * math.pi * i / nx; z = LONG * j / nz; k = fat(z) * (.985 - .030 * abs(math.sin(a * lobes / 2)) ** .55); v.append((k * math.cos(a), k * math.sin(a), z))
o = facing(thing('Home cloth', v, [(j * nx + i, j * nx + (i + 1) % nx, (j + 1) * nx + (i + 1) % nx, (j + 1) * nx + i) for j in range(nz) for i in range(nx)], padded, place=HOME, smooth=80)); o.data.flip_normals()
def hw(a, x, r=0.): """A place on the round wall, a degrees up from +y, x along the room."""; a = math.radians(a); d = V((0, math.cos(a), math.sin(a))); return V((x, 5.2, 0)) + d * (fat(x - 2.0) * .955 - r), d
for k in range(lobes): a = 360 * k / lobes; sweep('Home strap', [hw(a, 2.0 + LONG * e / 40, .012)[0] for e in range(2, 39)], round_rect(.075, .012, .004, 2), web if k % 5 == 0 else bag_gray, up=hw(a, 5)[1])
for x in (3.7, 6.5): sweep('Home hoop', [hw(5 * k, x, .03)[0] for k in range(72)], round_rect(.05, .05, .012), steel, closed=True, up=(1, 0, 0))
for a in (52, 128): sweep('Home lamp', [hw(a, 3.75 + 2.7 * e / 20, .06)[0] for e in range(21)], round_rect(.09, .03, .01), strip, up=hw(a, 5)[1]); sweep('Home lamp box', [hw(a, 3.72 + 2.76 * e / 20, .035)[0] for e in range(21)], round_rect(.15, .03, .01), rack_white, up=hw(a, 5)[1])
FLOOR = -1.55; half_ = math.sqrt((BIG * .95) ** 2 - FLOOR ** 2) - .05; block('Home floor', (3.4, half_ * 2, .05), rack_gray, at=(CX, 5.2, FLOOR - .03), r=.01); [block('Floor joint', (.012, half_ * 2, .004), seam, at=(CX + x, 5.2, FLOOR)) for x in (-1.1, 0, 1.1)]; [block('Floor joint', (3.4, .012, .004), seam, at=(CX, 5.2 + y, FLOOR)) for y in (-1.05, 0, 1.05)]
table = T((CX, 5.2, FLOOR)); lathe('Table leg', [(.20, 0), (.18, .03), (.07, .07), (.07, .88), (.22, .93), (.0005, .93)], steel, 40, place=table); prism('Table top', round_rect(1.75, 1.05, .30, 8), 0, .035, wood, place=table @ T((0, 0, .935)) @ turned('X', 90)); sweep('Table edge', [table @ V((x, y, .95)) for x, y in round_rect(1.80, 1.10, .32, 8)], circle(.014, 10), poppy, closed=True); [rod('Foot rail', table @ V((-.75, y, .16)), table @ V((.75, y, .16)), .016, poppy, 12) for y in (-.62, .62)]; [rod('Foot rail leg', table @ V((x, y, 0)), table @ V((x, y, .16)), .012, steel, 10) for x in (-.7, 0, .7) for y in (-.62, .62)]
top_ = table @ T((0, 0, .972)); [block('Meal tray', (.34, .24, .015), rack_gray, place=top_ @ T((x, y, 0)) @ turned('Z', r), r=.006) for x, y, r in ((-.5, -.30, 4), (.45, -.32, -6), (-.42, .30, 176), (.52, .28, 184))]
for i, (x, y) in enumerate(((-.56, -.30), (-.42, -.28), (.40, -.32), (.54, -.30), (-.46, .31), (.50, .29), (.05, .02), (.14, -.03))): block('Food', (.11, .14, .035), silver_pouch if i % 3 else yellow, place=top_ @ T((x, y, .03)) @ turned('Z', 20 * i), r=.012)
laptop(top_ @ T((-.05, .30, .0)) @ turned('Z', 168), 'orbit'); lathe('Drink', [(.0005, 0), (.035, .0), (.04, .02), (.04, .11), (.012, .14), (.012, .17), (.0005, .17)], teal, 24, place=T((CX + .35, 4.95, -.16)) @ turned('X', 32)); block('Floating food', (.11, .03, .14), silver_pouch, place=T((CX - .30, 5.0, -.10)) @ turned('Z', 30) @ turned('Y', 24), r=.012)
def bed(a, x, m_, seed):
    """A sleeping corner on the wall: a padded box, open on the room's side."""
    c_, d = hw(a, x, .04); q = frame(c_, d, (0, 0, 1) if abs(d.z) < .9 else (0, 1, 0))
    for e in (-1, 1): block('Bed side', (.04, .62, 1.95), rack_white, place=q, at=(e * .42, -.26, 0), r=.015); block('Bed end', (.84, .62, .04), rack_white, place=q, at=(0, -.26, e * .96), r=.015)
    block('Bed back', (.80, .04, 1.9), padded, place=q, at=(0, -.02, 0), r=.015); block('Sleeping bag', (.58, .20, 1.40), m_, place=q, at=(-.04, -.14, -.12), r=.09); block('Pillow', (.38, .12, .24), canvas_, place=q, at=(-.04, -.13, .68), r=.05); block('Bed lamp', (.05, .10, .24), soft_glow, place=q, at=(.385, -.30, .62), r=.01); [sweep('Bed strap', [q @ V((-.36, -.04, z)), q @ V((-.32, -.25, z)), q @ V((.24, -.25, z)), q @ V((.30, -.04, z))], round_rect(.04, .006, .002, 2), web, up=(0, 0, 1)) for z in (-.5, .1)]
    [block('Photo', (.003, .10, .13), (paper, teal, yellow, poppy)[(k + seed) % 4], place=q @ T((-.396, -.22 - .13 * (k % 2), .35 + .17 * (k // 2))) @ turned('X', 5 * (k - 1))) for k in range(4)]; sweep('Curtain rail', [q @ V((-.42, -.56, .90)), q @ V((.42, -.56, .90))], circle(.010, 8), steel, up=(0, 0, 1)); w_ = .15; sheet_ = [(-.42 + w_ * 1.6 * k / 24, -.56 + .022 * math.sin(k * 1.35)) for k in range(25)]; thing('Curtain', [q @ V((x_, y_, z)) for z in (-.90, .90) for x_, y_ in sheet_], [(k, k + 1, k + 26, k + 25) for k in range(24)], m_, smooth=80)
for a, x, m_, seed in ((8, 4.30, bag_blue, 0), (8, 5.90, teal, 1), (172, 4.30, teal, 2), (172, 5.90, bag_blue, 3)): bed(a, x, m_, seed)
for a, x, size, m_ in ((78, 4.3, (.7, .34, .5), canvas_), (100, 4.5, (.6, .30, .5), bag_gray), (84, 5.9, (.7, .36, .5), canvas_), (103, 6.0, (.55, .3, .45), bag_blue), (75, 5.1, (.5, .28, .42), bag_gray)):
    c_, d = hw(a, x, .02); q = frame(c_, d, (0, 1, 0)); bag(q, size, m_, 1)
    for i in range(6): u = (i / 5 - .5) * (size[0] + .08); sweep('Net', rounded([q @ V((u, 0, -size[2] * .62)), q @ V((u, -size[1] - .02, -size[2] * .55)), q @ V((u, -size[1] - .02, size[2] * .55)), q @ V((u, 0, size[2] * .62))], .10, 5, False), circle(.005, 6), web, up=q.to_3x3() @ V((1, 0, 0)))
    for i in range(5): u = (i / 4 - .5) * (size[2] + .08); sweep('Net', rounded([q @ V((-size[0] * .58, 0, u)), q @ V((-size[0] * .54, -size[1] - .022, u)), q @ V((size[0] * .54, -size[1] - .022, u)), q @ V((size[0] * .58, 0, u))], .10, 5, False), circle(.005, 6), web, up=q.to_3x3() @ V((0, 0, 1)))
for k in range(9): a = 40 + 100 * k / 8; b_ = a + 100 / 8; p0, p1 = hw(a, 7.0, .10)[0], hw(b_, 7.0, .10)[0]; hang([p0, (p0 + p1) / 2 - hw((a + b_) / 2, 7.0)[1] * .07, p1], .004); prism('Pennant', [(-.055, 0), (.055, 0), (0, -.13)], -.002, .002, (poppy, paper, teal, yellow)[k % 4], place=frame((p0 + p1) / 2 - hw((a + b_) / 2, 7.0)[1] * .07, (1, 0, 0)))
# The room's far end: a round window with a seat of padding round it.
q = out_x(2.0 + LONG - .02, 5.2, 0, -1); lathe('End ring', [(1.06, .0), (.98, .10), (.62, .12), (.58, .08), (.58, -.25)], rack_white, 96, place=q); lathe('End rim', [(.70, .118), (.69, .150), (.60, .150), (.575, .12), (.575, -.02)], rack_dark, 96, place=q); lathe('End rim band', [(.705, .115), (.72, .115), (.72, .130), (.705, .130)], poppy, 96, place=q, closed=True); [lathe('Rim bolt', [(.011, .15), (.011, .158), (.0005, .16)], steel, 6, place=q @ turned('Z', 18 * k) @ T((.645, 0, 0))) for k in range(20)]; lathe('End glass', [(.575, .03), (.0005, .03)], glass_, 64, place=q)
bike = T((6.35, 6.5, FLOOR)) @ turned('Z', 200); block('Bike frame', (.10, .85, .10), rack_white, place=bike, at=(0, 0, .30), r=.02); lathe('Bike wheel', [(.24, -.045), (.26, -.03), (.26, .03), (.24, .045), (.0005, .045)], rack_dark, 48, place=bike @ T((.0, -.30, .36)) @ turned('Y', 90)); lathe('Bike wheel cap', [(.12, .046), (.10, .056), (.0005, .056)], poppy, 32, place=bike @ T((0, -.30, .36)) @ turned('Y', 90)); rod('Bike post', bike @ V((0, .28, .30)), bike @ V((0, .34, .92)), .028, steel, 16); block('Bike seat', (.20, .30, .07), rubber_, place=bike, at=(0, .34, .95), r=.03); rod('Bike stem', bike @ V((0, -.34, .45)), bike @ V((0, -.44, 1.12)), .028, steel, 16); rod('Bike bar', bike @ V((-.24, -.40, 1.12)), bike @ V((.24, -.40, 1.12)), .016, poppy, 14); laptop(bike @ T((0, -.50, 1.16)), 'attitude'); [block('Bike foot', (.5, .08, .05), rack_dark, place=bike, at=(0, y, .025), r=.01) for y in (-.36, .36)]; [rod('Bike strut', bike @ V((0, y, .05)), bike @ V((0, y, .30)), .03, rack_white, 14) for y in (-.36, .36)]

piece('people lab'); copy(REACH, T((-.10, 10.5, -1.02)) @ turned('Z', -88)); copy(REST, T((.30, 13.4, -.85)) @ turned('Z', 160) @ turned('X', 14))
piece('people dome'); copy(LOOK, T((.10, 6.28, -1.02)) @ turned('X', 78) @ turned('Z', 6))
piece('people home'); copy(REST, T((CX + .75, 5.98, FLOOR + .04)) @ turned('Z', 14)); copy(REACH, T((CX + .10, 4.22, FLOOR + .06)) @ turned('Z', 172))

VIEWS = {  # Eye, target, lens, brightness, shape, the sun, and who is there.
    'lab': ((-.30, 7.95, .30), (.12, 12.5, -.10), 15, .05, (16, 10), (-.6, -.5, .62), ('lab',)), 'lab back': ((.45, 15.4, .35), (-.12, 10.5, -.05), 15, .05, (16, 10), (-.6, -.5, .62), ('lab',)),
    'dome': ((-.62, 3.95, .62), (.12, 5.75, -1.25), 14, .55, (16, 10), (-.35, .2, .92), ('dome',)), 'node': ((.55, 3.75, .15), (-.10, 7.0, -.15), 13, .15, (16, 10), (-.6, -.5, .62), ()),
    'home': ((2.95, 5.75, .62), (6.3, 5.0, -.50), 13, 1.15, (16, 10), (.85, -.4, .3), ('home',)), 'bunks': ((-.10, 13.2, .10), (.9, 15.3, -.05), 16, .15, (16, 10), (-.6, -.5, .62), ())}
def shoot(view, wide=1200, samples=48):
    import os
    os.makedirs(ROOT + 'out/station', exist_ok=True); eye, to, lens_, bright, (a, b), sun, who = VIEWS[view]; s.camera = camera(view, eye, to, lens_); sky(sun, 3.5, bright)
    for n in ('lab', 'dome', 'home'): bpy.data.collections[KIND + 'people ' + n].hide_render = n not in who
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/station/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
