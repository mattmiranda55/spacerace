"""The small capsule's way out: the nose cap swings back, and the hatch in the cabin's ceiling drops and swings aside on a curved arm, the way Crew Dragon's does.
There is no room for an airlock, so the whole cabin lets its air out. Pictures: SET="SHOW = 'out,hatch open'" art/on-mini.sh art/crew-cabin/nose.py art/shoot.py."""
exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), globals())
def still(): bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); return [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in RIG.children if o.type == 'MESH']
def climb_out():
    """Halfway out of the hatch, with a hand on a rail to each side."""
    p = Pose((0, 0, 0), turn(x=4)); p.set(Spine=turn(x=3), Chest=turn(z=-8), Head=turn(x=-6, z=-10))
    for s, a in (('Left', (.36, -.30, -.300)), ('Right', (-.30, -.36, .060))): k = side(s); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V(a), (k, .5, -.5)); p.hand(s, (k * .1, -1, -.25), (0, -.2, -1)); p.curl(s, .55, .5)
    for s, b in (('Left', 14), ('Right', 26)): p.set(**{s + 'UpperLeg': turn(x=-b), s + 'LowerLeg': turn(x=b * 1.5), s + 'Foot': turn(x=24)})
    return p
climb_out().show(); CLIMB = still(); drift().show(); DRIFT = still()

SCENE, KIND, HERE, CAP_OPEN, CREW = 'Crew cabin', 'Cabin ', ROOT + 'art/crew-cabin/', True, ()
def step(name): exec(compile(open(HERE + name + '.py').read(), name + '.py', 'exec'), globals()); print(name, 'built', flush=True)
for name in ('kit', 'shell', 'niche', 'seats'): step(name)
STICKS = [1 if x > 0 else -1 for x, *_ in SEATS]; BODIES = [None] * 4
for name in ('place_seats', 'cargo', 'screens', 'outside', 'docking', 'trunk'): step(name)
T = Matrix.Translation
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
def spot(a, r, z): return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
def ring(a0, a1, r, z, n=64): return [spot(a0 + (a1 - a0) * k / n, r, z) for k in range(n + 1)]
# The old lids go: one that never opened under the docking ring, and one drawn on the ceiling.
for c_, start in (('docking', ('Way in', 'Tunnel')), ('ceiling', ('Hatch',))):
    for o in list(bpy.data.collections[KIND + c_].objects):
        if o.name.startswith(start): bpy.data.objects.remove(o, do_unlink=True)

grip = paint('outside rail', '#d4501c', .42); tread_ = paint('hatch gray', '#a9adb1', .45, .15, grain=.1, grain_size=800, wear=.3); lamp_ = paint('tunnel lamp', '#fff6ea', glow=7.); glass_dark = paint('hatch glass', '#0a0d11', .04, edge=0)
WAY, UNDER, TOP_ = .47, 2.25, 3.47 + .22  # The opening's radius, the ring's underside, and the top of the docking ring.
piece('way out')
lathe('Frame', [(WAY, UNDER + .10), (WAY, UNDER + .012), (WAY + .012, UNDER), (.560, UNDER), (.580, UNDER + .015), (.585, UNDER + .06), (.52, UNDER + .10)], dark, 144, closed=True); lathe('Frame seal', [(.500, UNDER - .001), (.505, UNDER - .009), (.522, UNDER - .009), (.527, UNDER - .001)], rubber, 144)
for k in range(12): a = 30 * k + 15; block('Latch', (.055, .060, .030), steel, place=turned('Z', a), at=(.555, 0, UNDER - .013), r=.007); block('Latch hook', (.040, .034, .016), orange if k % 3 == 0 else darker, place=turned('Z', a), at=(.533, 0, UNDER - .034), r=.005)
lathe('Tunnel', [(WAY, UNDER + .10), (.515, UNDER + .14), (.515, 3.40), (.545, 3.44), (.585, 3.47), (.585, 3.57)], shell_white, 144)
for z in (2.72, 3.08): lathe('Tunnel rib', [(.515, z - .022), (.500, z - .016), (.500, z + .016), (.515, z + .022)], metal, 144)
for z in (2.45, 3.33): sweep('Tunnel lamp box', ring(0, 360, .510, z)[:-1], round_rect(.050, .022, .005), black, up=(0, 0, 1), closed=True); sweep('Tunnel lamp', ring(0, 360, .500, z)[:-1], round_rect(.010, .024, .003), lamp_, up=(0, 0, 1), closed=True)
for a in (0, 90, 180, 270):
    q = frame(spot(a, .512, 2.90), spot(a, 1, 0)); sweep('Tunnel rail', rounded([(0, 0, -.27), (0, -.055, -.27), (0, -.055, .27), (0, 0, .27)], .025, 6, False), circle(.0115, 14), grip, up=(1, 0, 0), place=q)
for a in (45, 135, 225, 315): q = frame(spot(a, .514, 2.90), spot(a, 1, 0)); prism('Tunnel panel', round_rect(.36, .28, .03), -.004, .010, tread_, place=q); [lathe('Panel screw', [(.006, 0), (.006, .002), (.0005, .003)], steel, 8, place=q @ T((x, -.004, z)) @ turned('X', 90)) for x in (-.155, .155) for z in (-.115, .115)]
# Rails on the outside: two bent ones beside the docking ring, to come out along, and one on each side of the cap.
for a0, a1 in ((196, 254), (286, 344), (16, 58), (122, 164)):
    r = .800; z = Z + .27; path = [spot(a0, r + .03, Z + .11), *ring(a0, a1, r + .03, z, 16), spot(a1, r + .03, Z + .11)]; sweep('Outside rail', rounded(path, [0, .03] + [0] * 15 + [.03, 0], 6, False), circle(.0125, 14), grip, up=[spot((a0 + a1) / 2, 1, 0)] * len(rounded(path, [0, .03] + [0] * 15 + [.03, 0], 6, False)))
    for a in (a0, a1): lathe('Rail foot', [(.030, -.02), (.030, .008), (.022, .014), (.0005, .014)], metal, 24, place=T(spot(a, r + .03, Z + .098)))

# The hatch: dark towards the cabin and light gray towards space, with a round window, and a crank on both sides.
HATCH_ = bpy.data.collections.new(KIND + 'hatch leaf'); INTO = HATCH_; E = .535
lathe('Hatch body', [(.085, .010), (.420, .010), (.440, .030), (.462, .030), (.470, .022), (.470, .0), (E - .006, .0), (E, -.006), (E, -.030), (E - .010, -.040), (.480, -.040), (.455, -.030), (.245, -.046), (.225, -.062), (.185, -.062), (.165, -.046), (.085, -.046)], dark, 160, closed=True)
lathe('Hatch face', [(.092, .011), (.418, .011), (.418, .016), (.408, .021), (.100, .021), (.092, .016)], tread_, 160, closed=True)
lathe('Hatch window', [(.080, -.058), (.108, -.058), (.114, -.050), (.114, .026), (.106, .034), (.084, .034), (.076, .024), (.076, -.048)], brass, 72, closed=True); lathe('Hatch glass', [(.082, -.010), (.0005, -.010)], glass_dark, 48); lathe('Hatch glass', [(.082, -.006), (.0005, -.006)], glass_dark, 48)
for k in range(12): a = 30 * k + 7; lathe('Hatch bolt', [(.0085, 0), (.0085, .005), (.0005, .007)], steel, 8, place=T(spot(a, .375, .021))); lathe('Hatch bolt', [(.0085, 0), (.0085, .005), (.0005, .007)], steel, 8, place=T(spot(a, .495, -.040)) @ turned('X', 180))
for a in (30, 210):  # Straps to pull on, outside.
    q = turned('Z', a) @ T((.262, 0, .021)); sweep('Hatch strap', rounded([(0, -.135, 0), (0, -.120, .038), (0, .120, .038), (0, .135, 0)], .03, 6, False), round_rect(.034, .009, .003), rubber, up=(1, 0, 0), place=q); [block('Strap foot', (.048, .030, .010), steel, place=q, at=(0, y, .005), r=.003) for y in (-.140, .140)]
for c, z in ((1, .021), (-1, -.046)):
    q = T((0, 0, z)) @ (UP_ if c > 0 else turned('X', 180)) if False else T((0, 0, z)) @ (Matrix.Identity(4) if c > 0 else turned('X', 180)); y = -.300; lathe('Crank hub', [(.050, 0), (.050, .014), (.036, .024), (.0005, .025)], darker, 40, place=q @ T((0, y * c, 0))); sweep('Crank', [q @ V((0, y * c, .026)), q @ V((.060, y * c + .012, .032)), q @ V((.140, y * c + .030, .032))], round_rect(.036, .014, .005), orange, up=q.col[2].xyz); rod('Crank knob', q @ V((.140, y * c + .030, .030)), q @ V((.140, y * c + .030, .078)), .014, darker, 20)
# The arm: a post beside the opening, and a curved bar that holds the hatch by two points, clear of its window.
POST, SWING, TILT, DROP = V((.555, -.228, 0)), 104.7, 33, .23
to = -POST.normalized(); across = V((-to.y, to.x, 0)); low = -.092
hub = POST.copy(); yoke = [hub + V((0, 0, low)), hub + to * .06 + V((0, 0, low))]; half = [to * (-.200 * math.cos(math.radians(t))) + across * (.200 * math.sin(math.radians(t))) + V((0, 0, low)) for t in range(0, 118, 6)]; other = [to * p.dot(to) - across * p.dot(across) + V((0, 0, low)) for p in half]
INTO = ARM_ = bpy.data.collections.new(KIND + 'hatch arm'); sweep('Hatch arm', yoke + [to * -.23 + V((0, 0, low))], round_rect(.052, .030, .009), steel); [sweep('Hatch arm', h, round_rect(.040, .026, .008), steel) for h in (half, other)]
for p in (half[-2], other[-2], half[0]): rod('Arm foot', p, V((p.x, p.y, -.045)), .016, darker, 20); lathe('Arm foot plate', [(.034, 0), (.030, -.010), (.0005, -.010)], darker, 28, place=T((p.x, p.y, -.050)))
lathe('Arm sleeve', [(.040, -.055), (.044, -.050), (.044, .050), (.040, .055), (.0005, .055)], darker, 40, place=T(hub + V((0, 0, low))))
def ease(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def swing_hatch(t):
    """Where the hatch is, from 0 shut to 1 open: it lets go and drops a little, then turns aside and leans along the ceiling."""
    f = ease((t - .3) / .7); knee = hub + V((0, 0, low)); lean_ = T(knee) @ Matrix.Rotation(math.radians(TILT * ease((f - .4) / .6)), 4, across) @ T(-knee)
    q = T((0, 0, UNDER - .009 - DROP * ease(t / .3))) @ T(POST) @ turned('Z', SWING * f) @ T(-POST)
    for c in (HATCH_, ARM_): o = bpy.data.objects.new(c.name + ' at', None); o.instance_type = 'COLLECTION'; o.instance_collection = c; INTO.objects.link(o); o.matrix_world = q @ lean_
    rod('Hatch post', (POST.x, POST.y, UNDER + .06), q @ (POST + V((0, 0, low))), .024, steel, 24)
piece('hatch post'); lathe('Post socket', [(.050, -.085), (.052, -.02), (.044, .0), (.0005, .0)], darker, 40, place=T((POST.x, POST.y, UNDER + .04)))
for n, t in (('shut', 0), ('halfway', .62), ('open', 1)): piece('hatch ' + n); swing_hatch(t)
def person(name, parts, place):
    c = bpy.data.collections.new(KIND + name + ' body'); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in parts]; piece(name); o = bpy.data.objects.new(name, None); o.instance_type = 'COLLECTION'; o.instance_collection = c; INTO.objects.link(o); o.matrix_world = place
person('climber', CLIMB, T((0, -.10, 2.72))); person('floater', DRIFT, T((-.20, -.62, 1.25)) @ turned('Z', 12))
VIEWS = {  # Eye, target, lens, exposure, shape, sky (or None for a view from the cabin), the hatch and who is there.
    'out': ((3.1, -4.6, 5.55), (.0, .15, 3.85), 36, 1.0, (16, 11), (-3, (.55, .55, .63)), 'open', 'climber'), 'whole': ((6.4, -9.6, 5.6), (0, .3, 1.55), 40, 1.0, (16, 11), (5, (.60, .50, .62)), 'open', 'climber'),
    'down': ((.10, -.95, 6.9), (0, .12, 2.9), 44, 1.0, (16, 11), (-55, (.25, .45, .90)), 'shut', None),
    'hatch shut': ((-.86, -.62, 1.15), (.12, -.06, 2.24), 16, 1.15, (16, 11), None, 'shut', None), 'hatch halfway': ((-.86, -.62, 1.15), (.12, -.06, 2.24), 16, 1.15, (16, 11), None, 'halfway', None), 'hatch open': ((-.86, -.62, 1.15), (.12, -.06, 2.24), 16, 1.15, (16, 11), None, 'open', None),
    'cabin': ((-.95, -1.02, 1.62), (.25, .30, 1.45), 13, 1.15, (16, 11), None, 'open', None)}
def shoot(view, wide=1200, samples=48):
    import os; global s
    s = scene(); os.makedirs(ROOT + 'out/nose', exist_ok=True); eye, to_, lens_, bright, (a, b), sky_, how, who = VIEWS[view]; cam = s.camera = camera(view, eye, to_, lens_); attitude(cam if sky_ else None, *(sky_ or (0, None)))
    for n in ('shut', 'halfway', 'open'): bpy.data.collections[KIND + 'hatch ' + n].hide_render = n != how
    for n in ('climber', 'floater'): bpy.data.collections[KIND + n].hide_render = n != who
    s.view_settings.exposure = bright; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/nose/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)

def clashes():
    from mathutils.bvhtree import BVHTree
    g = bpy.context.evaluated_depsgraph_get(); bpy.context.view_layer.update()
    def tree(o, M): m = o.evaluated_get(g).to_mesh(); m.transform(M); m.calc_loop_triangles(); return BVHTree.FromPolygons([v.co[:] for v in m.vertices], [f.vertices[:] for f in m.loop_triangles])
    room_ = [(o.name, tree(o, o.matrix_world)) for c in ('shell', 'screens', 'wall padding', 'windows', 'ceiling') for o in bpy.data.collections[KIND + c].objects if o.type == 'MESH' and o.data.polygons]
    for t in (.3, .4, .45, .5, .55, .6, .65, .7, .8, .9, 1):
        f = ease((t - .3) / .7); knee = hub + V((0, 0, low)); q = T((0, 0, UNDER - .009 - DROP * ease(t / .3))) @ T(POST) @ turned('Z', SWING * f) @ T(-POST) @ T(knee) @ Matrix.Rotation(math.radians(TILT * ease((f - .4) / .6)), 4, across) @ T(-knee); hit = set()
        for c in (HATCH_, ARM_):
            for o in c.objects: u = tree(o, q @ o.matrix_basis); hit |= {(o.name.split('.')[0], n.split('.')[0]) for n, r in room_ if r.overlap(u)}
        print('CLASH', t, hit or 'none')
if globals().get('CHECK', True): clashes()
