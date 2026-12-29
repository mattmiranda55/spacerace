"""The small capsule's seats with the crew in them, without the struts that hold them to its walls, and people standing and climbing."""
UP = Matrix.Identity(4); T = Matrix.Translation
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
def library(name):
    global INTO
    c = bpy.data.collections.new(KIND + name); INTO = c; return c
def copy(of, place):
    o = bpy.data.objects.new(of.name + ' copy', None); o.instance_type = 'COLLECTION'; o.instance_collection = of; INTO.objects.link(o); o.matrix_world = place; return o
LOOSE = ('Strut', 'Strut foot', 'Strut sleeve', 'Strut joint', 'Strut pin', 'Bolt')
bpy.data.scenes['Crew cabin'].view_layers[0].update()
CREWED = []; crew_all = list(bpy.data.collections['Cabin crew'].objects); each = len(crew_all) // 4
for i in range(4):
    c = library(f'seat {i + 1}'); CREWED.append(c); back = SMALL[i].inverted()
    for o in [o for o in bpy.data.collections[f'Cabin seat {i + 1}'].objects if o.name.split('.')[0] not in LOOSE] + crew_all[i * each:(i + 1) * each]: q = o.copy(); q.parent = None; c.objects.link(q); q.matrix_world = back @ o.matrix_world

STEP, RUN_, RISE = .27, .80, 2.70  # The ladder's steps are this far apart. It leans this much over its whole height.
def climb():
    """Going up the ladder. y = 0 is under the left foot's ankle, and z = 0 is the step that foot is on."""
    turn, V_ = A['turn'], A['V']; lean = -RUN_ / RISE; p = A['Pose']((0, .03, -.02), turn(x=9)); p.set(Neck=turn(x=-4), Head=turn(x=-8)); h = A['end']('LeftFoot', 0).z
    for s, up in (('Left', 0), ('Right', 1)):
        k = A['side'](s); p.limb(s + 'UpperLeg', s + 'LowerLeg', V_((k * .11, up * STEP * lean, h + up * STEP)), (k * .15, -1, .1)); p.foot(s, (k * .08, -1, 0), (0, 0, 1)); z = 1.30 + .22 * (k > 0)
        p.limb(s + 'UpperArm', s + 'LowerArm', V_((k * .275, -.10 + z * lean + .09, z - .02)), (k * .6, .5, -1)); p.hand(s, (-k * .1, -1, .35), (-k, 0, 0)); p.curl(s, .75, .6)
    return p
PEOPLE = {}
for name, make in (('stand', A['stand']), ('climb', climb)):
    w_ = bpy.context.window_manager.windows[0]; w_.scene = A['scene'](); make().show(); still = A['frozen'](); A['stand']().show(); w_.scene = scene(); c = PEOPLE[name] = library('person ' + name)
    for n_, m_ in still: c.objects.link(bpy.data.objects.new(n_, m_))
