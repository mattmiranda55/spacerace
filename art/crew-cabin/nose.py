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
step('way_out')
def ease(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def swing_hatch(t):
    """Where the hatch is, from 0 shut to 1 open: it lets go and drops a little, then turns aside and leans along the ceiling."""
    f = ease((t - .3) / .7); knee = hub + V((0, 0, low)); lean_ = T(knee) @ Matrix.Rotation(math.radians(TILT * ease((f - .4) / .6)), 4, across) @ T(-knee)
    q = T((0, 0, UNDER - .009 - DROP * ease(t / .3))) @ T(POST) @ turned('Z', SWING * f) @ T(-POST)
    for c in (HATCH_, ARM_): o = bpy.data.objects.new(c.name + ' at', None); o.instance_type = 'COLLECTION'; o.instance_collection = c; INTO.objects.link(o); o.matrix_world = q @ lean_
    rod('Hatch post', (POST.x, POST.y, UNDER + .06), q @ (POST + V((0, 0, low))), .024, steel, 24)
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
