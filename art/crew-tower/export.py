"""Builds the crew tower, makes it light enough for the game, and saves it for Unity. Run it with art/on-mini.sh, then pick Space Race > Build art in Unity.
Each piece that moves is an object of its own, with its middle where it turns. LOD0 is up close and LOD1 is for farther away. Heights are from the walkway's floor."""
if 'SIZE' not in globals(): SIZE, BAKES = 4096, 512
exec(compile(open(ROOT + 'art/crew-tower/build.py').read(), 'build.py', 'exec'), globals()); exec(compile(open(ROOT + 'art/game/lighter.py').read(), 'lighter.py', 'exec'), globals())
C = KIND; GLASS = {'Cabin window glass': 'Crew window'}
PAINTS = Paints('Crew', {
    'cream': (dict(b='#ddd2ba', rough=.4, streak=.12, scale=1.1), C + 'cream'), 'red': (dict(b='#b23417', rough=.45, streak=.16), C + 'poppy'), 'navy': ({}, C + 'navy'), 'brass': (dict(b='#a67a34'), C + 'brass'), 'chrome': (dict(rough=.24), C + 'chrome'),
    'white': ({}, C + 'panel white'), 'black': ({}, C + 'window black', C + 'joint'), 'floor': (dict(bump=.01, scale=60), C + 'floor rubber', C + 'rubber'), 'cushion': (dict(bump=.02, scale=90), C + 'cushion'), 'orange': ({}, C + 'orange'),
    'gray': (dict(streak=.12), C + 'mount gray', C + 'deck grating'), 'concrete': (dict(b='#a09d95', scale=.35, bump=.06), C + 'pale concrete'), 'light': (dict(glow=3.2), C + 'light strip', C + 'light disc'), 'amber': (dict(glow=2.2), C + 'lit amber'),
    'dial': ({}, C + 'dial'), 'holes': (dict(holes=[.022, .0062]), C + 'ceiling holes'), 'grille': (dict(holes=[.013, .0042]), C + 'wall grille'), 'dark glass': ({}, C + 'saucer glass'), 'warm': (dict(glow=1.4), C + 'warm window'), 'lamp red': (dict(glow=3.), C + 'warning lamp'), 'pipe': ({}, C + 'water pipe')})

HINGE = V((15.95, -2.62, 0)); STOPS = [0, -3 * BAY, -6 * BAY, -10 * BAY]; at_cab = V((CX, 0, 0)); front_y = {'a': -1, 'b': 1}
all_tower = [q for q in things(C + 'tower')]
def paint_of(o): return o.data.materials[0].name
arm_bits = [q for q in pick([(o, o.matrix_world) for o in bpy.data.collections[C + 'tower'].objects if o.type == 'MESH'], 'Bridge', 'Bridge edge', 'Bridge side', 'Bridge stripe', 'Bridge rail', 'Hinge ring', 'Beam') if named(q[0]) != 'Beam' or paint_of(q[0]) == C + 'poppy']
names = {q[0].name for q in arm_bits}; own = {o.name for o in bpy.data.collections[C + 'tower'].objects}
inst = lambda lib, at: things(C + lib, T(at))
fronts = {o.name for o, _ in things(C + 'lift front')} | {o.name for o, _ in things(C + 'lift cab')}
LANDING = ('Landing floor', 'Landing inlay', 'Canopy', 'Canopy band', 'Canopy lamp', 'Canopy lamp rim')
MOVES = ('Shaft door', 'Shaft door pane', 'Shaft door rim', 'Shaft door stripe', 'Cab door', 'Cab door pane', 'Cab door rim', 'Cab door stripe', 'Dial hand', 'Dial hub')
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
RATIOS = {'Window seal': .10, 'Window rim': .08, 'Window frame': .12, 'Grille edge': .10, 'Door frame': .3, 'Way in frame': .3, 'Air vent': .4, 'Rib': .6, 'Rail bracket': .4, 'Rail foot': .4, 'Joint plate': .06, 'Hood lip': .3, 'Hood collar': .3, 'Cab door rim': .08, 'Shaft door rim': .08, 'Side frame': .15, 'View frame': .15, 'Cab floor light': .4, 'Cab kick': .4, 'Cab rail': .5, 'Cab bead': .4, 'View bead': .3, 'Mark': .35,
    'Cab lamp rim': .5, 'Floor inlay': .6, 'Front frame': .4, 'Dial hub': .4, 'Call ring': .4, 'Call button': .4, 'Port frame': .3, 'Port ring': .25, 'Port rim': .25, 'Port stud': .3, 'Port bolt': .4, 'Pod shell': 1, 'Pod roof': .6, 'Pod stripe': .5, 'Pod belt': .4, 'Floor ring': .35, 'Mask strap': .15, 'Piping': .35, 'Ceiling vent': .35, 'Ceiling dish': .6, 'Hatch way frame': .35, 'Hall way frame': .35, 'Handset': .25, 'Mask': .4, 'Mask eye': .4, 'Filter': .4, 'Extinguisher': .4, 'Hose': .3, 'Grab bar': .35,
    'Gallery rail': .25, 'Gallery': .5, 'Gallery band': .5, 'Canopy band': .3, 'Canopy lamp rim': .4, 'Hinge ring': .4, 'Hinge lug': .4, 'Bridge side': .2, 'Ball': .3, 'Warm window': .4, 'Saucer roof': .7, 'Telephone cord': .5, 'Air unit': .3, 'Outside rib': .7, 'Trigger': .2, 'Clasp': .2, 'Splice': 1, 'Tower base': .3, 'Lit sign': .2, 'Lit sign glass': .2, 'Sill': .2, 'Telephone': .3, 'Cab beam': .2}
SMALL = ('Steps', 'Stair rail', 'Splice', 'Joint plate', 'Landing', 'Gallery post', 'Mark', 'Port stud', 'Port bolt', 'Port ring', 'Call ring', 'Call button', 'Call plate', 'Dial line', 'Dial back', 'Dial face', 'Roof post', 'Air unit slat', 'Window seal', 'Front frame', 'Sill', 'Hinge ring', 'Way floor', 'Bridge edge')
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
