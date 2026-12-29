"""What makes it a working ship: ribs with insulation between them, ducts, cables, equipment racks, bags, nets, handrails and tie-downs."""
quilt_ = paint('insulation', '#cfc8b8', .85, grain=.5, grain_size=1100, edge=0, wear=.25); canvas_ = paint('bag', '#d9d3c4', .9, grain=.6, grain_size=900, edge=0, wear=.25); bag_gray = paint('gray bag', '#7f858a', .9, grain=.6, grain_size=900, edge=0); web = paint('webbing', '#26282b', .8, grain=.4, grain_size=1800, edge=0); hose = paint('duct', '#b9bab6', .55, .2, edge=0); red_ = paint('bottle', '#b3271c', .35, edge=0); wire_ = paint('cable', '#2b2d30', .6, edge=0); wire2 = paint('light cable', '#c9c5ba', .6, edge=0); case_ = paint('rack face', '#b4b7b6', .42, .35, grain=.1, grain_size=800, wear=.3)
def pad_on(a0, a1, z0, z1, thick=.045, cell=.27, r=IN):
    """A stitched cushion on the wall."""
    wide, tall = r * math.radians(a1 - a0), z1 - z0; nx, nz = int(wide / .028), int(tall / .028); cx, cz = max(1, round(wide / cell)), max(1, round(tall / cell)); v = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            s, t = i / nx, j / nz; e = min(1, min(s, 1 - s) * wide / .05, min(t, 1 - t) * tall / .05); u, w = s * cx % 1, t * cz % 1; d = min(min(u, 1 - u) * wide / cx, min(w, 1 - w) * tall / cz)
            v.append(at(a0 + (a1 - a0) * s, r - .003 - thick * math.sqrt(1 - (1 - e) ** 2) * (.45 + .55 * min(1, d / .07) ** .6), z0 + tall * t))
    o = thing('Insulation', v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)], quilt_, smooth=80)
    if o.data.polygons[0].normal.dot(at(a0, 1)) > 0: o.data.flip_normals()

piece('ribs')
OPEN = [a for a in range(0, 181, 15)]; UPPER = [195, 210, 330, 345]
for a in OPEN + UPPER:
    z0 = .02 if a <= 180 else DECK; bar('Rib', [at(a, IN - .035, z0), at(a, IN - .035, 5.04)], .05, .07, case_)
    for k in range(int((5.0 - z0) / .21)): lathe('Rib bolt', [(.011, 0), (.011, .006), (.0005, .007)], dark_metal, 8, place=on_wall(a + .001, z0 + .12 + .21 * k, IN - .070) @ turned('X', 90))
for a in range(0, 360, 15): bar('Dome rib', [at(a, r - .02, z - .03) for r, z in DOME[2:-10]], .045, .06, case_)
for i in (13, 24): r, z = DOME[i]; bar('Dome ring', arc(0, 360, r - .02, z - .035, 144)[:-1], .05, .06, case_, closed=True)
bar('Wall ring', arc(-1, 181, IN - .045, 2.62, 90), .08, .09, case_)
piece('insulation')
for a in range(0, 180, 15): pad_on(a + 1, a + 14, 2.72, 4.60)
for a in (180, 195, 330, 345): pad_on(a + 1, a + 14, DECK + .15, 4.60)
for a in range(-150, -30, 15): pad_on(a + .5, a + 14.5, DECK + .10, WIN_Z - WIN[1] / 2 - .16)
ends = [-150] + [x for a in WINDOWS for x in (a - HALF_WIN, a + HALF_WIN)] + [-30]
for a0, a1 in zip(ends[::2], ends[1::2]):  # Beside the windows, and between them.
    a0, a1 = a0 + (2 if a0 > -150 else .5), a1 - (2 if a1 < -30 else .5)
    if a1 - a0 > 3: pad_on(a0, a1, WIN_Z - WIN[1] / 2 - .12, 4.98)
    elif a1 > a0: bar('Window post', [at((a0 + a1) / 2, IN - .03, WIN_Z - WIN[1] / 2 - .12), at((a0 + a1) / 2, IN - .03, 5.0)], max(.05, math.radians(a1 - a0) * IN), .06, frame_dark)
for a in (0, 165): pad_on(a + 1, a + 14, .12, 2.52)

piece('ducts')
def duct_run(a0, a1, r, z, fat=.105):
    n = int(abs(a1 - a0) * r * math.pi / 180 / .035); path = arc(a0, a1, r, z, n)
    o = sweep('Duct', path, circle(1, 18), hose, smooth=60)
    for i, p in enumerate(path):  # A ribbed hose.
        q = fat * (1 if i % 2 else .90)
        for k in range(18): w = o.data.vertices[i * 18 + k]; w.co = p + (w.co - p) * q
    for a in range(int(a0) + 8, int(a1), 15): lathe('Duct clamp', [(fat + .004, -.02), (fat + .010, -.02), (fat + .010, .02), (fat + .004, .02)], dark_metal, 32, place=frame(at(a, r, z), at(a + 90, 1)) @ turned('X', 90), closed=True)
duct_run(2, 178, IN - .17, 4.80); duct_run(182, 209, IN - .17, 4.80); duct_run(331, 358, IN - .17, 4.80)
for a in (22.5, 67.5, 112.5, 157.5):
    p = on_wall(a, 4.52, IN - .15); block('Vent box', (.34, .16, .22), warm_white, place=p, r=.015)
    for k in range(5): block('Vent slot', (.28, .012, .014), frame_dark, place=p, at=(0, -.08, -.07 + .035 * k))
for j, (m, z, th) in enumerate(((wire_, 2.50, .017), (wire2, 2.455, .013), (wire_, 2.42, .011), (poppy, 2.39, .009))):
    sweep('Cable run', [at(a, IN - .05 - .012 * (j % 2), z + .006 * math.sin(a * 1.7 + j)) for a in range(2, 179, 2)], circle(th, 8), m)
for a in (52, 128):
    for j in range(3): sweep('Cable drop', [at(a + j * .45, IN - .05, z) for z in (2.45, 2.0, 1.6)] + [at(a + j * .45, IN - .07, 1.5)], circle(.011, 8), (wire_, wire2, poppy)[j], up=(1, 0, 0))
for k, a in enumerate((100, 101.6, 103)): sweep('Pipe', [at(a, r - .075, z - .03) for r, z in ([(IN, z) for z in (2.7, 3.4, 4.2, 5.1)] + DOME[4:-14:2])], circle((.022, .016, .016)[k], 12), (metal, poppy, metal)[k], up=at(a + 90, 1))

piece('racks')
def rack(a0, a1, seed):
    """Boxes of equipment in a frame, two wide, each with handles and something different on its face."""
    r = 3.72; mid = (a0 + a1) / 2; half = (a1 - a0) / 2; sector('Rack', r + .03, IN - .08, a0, a1, .02, 2.36, frame_dark, .01)
    for a in (a0 + .3, mid, a1 - .3): bar('Rack post', [at(a, r + .015, .02), at(a, r + .015, 2.36)], .045, .04, case_)
    rows = (.08, .50, .84, 1.10, 1.44, 1.78, 2.04, 2.32); show = {(0, 4): 'cabin', (1, 3): 'orbit', (0, 6): 'timeline'} if seed else {(1, 4): 'attitude', (0, 3): 'cabin'}
    for side_ in (0, 1):
        for k, (z0, z1) in enumerate(zip(rows, rows[1:])):
            a = mid + half * (side_ - .5); wide = 2 * r * math.sin(math.radians(half / 2)) - .06; tall = z1 - z0 - .03; q = frame(at(a, r - .005, (z0 + z1) / 2), at(a, 1)); kind = (k * 3 + side_ * 2 + seed) % 5
            block('Rack box', (wide, .05, tall), warm_white if (k + side_ + seed) % 3 == 0 else case_, place=q, at=(0, .02, 0), r=.005)
            for x in (-1, 1): sweep('Rack handle', rounded([(x * (wide / 2 - .03), 0, -tall * .3), (x * (wide / 2 - .03), -.045, -tall * .3), (x * (wide / 2 - .03), -.045, tall * .3), (x * (wide / 2 - .03), 0, tall * .3)], .015, 4, False), circle(.007, 8), metal, up=(1, 0, 0), place=q)
            if (side_, k) in show and tall > .2: h = min(tall - .05, .26); prism('Rack screen edge', round_rect(h * 1.55 + .02, h + .02, .008), -.012, 0, frame_dark, place=q); pane('Rack screen', h * 1.55, h, picture(show[side_, k], .9), q, -.0125)
            elif kind == 0:
                for i in range(4): prism('Rack slot', round_rect(wide - .20, .010, .004), -.007, 0, frame_dark, place=q @ T((0, 0, -tall * .27 + tall * .18 * i)))
            elif kind == 1:
                for i in range(3): t_ = q @ T((-.12 + .12 * i, -.004, 0)) @ turned('X', 90); lathe('Gauge', [(.042, 0), (.042, .012), (.036, .014), (.036, .008), (.0005, .008)], dark_metal, 28, place=t_); block('Gauge hand', (.004, .028, .003), poppy, place=t_ @ turned('Z', 35 - 50 * i), at=(0, .012, .010))
            elif kind == 2:
                for i in range(6): lathe('Switch', [(.010, 0), (.010, .004), (.004, .006), (.004, .022), (.0005, .024)], metal, 10, place=q @ T((-.15 + .06 * i, -.004, .03)) @ turned('X', 90)); prism('Switch light', circle(.006, 10), -.008, 0, poppy if i == 2 else glow_soft, place=q @ T((-.15 + .06 * i, 0, -.04)))
            elif kind == 3: prism('Rack latch', round_rect(.07, .03, .008), -.016, 0, poppy, place=q); prism('Rack label', round_rect(.13, .035, .003), -.006, 0, frame_dark, place=q @ T((0, 0, tall * .28)))
            else:
                for i in range(3): lathe('Plug', [(.022, 0), (.022, .03), (.012, .036), (.0005, .036)], dark_metal, 16, place=q @ T((-.1 + .1 * i, -.004, 0)) @ turned('X', 90))
                sweep('Lead', curve([q @ V((-.1, -.04, 0)), q @ V((-.05, -.11, -.05)), q @ V((.05, -.11, -.05)), q @ V((.1, -.04, 0))], 6), circle(.008, 8), poppy)
rack(4, 30, 0); rack(150, 176, 1)

piece('stowage')
def soft(p, size, m=canvas_, straps=2):
    """A soft bag against the wall, held by straps. p's y points out through the wall."""
    x, y, z = size; o = block('Bag', size, m, place=p, at=(0, -y / 2, 0), r=min(size) * .28)
    for k in range(straps):
        u = x * ((k + 1) / (straps + 1) - .5) * 1.15; ring = rounded([(u, 0, -z / 2 - .004), (u, -y - .004, -z / 2 - .004), (u, -y - .004, z / 2 + .004), (u, 0, z / 2 + .004)], min(size) * .28, 6, False); sweep('Strap', ring, round_rect(.036, .006, .002, 2), web, up=(1, 0, 0), place=p @ T((.0, 0, 0))); block('Buckle', (.05, .012, .04), metal, place=p, at=(u, -y - .008, .03), r=.003)
    prism('Bag tag', round_rect(.09, .05, .004), -y - .003, -y + .02, warm_white, place=p @ T((0, 0, -z * .22)))
block_ = [(a, k) for k, a in enumerate(range(40, 141, 9))]
for a, k in block_:
    if a in (49, 130): continue
    soft(on_wall(a, 2.02, IN - .03), (.56, .34, .46), bag_gray if k % 4 == 2 else canvas_)
sector('Bag shelf', 4.02, IN - .02, 36, 144, 1.735, 1.76, case_, .004); bar('Shelf edge', arc(36, 144, 4.02, 1.79, 60), .02, .06, poppy)
for a, z, w in ((18, 3.15, .8), (32, 3.2, .7), (148, 3.2, .7), (75, 3.15, .8), (60, 3.15, .7)):  # Big bags in nets, high on the wall.
    p = on_wall(a, z, IN - .06); soft(p, (w, .40, .62), canvas_ if a != 60 else bag_gray, 0)
    for i in range(7): x = (i / 6 - .5) * (w + .06); sweep('Net', rounded([(x, 0, -.36), (x, -.415, -.34), (x, -.415, .34), (x, 0, .36)], .13, 5, False), circle(.005, 6), web, up=(1, 0, 0), place=p)
    for i in range(6): h = (i / 5 - .5) * .66; sweep('Net', rounded([(-w / 2 - .03, 0, h), (-w / 2 - .03, -.417, h), (w / 2 + .03, -.417, h), (w / 2 + .03, 0, h)], .13, 5, False), circle(.005, 6), web, place=p)
piece('worktop things')
for name_, a, tilt in (('orbit', 72, 0), ('cabin', 90, 0), ('attitude', 108, 0)): q = on_wall(a, 1.33, IN - .10); prism('Wall screen edge', round_rect(.60, .38, .02), -.03, .06, frame_dark, place=q); pane('Wall screen', .56, .34, picture(name_, .9), q, -.031)
for a in (45, 58, 122, 136): q = on_wall(a, 1.30, IN - .16); block('Galley box', (.52, .30, .42), case_, place=q, r=.012); prism('Galley door', round_rect(.34, .32, .02), -.165, -.14, frame_dark, place=q @ T((-.06, 0, 0))); prism('Galley latch', round_rect(.03, .12, .01), -.175, -.14, poppy, place=q @ T((.17, 0, .05))); [lathe('Knob', [(.018, 0), (.016, .02), (.0005, .021)], dark_metal, 16, place=q @ T((.2, -.15, -.07 - .06 * i)) @ turned('X', 90)) for i in range(2)]
bar('Worktop rail', arc(37, 143, 3.79, .84, 70), .028, .02, poppy)
for k in range(8): rod('Worktop rail post', at(38 + 14.8 * k, 3.79, .84), at(38 + 14.8 * k, 3.85, .87), .008, metal)
for a in (76, 90, 104): block('Checklist', (.21, .15, .012), warm_white, place=T(at(a, 2.72, .768)) @ turned('Z', a + 84), r=.002); [block('Table strap', (.03, .56, .003), web, place=T(at(a + 4.5, 2.69, .762)) @ turned('Z', a - 85.5))]

piece('handholds')
def handhold(p, long):
    sweep('Handhold', rounded([(-long / 2, 0, 0), (-long / 2, -.075, 0), (long / 2, -.075, 0), (long / 2, 0, 0)], .03, 6, False), round_rect(.034, .020, .008), poppy, place=p)
    for x in (-long / 2, long / 2): block('Handhold foot', (.06, .012, .06), metal, place=p, at=(x, -.004, 0), r=.004)
for a in (-160, -20): handhold(on_wall(a, DECK + 1.1, IN - .05), .55)
for a in (90, 45, 135): handhold(on_wall(a, 3.85, IN - .05), .7)
for a in (-121, -59): handhold(frame(at(a, 1.60, 1.3), at(a, 1)) @ turned('Y', 90), .5)
piece('floor')
for a in range(0, 360, 30):
    for r0, z in ((1.64, .001),) + (((1.60, DECK + .001),) if 182 < a < 358 else ()): bar('Floor track', [at(a, r0, z), at(a, 3.75 if z < 1 else IN - .06, z)], .035, .008, case_)
for r in (2.35, 3.2): bar('Floor joint', arc(0, 360, r, .001, 144)[:-1], .010, .004, frame_dark, closed=True); bar('Floor joint', arc(-177, -3, r, DECK + .001, 90), .010, .004, frame_dark)
for a in (52, 66, 80, 100, 114, 128): sweep('Foot loop', curve([at(a - 1.6, 3.62, .004), at(a - .8, 3.62, .07), at(a + .8, 3.62, .07), at(a + 1.6, 3.62, .004)], 6), round_rect(.04, .006, .002, 2), web, up=at(a, 1))
piece('safety')
for a, r, z0 in ((33.5, 4.18, .30), (147, 4.18, .30)):
    lathe('Fire bottle', [(.0005, 0), (.07, .01), (.075, .05), (.075, .42), (.05, .49), (.022, .51), (.022, .56), (.0005, .56)], red_, 32, place=T(at(a, r, z0 + 1.0))); sweep('Fire hose', curve([at(a, r - .02, z0 + 1.54), at(a - .5, r - .12, z0 + 1.50), at(a - .7, r - .13, z0 + 1.25)], 6), circle(.012, 8), wire_)
    for z in (.1, .36): lathe('Bottle band', [(.077, -.015), (.082, -.015), (.082, .015), (.077, .015)], metal, 32, place=T(at(a, r, z0 + 1.0 + z)), closed=True)
for k in range(3): p = at(-37 - 0 * k, 0) if 0 else at(-9 + 3.4 * k, 4.22); lathe('Oxygen bottle', [(.0005, .06), (.07, .07), (.10, .12), (.10, 1.20), (.06, 1.30), (.022, 1.32), (.022, 1.40), (.0005, 1.40)], metal, 32, place=T(p)); [lathe('Oxygen band', [(.102, -.02), (.108, -.02), (.108, .02), (.102, .02)], poppy, 32, place=T(p + V((0, 0, z))), closed=True) for z in (.35, .95)]
piece('bed things')
for a0, a1 in ((-142, -110), (-175, -143.5)):
    for z in (.42, 1.50):
        for a in (a0 + 11, a0 + 19): sweep('Bed strap', [at(a, r, z + .115 + .03 * math.sin(math.pi * (r - 3.56) / .82)) for r in (3.56, 3.7, 3.9, 4.1, 4.3, 4.38)], round_rect(.045, .005, .002, 2), web)
        soft(on_wall(a1 - 5, z + .52, IN - .02), (.42, .16, .26), bag_gray, 1)
