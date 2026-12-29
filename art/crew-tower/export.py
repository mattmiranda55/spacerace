"""Builds the crew tower, makes it light enough for the game, and saves it for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
Each piece that moves is an object of its own, with its middle where it turns. LOD0 is up close and LOD1 is for farther away. Heights are from the walkway's floor."""
if 'SIZE' not in globals(): SIZE, BAKES = 4096, 512
exec(compile(open(ROOT + 'art/crew-tower/build.py').read(), 'build.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
C = KIND; GLASS = {'Cabin window glass': 'Crew window'}
exec(compile(open(ROOT + 'art/crew-tower/lighter_tower.py').read(), 'lighter_tower.py', 'exec'), globals()); PAINTS = tower_paints('Crew')

HINGE = V((15.95, -2.62, 0)); STOPS = [0, -3 * BAY, -6 * BAY, -10 * BAY]; at_cab = V((CX, 0, 0)); front_y = {'a': -1, 'b': 1}
all_tower = [q for q in things(C + 'tower')]
def paint_of(o): return o.data.materials[0].name
arm_bits = [q for q in pick([(o, o.matrix_world) for o in bpy.data.collections[C + 'tower'].objects if o.type == 'MESH'], 'Bridge', 'Bridge edge', 'Bridge side', 'Bridge stripe', 'Bridge rail', 'Hinge ring', 'Beam') if named(q[0]) != 'Beam' or paint_of(q[0]) == C + 'poppy']
names = {q[0].name for q in arm_bits}; own = {o.name for o in bpy.data.collections[C + 'tower'].objects}
inst = lambda lib, at: things(C + lib, T(at))
fronts = {o.name for o, _ in things(C + 'lift front')} | {o.name for o, _ in things(C + 'lift cab')}
LANDING = ('Landing floor', 'Landing inlay', 'Canopy', 'Canopy band', 'Canopy lamp', 'Canopy lamp rim')
still = [q for q in all_tower if q[0].name not in names and q[0].name not in fronts and named(q[0]) not in LANDING + ('Swing ram', 'Swing ram body')]
stands = [q for z in STOPS for q in drop(inst('lift front', (CX, 0, z)), *MOVES)]
def doors(lib, name, side_, at):
    """One leaf with everything on it. They're modeled open."""
    middle = lambda q: sum((q[1] @ v.co).y for v in q[0].data.vertices) / len(q[0].data.vertices)
    return [q for q in pick(inst(lib, at), name, name + ' pane', name + ' rim', name + ' stripe') if (middle(q) > 0) == (side_ == 'b')]
pod_in = ('Pod shell', 'Port frame', 'Port ring', 'Port stud', 'Way through', 'Way floor'); arm_out = things(C + 'hall outside') + things(C + 'hall truss') + arm_bits
ram_from, ram_to = V((TOWER - HALF, -.9, -3.3)), V((13.9, -.80, DEEP + .25))
PIECES = {
    'Tower_LOD0': (still + stands + things(C + 'saucer'), V((0, 0, 0)), 0), 'Tower_LOD1': (still + stands + pick(all_tower, 'Canopy', 'Landing floor') + things(C + 'saucer'), V((0, 0, 0)), 1), 'Landing_LOD0': (pick(all_tower, *LANDING), V((0, 0, 0)), 0),
    'Arm_LOD0': (arm_out + drop(things(C + 'pod'), *pod_in), HINGE, 0), 'Arm_LOD1': (arm_out + things(C + 'pod'), HINGE, 1), 'Arm inside_LOD0': (things(C + 'hall inside') + things(C + 'pod inside') + pick(things(C + 'pod'), *pod_in), HINGE, 0),
    'Hood': (things(C + 'hood'), V((POD - POD_R, 0, 0)), 0), 'Cab': (drop(inst('lift cab', (CX, 0, 0)), *MOVES), at_cab, 0), 'Cab hand': (pick(inst('lift cab', (CX, 0, 0)), 'Dial hand', 'Dial hub'), V((CX - LW + .001, 0, 2.13)), 0),
    'Ram': (pick(all_tower, 'Swing ram'), ram_to, 0), 'Ram body': (pick(all_tower, 'Swing ram body'), ram_from, 0),
    **{f'Cab door {s}': (doors('lift cab', 'Cab door', s, (CX, 0, 0)), at_cab, 0) for s in 'ab'},
    **{f'Shaft door {s} {i}': (doors('lift front', 'Shaft door', s, (CX, 0, z)), V((CX, 0, z)), 0) for i, z in enumerate(STOPS) for s in 'ab'}, **{f'Stop hand {i}': (pick(inst('lift front', (CX, 0, z)), 'Dial hand', 'Dial hub'), V((CX + FX - .05, 0, z + 2.30)), 0) for i, z in enumerate(STOPS)},
}
AXES = {'Arm inside_LOD0': None, 'Arm_LOD0': None, 'Arm_LOD1': None}  # Panes keep the side that faces away from the hall, or from the middle of what they're in.
def in_arm(c):
    """In the round room or on the walkway."""
    return V((POD, 0, 1.3)) if c.x < POD + POD_R * .97 else V((min(max(c.x, POD + POD_R + .3), 15), 0, 1.3))
EYES = {'Arm inside_LOD0': in_arm, 'Cab': lambda c: V((CX, 0, 5)) if c.z > LH + .02 else V((CX, 0, 1.3))}
light = lighten(PIECES, RATIOS, SMALL, .3); shelf = bpy.data.scenes.new('Tower for the game'); LIT = ('Arm inside_LOD0', 'Cab', 'Cab door a', 'Cab door b'); made = {}
for name, (objects, pivot, far) in PIECES.items(): made[name] = join(name, objects, pivot, far, light, PAINTS, shelf, GLASS, AXES.get(name, (CX, 0)), name in LIT, SMALL, EYES.get(name))
near = [made[n] for n in ('Arm_LOD0', 'Arm inside_LOD0', 'Hood')]; cab_ = [made[n] for n in LIT[1:]]
shade([made['Arm inside_LOD0'], made['Hood']], near, GLASS, 48, 60., 0.); shade(cab_[:1], cab_, GLASS, 48, 60., 0.); shade([made['Arm_LOD0']], near, GLASS, 32); shade([made['Landing_LOD0']], [made['Landing_LOD0'], made['Tower_LOD0']], GLASS, 40, 5., .2)
# The lamps shine on shut doors.
SHUT = {'a': TURN @ V((0, .56, 0)), 'b': TURN @ V((0, -.56, 0))}
for s, by in SHUT.items(): made['Cab door ' + s].location += by
shade([made['Cab door a'], made['Cab door b']], cab_, GLASS, 48, 60., 0.)
shade([o for n, o in made.items() if not o.data.color_attributes], [], GLASS, 0)
bake([made[n] for n in LIT], shelf, 'Crew tower lamps', SIZE, BAKES)
for s, by in SHUT.items(): made['Cab door ' + s].location -= by
write(shelf, list(made.values()), 'Crew tower', PAINTS, 'Crew tower lamps')
print('PLACES floor', -GROUND, 'hinge', tuple(HINGE), 'cab', CX, 'stops', STOPS, 'ram', tuple(ram_from), tuple(ram_to), 'open', OPEN, 'front', FX)
