"""What stands in the station's rooms: racks with equipment, bags, laptops, rails and lamps. Run after parts.py.
A rack's place has x along the room, z across the wall and y out through it."""
rack_white = paint('rack white', '#e3e0d8', .5, grain=.10, grain_size=700, edge=.004, wear=.35); rack_gray = paint('rack gray', '#9da0a1', .48, grain=.10, edge=.004, wear=.35); rack_dark = paint('rack dark', '#34383d', .5, grain=.15, edge=.003, wear=.2); seam = paint('seam', '#1c1e21', .7, edge=0)
canvas_ = blanket('bag', '#ded8c9', .010, 7, .9); bag_gray = blanket('gray bag', '#84898c', .010, 7, .9); bag_blue = blanket('blue bag', '#4b6076', .010, 7, .9); web = paint('webbing', '#26282b', .8, grain=.4, grain_size=1800, edge=0); padded = blanket('padding', '#d6cebc', .012, 5, .85)
wood = paint('table top', '#a9794a', .5, grain=.3, grain_size=90, edge=.004, wear=.3, mottle='#96683c'); strip = paint('strip light', '#fff7ea', glow=26.); soft_glow = paint('soft light', '#ffdba8', glow=11.); grow = paint('grow light', '#ff9ad8', glow=14.); leaf = paint('leaf', '#3f8a34', .55, edge=0); leaf2 = paint('young leaf', '#78b545', .55, edge=0); soil = paint('soil', '#3a2c20', .95, edge=0)
paper = paint('paper', '#eceadf', .8, edge=0); rubber_ = paint('rubber', '#1d1e20', .7, edge=.002); yellow = paint('yellow', '#d9a21b', .5, edge=.001); teal = paint('teal', '#2d7f86', .55, edge=.001); red_ = paint('bottle red', '#b3271c', .35, edge=.002); silver_pouch = paint('pouch', '#c9ccce', .28, .85, grain=.8, grain_size=120, edge=0)
def picture(name, glow, rough=.13):
    m = paint('display ' + name, '#030508', rough, coat=1., edge=0); n, l = m.node_tree.nodes, m.node_tree.links; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(ROOT + 'art/crew-cabin/displays/' + name + '.png', check_existing=True); t.extension = 'EXTEND'
    b = shader(m, 'BSDF_PRINCIPLED'); l.new(t.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow; return m
SHOWN = {n: picture(n, 1.3) for n in ('attitude', 'cabin', 'orbit', 'timeline', 'land', 'arm', 'arm-hand', 'arm-elbow')}
def tone(*n): return pick(*n)

# A wall's place: x runs along the room, z across the wall, and y points out through it.
FACE, TALL, WIDE_, GLASS_AT = 1.08, 1.80, 1.03, .96  # How far each wall is from the middle, how tall a rack is, how much room it takes along the wall, and how far behind its face a window's glass is.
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
    elif kind == 'window':
        for e in (-1, 1):  # Lockers over and under it.
            block('Rack', (w, .60, .56), seam, place=p, at=(0, .32, e * .62)); block('Door', (w - .02, .03, .546), rack_white if (seed + e) % 3 else rack_gray, place=p, at=(0, .012, e * .62), r=.012); [prism('Door latch', round_rect(.045, .10, .010), -.014, .0, poppy if e < 0 else rack_dark, place=p @ T((x * (w / 2 - .07), 0, e * .62))) for x in (-1, 1)]; prism('Door label', round_rect(.20, .05, .004), -.006, 0, paper, place=p @ T((-.16, 0, e * .62 + .19)))
        n = 64; rows = [(.0, 1., .0), (.05, .975, .0), (.60, .72, .45), (GLASS_AT - .05, .50, 1.)]; v = []
        for y, k, round_ in rows:  # A padded way out to the glass: square here and round there.
            for i in range(n): a = 2 * math.pi * i / n; c, s_ = math.cos(a), math.sin(a); q = (abs(c) ** 8 + abs(s_) ** 8) ** (-1 / 8); m_ = V((c * q * w / 2 * k, s_ * q * .34 * k)).lerp(V((c * .235, s_ * .235)), round_); v.append((m_.x, y, m_.y))
        thing('Window way', v, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rows) - 1) for i in range(n)], padded, place=p, smooth=60)
        q = p @ T((0, GLASS_AT, 0)) @ turned('X', 90); lathe('Window rim', [(.27, .03), (.26, .06), (.215, .06), (.205, .04), (.205, -.03)], rack_dark, 64, place=q); lathe('Window band', [(.262, .056), (.276, .056), (.276, .040), (.262, .040)], poppy, 64, place=q, closed=True); lathe('Window lamp', [(.30, .055), (.33, .075)], soft_glow, 64, place=q); lathe('Window glass', [(.206, 0), (.0005, 0)], glass_, 48, place=q)
        grab(p @ T((0, -.004, -.31)), .62)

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
def tether(a, b, m=None): hang([a, V(a).lerp(V(b), .4) + V((.05, 0, .06)), b], .004, m or poppy)
