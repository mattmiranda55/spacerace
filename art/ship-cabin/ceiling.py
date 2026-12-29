"""The dome over the room: ribs, insulation, access panels round the middle, lamps, ducts, bags and a way to climb along it."""
quilt_ = paint('insulation', '#cfc8b8', .85, grain=.5, grain_size=1100, edge=0, wear=.25); canvas_ = paint('bag', '#d9d3c4', .9, grain=.6, grain_size=900, edge=0, wear=.25); bag_gray = paint('gray bag', '#7f858a', .9, grain=.6, grain_size=900, edge=0); web = paint('webbing', '#26282b', .8, grain=.4, grain_size=1800, edge=0); case_ = paint('rack face', '#b4b7b6', .42, .35, grain=.1, grain_size=800, wear=.3); hose = paint('duct', '#b9bab6', .55, .2, edge=0); lamp_ = paint('dome lamp', '#fffaf2', glow=30.)
def over(s, in_=0.):
    """A place on the dome, s steps along its outline from the wall, and how far in from it: (radius, height)."""
    s = max(0, min(len(DOME) - 1.001, s)); i = int(s); (r0, z0), (r1, z1) = DOME[i], DOME[i + 1]; d = V((r1 - r0, z1 - z0)).normalized(); return r0 + (r1 - r0) * (s - i) - d.y * in_, z0 + (z1 - z0) * (s - i) + d.x * in_
def dome(a, s, in_=0.): r, z = over(s, in_); return at(a, r, z)
def on_dome(a, s, in_=0.):
    """A frame on the dome: x runs round it, y points out through it and z climbs it."""
    y = (dome(a, s) - dome(a, s, 1)).normalized(); z = (dome(a, s + .5) - dome(a, s - .5)).normalized(); x = y.cross(z); m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = dome(a, s, in_); return m
def dome_pad(a0, a1, s0, s1, thick=.045, cell=.30):
    """A stitched cushion on the dome."""
    long = sum((dome(0, s0 + (s1 - s0) * (k + 1) / 20) - dome(0, s0 + (s1 - s0) * k / 20)).length for k in range(20)); nx, nz = 34, int(long / .03); cz = max(1, round(long / cell)); cx = 4 if s0 < 13 else 3; v = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            q, t = i / nx, j / nz; r = over(s0 + (s1 - s0) * t)[0]; wide = math.radians(a1 - a0) * r; e = min(1, min(q, 1 - q) * wide / .05, min(t, 1 - t) * long / .05); u, w = q * cx % 1, t * cz % 1; d = min(min(u, 1 - u) * wide / cx, min(w, 1 - w) * long / cz)
            v.append(dome(a0 + (a1 - a0) * q, s0 + (s1 - s0) * t, .004 + thick * math.sqrt(1 - (1 - e) ** 2) * (.45 + .55 * min(1, d / .07) ** .6)))
    o = thing('Insulation', v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)], quilt_, smooth=80)
    if o.data.polygons[0].normal.dot(at(a0, 1)) > 0: o.data.flip_normals()
S1, S2, S3 = 13, 24, 37  # The two rings, and where the panels end.
piece('dome frame')
for a in range(0, 360, 15): bar('Dome rib', [dome(a, s, .03) for s in range(1, S3 + 2)], .05, .07, case_); [lathe('Rib bolt', [(.011, 0), (.011, .006), (.0005, .007)], dark_metal, 8, place=on_dome(a, s, .065) @ turned('X', 90)) for s in range(3, S3, 3)]
for s in (S1, S2, S3 + 1): bar('Dome ring', [dome(a, s, .035) for a in range(0, 360, 3)], .07, .06, case_, closed=True)
piece('dome padding')
for a in range(0, 360, 15): dome_pad(a + 1, a + 14, 1.5, S1 - .8); dome_pad(a + 1.2, a + 13.8, S1 + .8, S2 - .8)
piece('dome panels')  # Behind these are the tanks in the nose.
for k, a in enumerate(range(0, 360, 15)):
    s0, s1 = S2 + .9, S3 - .1; e = lambda q, s: dome(a + 7.5 + q * (5.9 - .06 * (s - s0)), s, .02); n = 8; rim = [(-1, s0 + (s1 - s0) * j / n) for j in range(n + 1)] + [(1, s1 - (s1 - s0) * j / n) for j in range(n + 1)]
    v = [e(q, s) for s in [s0 + (s1 - s0) * j / n for j in range(n + 1)] for q in (-1, 0, 1)]; o = thing('Dome panel', v, [(3 * j + i, 3 * j + i + 1, 3 * j + i + 4, 3 * j + i + 3) for j in range(n) for i in range(2)], warm_white if k % 4 else case_, smooth=60)
    if o.data.polygons[0].normal.dot(at(a, 1)) > 0: o.data.flip_normals()
    m = o.modifiers.new('Thick', 'SOLIDIFY'); m.thickness = .02; m.offset = -1
    for q, s in [(-.86, s0 + .6), (.86, s0 + .6), (-.82, s1 - .8), (.82, s1 - .8), (-.84, (s0 + s1) / 2), (.84, (s0 + s1) / 2)]: lathe('Panel screw', [(.014, 0), (.014, .005), (.0005, .006)], metal, 10, place=on_dome(a + 7.5 + q * (5.9 - .06 * (s - s0)), s, .024) @ turned('X', 90))
    if k % 3 == 1:
        for j in range(6): block('Vent slot', (.26, .012, .014), frame_dark, place=on_dome(a + 7.5, S2 + 5 + .75 * j, .026))
    elif k % 3 == 2: sweep('Panel pull', rounded([(-.07, 0, 0), (-.07, -.045, 0), (.07, -.045, 0), (.07, 0, 0)], .015, 5, False), circle(.008, 8), poppy, place=on_dome(a + 7.5, S2 + 4, .02))
piece('dome lamps')
for a in (22.5, 67.5, 112.5, 157.5, 202.5, 247.5, 292.5, 337.5):
    q = on_dome(a, S2 - 1.0, .10); block('Lamp box', (.62, .09, .14), frame_dark, place=q, r=.012); block('Lamp face', (.56, .010, .085), lamp_, place=q, at=(0, -.047, 0), r=.004)
    for x in (-.27, .27): block('Lamp foot', (.05, .08, .05), metal, place=q, at=(x, .06, 0))
piece('dome climb')  # A line of holds from the wall up to the hatch, for floating along.
for a in (60, 240):
    for s in (4.5, 9.5, 17, 21.5, 28.5, 33.5):
        q = on_dome(a, s, .065); sweep('Handhold', rounded([(0, 0, -.19), (0, -.075, -.19), (0, -.075, .19), (0, 0, .19)], .03, 6, False), round_rect(.034, .020, .008), poppy, up=(1, 0, 0), place=q); [block('Handhold foot', (.06, .012, .06), metal, place=q, at=(0, -.004, z), r=.004) for z in (-.19, .19)]
piece('dome bags')
for a, m in ((82.5, canvas_), (127.5, bag_gray), (37.5, canvas_), (7.5, canvas_), (172.5, canvas_)):  # Over the main floor, where nobody hits their head.
    p = on_dome(a, 7.2, .05); w, h, y = .78, .62, .36; block('Bag', (w, y, h), m, place=p, at=(0, -y / 2, 0), r=.10); prism('Bag tag', round_rect(.09, .05, .004), -y - .003, -y + .02, warm_white, place=p @ T((0, 0, -.15)))
    for u in (-.22, .22): sweep('Strap', rounded([(u, 0, -h / 2 - .004), (u, -y - .004, -h / 2 - .004), (u, -y - .004, h / 2 + .004), (u, 0, h / 2 + .004)], .10, 6, False), round_rect(.036, .006, .002, 2), web, up=(1, 0, 0), place=p); block('Buckle', (.05, .012, .04), metal, place=p, at=(u, -y - .008, .03), r=.003)
piece('dome wires')
for a, colors in ((150, (frame_dark, warm_white, poppy)), (30, (frame_dark, poppy)), (315, (frame_dark, warm_white))):
    for k, m in enumerate(colors): sweep('Cable', [dome(a + (1.5 + .35 * k) * 4.4 / over(s)[0], s, .075) for s in range(2, S3 + 1)], circle(.013, 8), m, up=at(a + 90, 1))
    for s in (5, 11, 18, 29): block('Cable clip', (.16, .03, .035), metal, place=on_dome(a + 1.9 * 4.4 / over(s)[0], s, .075), r=.004)
for a in (75, 195, 285): q = on_dome(a, S1, .07); lathe('Smoke alarm', [(.075, 0), (.075, .025), (.055, .045), (.0005, .05)], warm_white, 32, place=q @ turned('X', 90)); lathe('Alarm light', [(.010, .045), (.0005, .056)], poppy, 10, place=q @ turned('X', 90) @ T((.03, 0, 0)))
