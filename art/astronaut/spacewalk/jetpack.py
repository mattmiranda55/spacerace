"""The jet pack: two white towers beside the suit's own pack, joined behind it, with an arm to each hand. Everything follows the chest. Run after build.py and float.py.
It has 24 nozzles, three on each of its eight corners, like NASA's MMU of 1984, and holds 12 kg of nitrogen. STYLES are the versions to pick from:
shell: a hard cover over the two tanks. slim: one rounded body, with four thin tanks inside the towers (9 liters each, at 350 bar) and nothing on the back. canvas: a quilted cover over the tanks and a bar of lamps above the helmet."""
STYLES = globals().get('STYLES') or ('shell', 'slim', 'canvas')
white_ = paint('jet white', '#e6e3dc', .40, grain=.10, grain_size=700, edge=.004, wear=.28); plate_ = paint('jet plate', '#c9c5bb', .46, grain=.10, grain_size=700, edge=.003, wear=.25); dark_ = paint('jet dark', '#2b2e33', .48, grain=.2, grain_size=1200, edge=.003, wear=.2); orange_ = paint('jet orange', '#cf5a28', .45, edge=.002, wear=.15)
kevlar = paint('jet tank', '#b08238', .34, coat=.55, grain=.5, grain_size=260, edge=0, mottle='#c79a4c'); nozzle_ = paint('jet nozzle', '#55524e', .38, 1., edge=0); bore = paint('jet bore', '#040404', .8, edge=0); lens = paint('jet lamp', '#fff4dc', glow=7.); mirror = paint('jet mirror', '#c9ccd0', .12, 1., edge=0); quilt_ = paint('jet quilt', '#dcd8ce', .86, grain=.75, grain_size=900, edge=0, wear=.25); web_ = paint('jet web', '#30343a', .88, grain=.9, grain_size=900, edge=0)
turned = lambda axis, deg: Matrix.Rotation(math.radians(deg), 4, axis); moved = lambda *p: Matrix.Translation(p)
on = lambda o: rigid(o, 'Chest')
MIDX, TOP_Z, LOW_Z, REAR = .352, 1.700, .905, .415  # A tower's middle, its upper and lower corner boxes, and the front of the plate behind the suit.
def upright(name, pts, r, x, wide, m, round_=.012):
    """A side view in (y, z), as wide as it says."""
    o = prism(name, [tuple(p) for p in rounded(pts, r, 6)], -wide / 2, wide / 2, m, place=moved(x, 0, 0) @ Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Diagonal((1, -1, 1, 1))); facing(o)
    b = o.modifiers.new('Round', 'BEVEL'); b.width = round_; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50); return o
def nozzle(at_, d):
    q = moved(*at_) @ V(d).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    on(lathe('Jet nozzle plate', [(.0290, -.004), (.0290, .0020), (.0275, .0035), (.0205, .0035)], dark_, 40, place=q)); on(lathe('Jet nozzle', [(.0205, .0020), (.0205, .0085), (.0180, .0095), (.0165, .0085), (.0075, -.012), (.0005, -.012)], nozzle_, 40, place=q)); on(lathe('Jet bore', [(.0078, -.0110), (.0005, -.0110)], bore, 24, place=q))
def write_on(text, place, size, m):
    c = bpy.data.curves.new('Jet mark', 'FONT'); c.body = text; c.font = bpy.data.fonts.load(sorted(__import__('glob').glob(ROOT + 'game/Assets/Menus/Fonts/Jost*.ttf'))[0], check_existing=True); c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.resolution_u = 6
    t = bpy.data.objects.new('Jet mark', c); me = bpy.data.meshes.new_from_object(t); bpy.data.objects.remove(t); o = bpy.data.objects.new('Jet mark', me); me.materials.clear(); me.materials.append(m); INTO.objects.link(o); o.matrix_world = place; return on(o)

def lamp_of(x, y, z, r, deep=.075, m=None):
    """A big round lamp that looks ahead: a bowl, a thick ring, a mirror and a bulb behind glass."""
    q = moved(x, y, z) @ turned('X', 90); on(lathe('Jet lamp body', [(.0005, -deep), (r * .55, -deep), (r * .95, -deep * .55), (r * 1.13, -.006), (r * 1.16, .004), (r * 1.13, .014), (r * 1.02, .016), (r * .98, .008)], m or dark_, 56, place=q))
    on(lathe('Jet lamp ring', [(r * 1.03, .0155), (r * 1.03, .0185), (r * .97, .0185), (r * .95, .006)], mirror, 56, place=q)); on(lathe('Jet lamp mirror', [(r * .97, .007), (r * .72, .001), (r * .70, .001)], mirror, 56, place=q)); on(lathe('Jet lamp', [(r * .86, .004), (r * .5, .009), (.0005, .011)], lens, 48, place=q))
    for i in range(3): on(block('Jet lamp bar', (r * 1.92, .0035, .0035), dark_, place=moved(x, y - .0175, z + (i - 1) * r * .52) @ Matrix.Diagonal((1. if i == 1 else .86, 1, 1, 1)), r=.0008))
def soft_box(name, size, at_, r, m, step=.012, cells=None, puff=0., dome=0.):
    """A box with round corners and an even mesh. cells and puff stitch it like a quilt; dome swells its back."""
    h = V(size) / 2; core = V((h.x - r, h.y - r, h.z - r)); v, f, seen = [], [], {}
    def put(p):
        key = tuple(round(c * 1e5) for c in p)
        if key in seen: return seen[key]
        c = V([max(-core[i], min(core[i], p[i])) for i in range(3)]); d = p - c; n = d.normalized() if d.length > 1e-9 else V((0, 0, 0)); w = c + n * r
        if dome: w.y += dome * max(0, 1 - (w.x / h.x) ** 2) * max(0, 1 - (w.z / h.z) ** 4) * max(0, w.y / h.y)
        if cells:
            lines = [abs((w[i] / size[i] + .5) * cells[i] % 1 - .5) for i in (0, 2)]; near = min((.5 - lines[k]) * size[i] / cells[i] for k, i in enumerate((0, 2)) if abs(n[i]) < .8); w += n * puff * (1 - math.exp(-(near / .016) ** 1.2)) - n * puff * .5
        seen[key] = len(v); v.append(w); return seen[key]
    for ax in range(3):
        u, w_ = (ax + 1) % 3, (ax + 2) % 3; nu, nw = max(2, round(size[u] / step)), max(2, round(size[w_] / step))
        for s_ in (-1, 1):
            grid = []
            for i in range(nu + 1):
                row = []
                for j in range(nw + 1): p = V((0, 0, 0)); p[ax] = s_ * h[ax]; p[u] = -h[u] + size[u] * i / nu; p[w_] = -h[w_] + size[w_] * j / nw; row.append(put(p))
                grid.append(row)
            f += [(grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]) for i in range(nu) for j in range(nw)]
    return on(facing(thing(name, v, f, m, place=moved(*at_), smooth=50)))
def screws(x, k, spots, r=.0050):
    for y, z in spots: on(lathe('Jet bolt', [(r, 0), (r, .0018), (.0005, .0026)], nozzle_, 12, place=moved(x, y, z) @ turned('Y', k * 90)))
def number(x, k, y, z, size): write_on('1', moved(x, y, z) @ Matrix(((0, 0, k, 0), (k, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), size, dark_)
def rail_on(x, k, y, z, long=.145): on(sweep('Jet handhold', rounded([V((x, y, z - long / 2)), V((x + k * .046, y, z - long / 2)), V((x + k * .046, y, z + long / 2)), V((x, y, z + long / 2))], .020, 6, False), circle(.0085, 14), orange_, up=(0, 1, 0)))
def corner(k, z, up, y0, y1, ups, m=None, wide=.186, high=.160):
    x = k * MIDX; on(upright('Jet corner', [(y0, z - high / 2), (y1, z - high / 2), (y1, z + high / 2), (y0, z + high / 2)], .035, x, wide, m or white_, .016))
    for y, back in ((y0 + .045, -1), (y1 - .045, 1)): nozzle((x + k * (wide / 2 - .001), y, z), (k, 0, 0)); nozzle((x, y0 if back < 0 else y1, z), (0, back, 0))
    for y in ups: nozzle((x, y, z + up * (high / 2 - .001)), (0, 0, up))
def beacon(y, z): on(rod('Jet mast', (0, y, z - .05), (0, y, z + .030), .0055, dark_, 14)); on(lathe('Jet beacon', [(.013, 0), (.013, .008), (.010, .020), (.0005, .025)], lens, 24, place=moved(0, y, z + .028)))
def arm_and_clamps(k):
    for z in (1.400, 1.280): on(block('Jet clamp', (.052, .046, .034), nozzle_, at=(k * .246, .245, z), r=.006)); on(block('Jet clamp lever', (.012, .060, .014), orange_, at=(k * .258, .200, z), r=.003))
    # The arm. It slides, for longer or shorter arms, and ends in a box that leans the way the hand does.
    AXIS = V((-k * .325, .300, .895)).normalized(); FIST = V((k * .262, -.452, 1.330)); fwd = V((0, -1, 0)); fwd = (fwd - AXIS * fwd.dot(AXIS)).normalized(); side_ = fwd.cross(AXIS); q = Matrix((side_, -fwd, AXIS)).transposed().to_4x4(); q.translation = FIST
    root, tip = V((k * .348, .200, 1.090)), V((k * .318, -.420, 1.150)); d = (tip - root).normalized(); part = lambda t: root.lerp(tip, t)
    on(lathe('Jet elbow', [(.0005, -.052), (.036, -.052), (.040, -.048), (.040, .048), (.036, .052), (.0005, .052)], dark_, 48, place=moved(k * .348, .168, 1.090) @ turned('Y', 90))); on(block('Jet elbow plate', (.120, .050, .120), white_, at=(k * .348, .192, 1.090), r=.012))
    on(sweep('Jet arm', [part(.05), part(.66)], round_rect(.066, .056, .014), white_)); on(sweep('Jet arm slide', [part(.60), part(.97)], round_rect(.050, .041, .010), nozzle_)); on(sweep('Jet arm collar', [part(.645), part(.695)], round_rect(.076, .066, .014), dark_)); on(block('Jet arm lock', (.018, .040, .020), orange_, place=moved(*(part(.67) + V((k * .042, 0, 0)))), r=.004))
    on(sweep('Jet arm stripe', [part(.54), part(.57)], round_rect(.0672, .0572, .014), orange_))
    on(block('Jet control box', (.092, .150, .056), white_, place=q @ moved(0, .012, -.128), r=.013)); on(block('Jet control face', (.076, .134, .006), dark_, place=q @ moved(0, .012, -.0995), r=.002)); on(block('Jet control foot', (.046, .070, .060), dark_, place=moved(*(q @ V((0, .03, -.165)))), r=.010))
    on(lathe('Jet boot', [(.026, -.098), (.024, -.088), (.021, -.084), (.020, -.076), (.016, -.072), (.0135, -.060)], black, 32, place=q))
    if k > 0:  # The left hand moves: a short bar with a flat knob, pushed and pulled.
        on(lathe('Jet grip', [(.0125, -.066), (.0135, -.045), (.0150, .000), (.0135, .044), (.0180, .050), (.0215, .058), (.0205, .070), (.0005, .075)], dark_, 32, place=q))
    else:  # The right hand turns: a stick with a button on top.
        on(lathe('Jet grip', [(.0130, -.066), (.0165, -.040), (.0145, -.012), (.0160, .015), (.0145, .042), (.0195, .056), (.0185, .074), (.0005, .080)], dark_, 32, place=q)); on(lathe('Jet button', [(.0085, .074), (.0085, .083), (.0005, .085)], orange_, 24, place=q))
    for i in range(3): on(lathe('Jet switch', [(.0050, -.097), (.0045, -.088), (.0030, -.083), (.0005, -.082)], nozzle_ if i else orange_, 16, place=q @ moved(-.024 + .024 * i, .066, 0)))

def shell_():
    for k in (-1, 1):
        x = k * MIDX; on(upright('Jet tower', [(.185, LOW_Z), (.455, LOW_Z), (.455, TOP_Z), (.215, TOP_Z), (.185, 1.52)], .02, x, .150, white_)); corner(k, TOP_Z, 1, .135, .500, (.335, .455)); corner(k, LOW_Z, -1, .135, .500, (.180, .455))
        for z, up in ((TOP_Z, 1), (LOW_Z, -1)): on(block('Jet joint', (.160, .290, .012), dark_, at=(x, .320, z - up * .086), r=.003))
        on(upright('Jet cover', [(.225, 1.045), (.415, 1.045), (.415, 1.560), (.225, 1.560)], .018, x + k * .073, .008, plate_, .002)); screws(x + k * .077, k, [(y, z) for y in (.238, .402) for z in (1.058, 1.3025, 1.547)]); number(x + k * .0776, k, .320, 1.440, .150); rail_on(x + k * .072, k, .320, 1.165); on(block('Jet stripe', (.004, .022, .515), orange_, at=(x + k * .0755, .4375, 1.3025), r=.001))
        # A box on each shoulder with a big lamp in it.
        on(block('Jet lamp box', (.132, .130, .122), white_, at=(x, .222, TOP_Z + .128), r=.022)); lamp_of(x, .152, TOP_Z + .130, .048, .03); arm_and_clamps(k)
    on(block('Jet back', (.560, .022, .700), dark_, at=(0, REAR + .011, 1.300), r=.006))
    soft_box('Jet shell', (.560, .270, .740), (0, REAR + .150, 1.300), .060, white_, dome=.020)
    B = REAR + .150 + .135  # The shell's back, before it swells.
    soft_box('Jet spine', (.150, .050, .560), (0, B + .006, 1.300), .020, dark_)
    for i in range(9): on(block('Jet fin', (.112, .020, .008), nozzle_, at=(0, B + .034, 1.165 + i * .024), r=.002))
    on(lathe('Jet gauge', [(.0330, -.010), (.0330, .010), (.0285, .013), (.0285, .008), (.0005, .008)], nozzle_, 48, place=moved(0, B + .030, 1.490) @ turned('X', -90))); on(lathe('Jet gauge face', [(.0282, .0085), (.0005, .0085)], white_, 40, place=moved(0, B + .030, 1.490) @ turned('X', -90))); on(block('Jet gauge hand', (.0030, .002, .0220), orange_, place=moved(0, B + .0400, 1.490) @ turned('Y', 40) @ moved(0, 0, .008)))
    for k in (-1, 1):
        for z in (1.520, 1.080): on(block('Jet latch', (.062, .030, .026), dark_, at=(k * .180, B + .006, z), r=.006)); on(block('Jet latch pull', (.044, .012, .014), orange_, at=(k * .180, B + .024, z), r=.003))
    on(sweep('Jet lift handle', rounded([V((-.075, REAR + .150, 1.660)), V((-.075, REAR + .150, 1.712)), V((.075, REAR + .150, 1.712)), V((.075, REAR + .150, 1.660))], .020, 6, False), circle(.0095, 14), orange_, up=(0, 1, 0))); beacon(REAR + .220, 1.690)

def slim_():
    y0, y1, OUTER, INNER = .150, .520, .448, .262; ring = rounded([(-OUTER, y0), (-INNER, y0), (-INNER, REAR), (INNER, REAR), (INNER, y0), (OUTER, y0), (OUTER, y1), (-OUTER, y1)], [.045, .030, .020, .020, .030, .045, .085, .085], 10); n = len(ring); lo, hi = .900, 1.695
    def level(z0, z1, m, name, grow=0.):
        c = V((0, .335)); q = [(p[0] + math.copysign(grow, p[0]) * (abs(p[0]) > .3), p[1] + (grow if p[1] > .47 else -grow if p[1] < .2 else 0)) for p in ring]; o = facing(thing(name, [(x, y, z) for z in (z0, z1) for x, y in q], [tuple(reversed(range(n))), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)], m, smooth=40))
        b = o.modifiers.new('Round', 'BEVEL'); b.width = .022 if m is white_ else .004; b.segments = 4; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(60); return on(o)
    level(lo + .070, hi - .070, white_, 'Jet body'); level(lo - .085, lo + .060, white_, 'Jet foot', .004); level(hi - .060, hi + .085, white_, 'Jet crown', .004)
    for z in (lo + .065, hi - .065): level(z - .012, z + .012, dark_, 'Jet joint', -.006)
    for k in (-1, 1):
        x = k * MIDX
        for z, up in ((hi + .012, 1), (lo - .012, -1)):
            for y in (.215, .430): nozzle((k * (OUTER + .003), y, z), (k, 0, 0))
            for y in (.300, .440): nozzle((x, y, z + up * .072), (0, 0, up))
            nozzle((x - k * .012, y1 + .003, z), (0, 1, 0))
        nozzle((x, y0 - .003, lo - .012), (0, -1, 0)); nozzle((x + k * .052, y0 - .003, hi + .048), (0, -1, 0))
        soft_box('Jet lamp housing', (.150, .060, .128), (x, y0 - .012, hi + .008 - .002), .028, dark_); lamp_of(x, y0 - .044, hi + .006, .051, .02)
        on(block('Jet stripe', (.004, .250, .020), orange_, at=(k * (OUTER + .0005), .330, 1.560), r=.001)); number(k * (OUTER + .001), k, .330, 1.430, .150); rail_on(k * (OUTER - .004), k, .330, 1.165, .190); arm_and_clamps(k)
        # A door on each side of the back, over the tanks' valves.
        on(prism('Jet door', round_rect(.215, .440, .030), -.004, .003, plate_, place=moved(k * .235, y1 + .001, 1.300))); [on(lathe('Jet bolt', [(.0055, 0), (.0055, .0022), (.0005, .0030)], nozzle_, 12, place=moved(k * .235 + dx, y1 + .004, 1.300 + dz) @ turned('X', -90))) for dx in (-.088, .088) for dz in (-.198, 0, .198)]; on(block('Jet latch pull', (.060, .014, .016), orange_, at=(k * .235, y1 + .010, 1.440), r=.004))
    on(prism('Jet vent', round_rect(.175, .440, .022), -.004, .003, dark_, place=moved(0, y1 + .001, 1.300)))
    for i in range(12): on(block('Jet fin', (.140, .018, .009), nozzle_, at=(0, y1 + .010, 1.128 + i * .026), r=.002))
    on(lathe('Jet gauge', [(.0290, -.004), (.0290, .010), (.0250, .013), (.0250, .008), (.0005, .008)], nozzle_, 48, place=moved(0, y1 + .004, 1.470) @ turned('X', -90))); on(lathe('Jet gauge face', [(.0247, .0085), (.0005, .0085)], white_, 40, place=moved(0, y1 + .004, 1.470) @ turned('X', -90))); on(block('Jet gauge hand', (.0028, .002, .0190), orange_, place=moved(0, y1 + .0140, 1.470) @ turned('Y', 40) @ moved(0, 0, .007)))
    on(sweep('Jet lift handle', rounded([V((-.080, .470, hi + .080)), V((-.080, .470, hi + .125)), V((.080, .470, hi + .125)), V((.080, .470, hi + .080))], .018, 6, False), circle(.0095, 14), orange_, up=(0, 1, 0))); beacon(.495, hi + .110)

def canvas_():
    for k in (-1, 1):
        x = k * MIDX; soft_box('Jet tower cover', (.158, .285, .660), (x, .322, 1.3025), .030, quilt_, .010, (1, 1, 4), .010); corner(k, TOP_Z, 1, .135, .500, (.180, .455)); corner(k, LOW_Z, -1, .135, .500, (.180, .455))
        for z in (1.020, 1.585): on(sweep('Jet web', [V((x + dx, y, z)) for dx, y in rounded([(-.0865, .172), (.0865, .172), (.0865, .472), (-.0865, .472)], .030, 6)], round_rect(.004, .030, .001), web_, closed=True))
        on(prism('Jet patch', round_rect(.120, .150, .014), -.002, .003, web_, place=moved(x + k * .0855, .322, 1.400) @ Matrix(((0, k, 0, 0), (k, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))))); write_on('1', moved(x + k * .0890, .322, 1.400) @ Matrix(((0, 0, k, 0), (k, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), .125, white_); rail_on(x + k * .076, k, .322, 1.165); arm_and_clamps(k)
        # The bar over the helmet, with four lamps on it.
        lamp_of(k * .068, .262, 1.985, .046, .060); lamp_of(k * .184, .268, 1.975, .046, .060)
        for x_ in (.068, .184): on(block('Jet lamp foot', (.030, .040, .030), dark_, at=(k * x_, .300, 1.985 - .058), r=.005))
        for z in (1.420, 1.180):  # Straps with orange buckles that hold the cover down.
            on(block('Jet buckle', (.050, .014, .042), orange_, at=(k * .125, REAR + .311, z), r=.004)); on(block('Jet buckle bar', (.034, .018, .010), dark_, at=(k * .125, REAR + .313, z), r=.002))
    on(sweep('Jet bar', rounded([V((-MIDX, .330, TOP_Z + .070)), V((-MIDX + .03, .310, 1.905)), V((MIDX - .03, .310, 1.905)), V((MIDX, .330, TOP_Z + .070))], .060, 10, False), circle(.0155, 18), orange_, up=(0, 1, 0)))
    for k in (-1, 1): on(lathe('Jet bar foot', [(.032, 0), (.032, .010), (.024, .018), (.0005, .018)], dark_, 32, place=moved(k * MIDX, .330, TOP_Z + .078)))
    on(block('Jet back', (.560, .022, .660), dark_, at=(0, REAR + .011, 1.300), r=.006))
    soft_box('Jet tank cover', (.545, .275, .700), (0, REAR + .148, 1.300), .085, quilt_, .010, (4, 1, 5), .016)
    for z in (1.420, 1.180): on(sweep('Jet web', [V((x, y, z)) for x, y in rounded([(-.2795, REAR + .02), (-.2795, REAR + .3085), (.2795, REAR + .3085), (.2795, REAR + .02)], .085, 12, False)], round_rect(.004, .034, .001), web_))
    on(prism('Jet patch', round_rect(.150, .050, .008), -.002, .004, web_, place=moved(0, REAR + .3000, 1.510))); beacon(REAR + .130, 1.690)

JETS_ = {}
for style in STYLES: piece('jet pack ' + style); {'shell': shell_, 'slim': slim_, 'canvas': canvas_}[style](); JETS_[style] = list(INTO.objects); print('jet pack', style, flush=True)
JET = [o for l in JETS_.values() for o in l]  # Whoever uses it for something else sets STYLES to one of them.

def touching(style, skip=('Jet grip', 'Jet button', 'Jet boot')):
    """What the pack touches on the suit, in the pose it has now."""
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); mine = {o.name for o in JET}; hits = {}
    def tree(o): m = o.evaluated_get(g).to_mesh(); m.transform(o.matrix_world); m.calc_loop_triangles(); return BVHTree.FromPolygons([v.co[:] for v in m.vertices], [t.vertices[:] for t in m.loop_triangles])
    suit_ = [(o.name.split('.')[0], tree(o)) for o in RIG.children if o.name not in mine and o.type == 'MESH' and o.data.polygons]
    for o in JETS_[style]:
        n = o.name.split('.')[0]
        if n in skip: continue
        t = tree(o)
        for m, u in suit_:
            c = len(t.overlap(u))
            if c: hits[(n, m)] = hits.get((n, m), 0) + c
    return hits
