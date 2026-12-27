"""The crew: the astronaut from art/astronaut, sitting in the seats. In a seat's own place the hips are near 0 and the feet point to -y."""
A = {'ROOT': ROOT, '__name__': 'astronaut'}; exec(compile(open(ROOT + 'art/astronaut/build.py').read(), 'build.py', 'exec'), A)
bpy.context.window_manager.windows[0].scene = scene(); from mathutils.bvhtree import BVHTree
RECLINE = 49.; HIPS = V((0, -.010, .161))  # How far the back leans, and where the middle of the hips sits.
def sit(stick, grips=True):
    """Seated. stick is the side of the outer hand, 1 for left and -1 for right. It holds the stick, or lies on the arm rest."""
    T = A['turn']; p = A['Pose'](HIPS - A['end']('Hips', 0), T(x=-RECLINE)); p.set(Chest=T(x=0), Neck=T(x=4), Head=T(x=4))
    for s in ('Left', 'Right'):
        k = A['side'](s); p.limb(s + 'UpperLeg', s + 'LowerLeg', FEET + V((k * .125, 0, 0)), (k * .12, 0, 1)); p.foot(s, FOOT_UP + V((k * .10, 0, 0)), FOOT_OUT)
        if k == stick and grips: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * (STICK.x + .0326), STICK.y + .078, STICK.z + .068)), (k * .12, .3, -1)); p.hand(s, (0, -1, 0), (-k, 0, 0)); p.curl(s, {'Rest': (50, 72, 7), 'Little': (35, 62, -3)}, 0)
        elif k == stick: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * (ARM_AT + .006), -.150, .349)), (k * .15, .3, -1)); p.hand(s, (0, -1, .05), (-k * .18, 0, -1)); p.curl(s, .16, .2)
        else: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * .185, -.165, .342)), (k * .55, .3, -.8)); p.hand(s, (-k * .35, -1, .02), (-k * .15, -.05, -1)); p.curl(s, .22, .25)
    return p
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
