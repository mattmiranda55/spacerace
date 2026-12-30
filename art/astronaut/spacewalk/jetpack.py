"""The jet pack: two white towers beside the suit's own pack, joined behind it by a plate that carries two nitrogen tanks, with an arm to each hand.
It has 24 nozzles, three on each of its eight corners, like NASA's MMU of 1984, and holds 12 kg of nitrogen. Run after build.py and float.py. Everything follows the chest."""
white_ = paint('jet white', '#e6e3dc', .40, grain=.10, grain_size=700, edge=.004, wear=.28); plate_ = paint('jet plate', '#c9c5bb', .46, grain=.10, grain_size=700, edge=.003, wear=.25); dark_ = paint('jet dark', '#2b2e33', .48, grain=.2, grain_size=1200, edge=.003, wear=.2); orange_ = paint('jet orange', '#cf5a28', .45, edge=.002, wear=.15)
kevlar = paint('jet tank', '#b08238', .34, coat=.55, grain=.5, grain_size=260, edge=0, mottle='#c79a4c'); nozzle_ = paint('jet nozzle', '#55524e', .38, 1., edge=0); bore = paint('jet bore', '#040404', .8, edge=0); lens = paint('jet lamp', '#fff4dc', glow=9.)
turned = lambda axis, deg: Matrix.Rotation(math.radians(deg), 4, axis); moved = lambda *p: Matrix.Translation(p)
piece('jet pack'); on = lambda o: rigid(o, 'Chest')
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

for k in (-1, 1):
    x = k * MIDX; lo, hi = LOW_Z, TOP_Z
    on(upright('Jet tower', [(.185, lo), (.455, lo), (.455, hi), (.215, hi), (.185, 1.52)], .02, x, .150, white_))
    for z, up in ((hi, 1), (lo, -1)):  # The corner boxes, where the nozzles are.
        a, b = z - .080, z + .080; on(upright('Jet corner', [(.135, a), (.500, a), (.500, b), (.135, b)], .035, x, .186, white_, .016)); on(block('Jet joint', (.160, .290, .012), dark_, at=(x, .320, z - up * .086), r=.003))
        for y, back in ((.180, -1), (.455, 1)): nozzle((x + k * .092, y, z), (k, 0, 0)); nozzle((x, y, z + up * .079), (0, 0, up)); nozzle((x, .135 if back < 0 else .500, z), (0, back, 0))
        for y in (.2675, .3675): on(lathe('Jet bolt', [(.0055, 0), (.0055, .0022), (.0005, .0030)], nozzle_, 12, place=moved(x + k * .092, y, z + .045) @ turned('Y', k * 90))); on(lathe('Jet bolt', [(.0055, 0), (.0055, .0022), (.0005, .0030)], nozzle_, 12, place=moved(x + k * .092, y, z - .045) @ turned('Y', k * 90)))
    on(upright('Jet cover', [(.225, 1.045), (.415, 1.045), (.415, 1.280), (.225, 1.280)], .018, x + k * .073, .008, plate_, .002)); on(upright('Jet cover', [(.225, 1.300), (.415, 1.300), (.415, 1.560), (.225, 1.560)], .018, x + k * .073, .008, plate_, .002)); on(block('Jet stripe', (.004, .022, .515), orange_, at=(x + k * .0755, .4375, 1.3025), r=.001))
    for y, z in [(y, z) for y in (.238, .402) for z in (1.058, 1.267, 1.313, 1.547)]: on(lathe('Jet bolt', [(.0050, 0), (.0050, .0018), (.0005, .0026)], nozzle_, 12, place=moved(x + k * .077, y, z) @ turned('Y', k * 90)))
    write_on('1', moved(x + k * .0776, .320, 1.430) @ Matrix(((0, 0, k, 0), (k, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), .150, dark_)
    # A handhold on the outside, and clamps that hold the suit's own grab rail.
    on(sweep('Jet handhold', rounded([V((x + k * .072, .320, 1.090)), V((x + k * .118, .320, 1.090)), V((x + k * .118, .320, 1.235)), V((x + k * .072, .320, 1.235))], .020, 6, False), circle(.0085, 14), orange_, up=(0, 1, 0)))
    for z in (1.400, 1.280): on(block('Jet clamp', (.052, .046, .034), nozzle_, at=(k * .246, .245, z), r=.006)); on(block('Jet clamp lever', (.012, .060, .014), orange_, at=(k * .258, .200, z), r=.003))
    # The lamp on the shoulder.
    on(lathe('Jet lamp body', [(.0005, .050), (.020, .046), (.030, .030), (.031, -.012), (.028, -.016), (.0245, -.012)], dark_, 40, place=moved(x - k * .045, .205, hi + .112) @ turned('X', -90))); on(lathe('Jet lamp', [(.0250, 0), (.0005, 0)], lens, 40, place=moved(x - k * .045, .192, hi + .112) @ turned('X', 90))); on(block('Jet lamp foot', (.022, .034, .034), dark_, at=(x - k * .045, .225, hi + .086), r=.004))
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

# The plate behind the suit's pack, with a beam across the top and the bottom.
on(block('Jet back', (.560, .022, .560), dark_, at=(0, REAR + .011, 1.300), r=.006))
for z in (1.585, 1.020): on(block('Jet beam', (.600, .060, .085), white_, at=(0, REAR + .020, z), r=.014))
TANK, LONG_, TY = .116, .350, REAR + .148  # Two tanks of 27 liters: 12 kg of nitrogen at 205 bar.
for k in (-1, 1):
    x = k * .123; dome = [(TANK * math.cos(a), TANK * .92 * math.sin(a)) for a in [math.pi / 2 * i / 12 for i in range(13)]]; prof = [(max(r, .0005), 1.302 - LONG_ / 2 - .0 - h) for r, h in reversed(dome)] + [(max(r, .0005), 1.302 + LONG_ / 2 + h) for r, h in dome]
    on(lathe('Jet tank', prof, kevlar, 96, place=moved(x, TY, 0)))
    for i in range(9): z = 1.302 + (i - 4) * .040; on(lathe('Jet tank wrap', [(TANK + .0001, z - .0016), (TANK + .0011, z), (TANK + .0001, z + .0016)], kevlar, 96, place=moved(x, TY, 0)))
    for s_ in (-1, 1):
        z = 1.302 + s_ * (LONG_ / 2 + TANK * .92); on(lathe('Jet tank boss', [(.034, -.014), (.032, .004), (.020, .006), (.020, .026), (.016, .030), (.0005, .030)], nozzle_, 40, place=moved(x, TY, z) @ (turned('X', 180) if s_ < 0 else Matrix())))
        c = 1.302 + s_ * .125; ring = [V((x + (TANK + .004) * math.cos(a), TY + (TANK + .004) * math.sin(a), c)) for a in [2 * math.pi * i / 64 for i in range(64)]]; on(sweep('Jet strap', ring, round_rect(.0045, .034, .0015), dark_, closed=True)); on(block('Jet strap foot', (.060, .070, .034), dark_, at=(x, REAR + .040, c), r=.005)); on(block('Jet buckle', (.036, .014, .046), orange_, at=(x, TY + TANK + .008, c), r=.004))
    pipe = lambda pts, r=.0065: on(sweep('Jet pipe', rounded([V(p) for p in pts], .030, 8, False), circle(r, 14), nozzle_, up=(.3, .2, 1)))
    top_ = 1.302 + LONG_ / 2 + TANK * .92 + .022; pipe([(x, TY, top_), (x, TY, top_ + .050), (k * .030, TY - .02, top_ + .050)]); pipe([(k * .045, REAR + .090, 1.640), (k * .200, REAR + .070, 1.640), (k * .300, REAR + .040, 1.660)]); pipe([(k * .060, REAR + .075, .985), (k * .200, REAR + .070, .955), (k * .300, REAR + .040, .930)])
on(block('Jet valve box', (.100, .120, .062), white_, at=(0, REAR + .115, 1.642), r=.012)); on(block('Jet valve box', (.130, .062, .070), dark_, at=(0, REAR + .055, .985), r=.010)); on(lathe('Jet gauge', [(.0230, -.004), (.0230, .008), (.0195, .010), (.0195, .006), (.0005, .006)], dark_, 40, place=moved(0, REAR + .175, 1.642) @ turned('X', -90))); on(lathe('Jet gauge face', [(.0192, .0065), (.0005, .0065)], white_, 32, place=moved(0, REAR + .175, 1.642) @ turned('X', -90))); on(block('Jet gauge hand', (.0022, .002, .0150), orange_, place=moved(0, REAR + .1822, 1.642) @ turned('Y', 40) @ moved(0, 0, .005)))
on(rod('Jet mast', (0, REAR + .090, 1.670), (0, REAR + .090, 1.745), .0055, dark_, 14)); on(lathe('Jet beacon', [(.013, 0), (.013, .008), (.010, .020), (.0005, .025)], lens, 24, place=moved(0, REAR + .090, 1.742)))
JET = [o for o in INTO.objects]

def touching(skip=('Jet grip', 'Jet button', 'Jet boot')):
    """What the pack touches on the suit, in the pose it has now."""
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); mine = {o.name for o in JET}; hits = {}
    def tree(o): m = o.evaluated_get(g).to_mesh(); m.transform(o.matrix_world); m.calc_loop_triangles(); return BVHTree.FromPolygons([v.co[:] for v in m.vertices], [t.vertices[:] for t in m.loop_triangles])
    suit_ = [(o.name.split('.')[0], tree(o)) for o in RIG.children if o.name not in mine and o.type == 'MESH' and o.data.polygons]
    for o in JET:
        n = o.name.split('.')[0]
        if n in skip: continue
        t = tree(o)
        for m, u in suit_:
            c = len(t.overlap(u))
            if c: hits[(n, m)] = hits.get((n, m), 0) + c
    return hits
