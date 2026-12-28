"""The crew: the astronaut from art/astronaut, sitting in the seats. In a seat's own place the hips are near 0 and the feet point to -y."""
A = {'ROOT': ROOT, '__name__': 'astronaut'}; exec(compile(open(ROOT + 'art/astronaut/build.py').read(), 'build.py', 'exec'), A)
bpy.context.window_manager.windows[0].scene = scene(); from mathutils.bvhtree import BVHTree
exec(compile(open(ROOT + 'art/crew-cabin/sitting.py').read(), 'sitting.py', 'exec'), A); sit = A['sit']
SITTING = {}
def sitting(stick, grips):
    if (stick, grips) not in SITTING:
        w = bpy.context.window_manager.windows[0]; w.scene = A['scene'](); sit(stick, grips).show(); SITTING[stick, grips] = A['frozen'](); A['stand']().show(); w.scene = scene()  # Blender only bends what's in the scene on screen.
    return SITTING[stick, grips]
def tree_of(stick, grips, without=(), arms=True):
    """The person as one surface to measure against, with or without the sleeves."""
    v, f = [], []
    for n, m in sitting(stick, grips):
        if n in without: continue
        k = len(v); v += [x.co.copy() for x in m.vertices]; q = [tuple(k + i for i in p.vertices) for p in m.polygons]
        if n == 'Suit' and not arms: s, r, _ = A['arm_at'](A['REST']); arm = (r < .105) & (s > .075); q = [p for p in q if not arm[p[0] - k]]
        f += q
    return BVHTree.FromPolygons(v, f)
NOT_CHEST = ('Glove', 'Glove seam', 'Cuff', 'Cuff band', 'Wrist ring', 'Wrist latch', 'Sleeve seam', 'Flag', 'Rib edge', 'Patch')  # What the straps don't go over.
piece('crew')
STICKS = [1 if x > 0 else -1 for x, *_ in SEATS]; BODIES = [tree_of(STICKS[i], bool(SEATS[i][3]), NOT_CHEST, False) if i in CREW else None for i in range(4)]
for i in CREW:
    x, y, turn_, stick_ = SEATS[i]
    for n, m in sitting(STICKS[i], bool(stick_)): o = bpy.data.objects.new(n, m); INTO.objects.link(o); o.matrix_world = Matrix.Translation((x, y, .74)) @ Matrix.Rotation(math.radians(-turn_), 4, 'Z')
