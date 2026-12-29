"""Builds the crew's way into the large ship, makes it light enough for the game, and saves it for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
The pieces have the same names as the small crew tower's, so CrewTowerModel.cs moves both. x goes from the rocket toward the tower, and heights are from the walkway's floor. The red tower itself is in art/outer-banks/heavy_pad.py."""
if 'SIZE' not in globals(): SIZE, BAKES = 3072, 512
ALONE = True
for script in ('art/ship-cabin/build.py', 'art/tower/walkway.py', 'art/game/lighter.py', 'art/crew-tower/lighter_tower.py'): exec(compile(open(ROOT + script).read(), script, 'exec'), globals())
C = KIND; GLASS = {'Cabin window glass': 'Crew window'}; PAINTS = tower_paints('Walkway')
FLOOR = T((0, 0, -CREW)); HINGE = V((PIN_AT.x, PIN_AT.y, 0)); at_cab = STOP.translation.copy(); STOPS = [0, DOWN]

arm_out_, arm_in = [], []; pod_in = ('Pod shell', 'Port frame', 'Port ring', 'Port stud', 'Way through', 'Way floor')
place_ = FLOOR @ ARM
for n in ('hall outside', 'hall truss', 'pod'): arm_out_ += things(C + n, place_)
arm_all = arm_out_ + [(o, FLOOR @ o.matrix_world) for o in bpy.data.collections[C + 'arm'].objects if o.type == 'MESH']; arm_in = things(C + 'hall inside', place_) + things(C + 'pod inside', place_); hood_ = things(C + 'hood', place_)
pod_names = {o.name for o, _ in things(C + 'pod')}; is_pod_in = lambda q: q[0].name in pod_names and named(q[0]) in pod_in; near_arm = [q for q in arm_all if not is_pod_in(q)]; arm_in += [q for q in arm_all if is_pod_in(q)]
stays_ = [(o, o.matrix_world.copy()) for o in bpy.data.collections[C + 'landing'].objects if o.type == 'MESH']
inst = lambda lib, z: things(C + lib, T((0, 0, z)) @ STOP)
def doors(lib, name, side_, z):
    """One leaf with everything on it. They're modeled open."""
    back = (T((0, 0, z)) @ STOP).inverted(); middle = lambda q: sum((back @ q[1] @ v.co).y for v in q[0].data.vertices) / len(q[0].data.vertices); return [q for q in pick(inst(lib, z), name, name + ' pane', name + ' rim', name + ' stripe') if (middle(q) > 0) == (side_ == 'b')]
fronts = [q for z in STOPS for q in drop(inst('lift front', z), *MOVES)]
HOOD_AT = MIDDLE - V((0, 0, CREW)) - V((math.cos(math.radians(DOOR_TURN)), math.sin(math.radians(DOOR_TURN)), 0)) * POD_R  # On the round room's wall. From there it folds back along its own x.
PIECES = {
    'Tower_LOD0': (stays_ + fronts, V((0, 0, 0)), 0), 'Tower_LOD1': (stays_ + fronts, V((0, 0, 0)), 1), 'Arm_LOD0': (near_arm, HINGE, 0), 'Arm_LOD1': (arm_all, HINGE, 1), 'Arm inside_LOD0': (arm_in, HINGE, 0),
    'Hood': (hood_, HOOD_AT, 0), 'Cab': (drop(inst('lift cab', 0), *MOVES), at_cab, 0), 'Cab hand': (pick(inst('lift cab', 0), 'Dial hand', 'Dial hub'), STOP @ V((-LW + .001, 0, 2.13)), 0),
    **{f'Cab door {s}': (doors('lift cab', 'Cab door', s, 0), at_cab, 0) for s in 'ab'}, **{f'Shaft door {s} {i}': (doors('lift front', 'Shaft door', s, z), at_cab + V((0, 0, z)), 0) for i, z in enumerate(STOPS) for s in 'ab'},
    **{f'Stop hand {i}': (pick(inst('lift front', z), 'Dial hand', 'Dial hub'), V((0, 0, z)) + STOP @ V((FX - .05, 0, 2.30)), 0) for i, z in enumerate(STOPS)},
}
RATIOS.update({'Guard': .25, 'Guard rail': .6, 'Canopy post': .4, 'Low rail': .5, 'Low post': .5, 'Turning gear': .4, 'Turning motor': .3, 'Hinge': .5, 'Bridge rail': .5}); SMALL += ('Low nosing', 'Low inlay', 'Landing inlay', 'Low post', 'Guard line')
hall_way = ARM.translation.xy
def in_arm(c):
    """In the round room or on the walkway."""
    x, y = c.x - hall_way.x, SIDE_Y; return V((MIDDLE.x, y, 1.3)) if x < POD + POD_R * .97 else V((min(max(x, POD + POD_R + .3), HALL1 - .2) + hall_way.x, y, 1.3))
EYES = {'Arm inside_LOD0': in_arm, 'Cab': lambda c: at_cab + V((0, 0, 5 if c.z > LH + .02 else 1.3))}
# Panes keep the side that faces away from the middle of what they're in. The hall is a room with its own middle line, so it's moved there and back.
light = lighten(PIECES, RATIOS, SMALL, .3); shelf = bpy.data.scenes.new('Walkway for the game'); LIT = ('Arm inside_LOD0', 'Cab', 'Cab door a', 'Cab door b'); made = {}
outer_was = outer_side
def outer_side(me, axis):
    if axis is not None: outer_was(me, axis); return
    me.transform(T((0, -SIDE_Y, 0))); outer_was(me, None); me.transform(T((0, SIDE_Y, 0)))
AXES = {n: None for n in ('Arm inside_LOD0', 'Arm_LOD0', 'Arm_LOD1')}
for name, (objects, pivot, far) in PIECES.items(): made[name] = join(name, objects, pivot, far, light, PAINTS, shelf, GLASS, AXES.get(name, tuple(at_cab.xy)), name in LIT, SMALL, EYES.get(name))
if not globals().get('COUNT'):
    near = [made[n] for n in ('Arm_LOD0', 'Arm inside_LOD0', 'Hood')]; cab_ = [made[n] for n in LIT[1:]]
    shade([made['Arm inside_LOD0'], made['Hood']], near, GLASS, 48, 60., 0.); shade(cab_[:1], cab_, GLASS, 48, 60., 0.); shade([made['Arm_LOD0']], near, GLASS, 32); shade([made['Tower_LOD0']], [made['Tower_LOD0']], GLASS, 32, 5., .2)
    # The lamps shine on shut doors.
    SHUT = {s: TURN @ (STOP.to_3x3() @ V((0, by, 0))) for s, by in (('a', OPEN), ('b', -OPEN))}
    for s, by in SHUT.items(): made['Cab door ' + s].location += by
    shade([made['Cab door a'], made['Cab door b']], cab_, GLASS, 48, 60., 0.); shade([o for n, o in made.items() if not o.data.color_attributes], [], GLASS, 0); bake([made[n] for n in LIT], shelf, 'Ship walkway lamps', SIZE, BAKES)
    for s, by in SHUT.items(): made['Cab door ' + s].location -= by
    made['Hood'].data.transform(turned('Z', -DOOR_TURN)); write(shelf, list(made.values()), 'Ship walkway', PAINTS, 'Ship walkway lamps')
way_ = V((math.cos(math.radians(DOOR_TURN)), math.sin(math.radians(DOOR_TURN)), 0))
print('PLACES floor', CREW - GROUND, 'low stop', LOW_STOP - GROUND, 'hinge', tuple(HINGE), 'cab', tuple(at_cab), 'down', DOWN, 'open', OPEN, 'front', FX, 'middle', tuple(MIDDLE), 'away', AWAY, 'door way', DOOR_TURN)
