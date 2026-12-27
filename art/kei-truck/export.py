"""Builds the kei truck, makes it light enough for the game, and saves it for Unity. In Blender: ROOT = '<repo>/'; exec(open(ROOT + 'art/kei-truck/export.py').read()). Then pick Space Race > Build art in Unity.
Each piece that moves is an object of its own, with its middle where it turns. LOD0 is up close and LOD1 is for farther away."""
import json
exec(open(ROOT + 'art/kei-truck/build.py').read())
from mathutils.bvhtree import BVHTree
OUT = ROOT + 'game/Assets/Art/'
# What each of Blender's paints is in the game. A few that look alike share one, because every paint on a piece costs time to draw.
GAME = {  # name: (color, rough, metal, glow, bump), then the Blender paints
    'Truck white': (('#e9e6dc', .34, 0, 0, 0), 'body white'), 'Truck red': (('#b8401f', .36, 0, 0, 0), 'stripe red'), 'Truck navy': (('#1f3552', .4, 0, 0, 0), 'letters navy'), 'Truck bed': (('#d6d2c6', .48, 0, 0, 0), 'bed white', 'wheel steel'),
    'Truck frame': (('#85857f', .55, .1, 0, 0), 'frame gray'), 'Truck plastic': (('#34373b', .62, 0, 0, 0), 'bumper plastic'), 'Truck black': (('#1b1c1e', .6, 0, 0, 0), 'dark plastic', 'under black', 'dial', 'door shut'), 'Truck rubber': (('#17181a', .85, 0, 0, 0), 'rubber', 'floor mat'),
    'Truck metal': (('#9a9c9d', .34, .9, 0, 0), 'plain metal'), 'Truck mirror': (('#e8eaec', .06, 1, 0, 0), 'mirror', 'lamp bowl'), 'Truck dash': (('#77756e', .7, 0, 0, 0), 'dash gray'), 'Truck card': (('#8c897f', .78, 0, 0, 0), 'door card'), 'Truck lining': (('#bdb8aa', .9, 0, 0, 0), 'roof lining'),
    'Truck cloth': (('#5f7078', .95, 0, 0, 0), 'seat cloth'), 'Truck vinyl': (('#3a4247', .6, 0, 0, 0), 'seat vinyl'), 'Truck amber': (('#d25f08', .15, 0, 0, 0), 'amber lens'), 'Truck tail red': (('#a01212', .15, 0, 0, 0), 'red lens'), 'Truck dial marks': (('#e9ede6', .5, 0, .6, 0), 'dial marks', 'lamp glow'),
}
WINDOW = 'Truck window'
SHINES = {'Beacon': ('Truck amber', '#ff6a08', 1.6), 'Brake lamps': ('Truck tail red', '#ff1e10', 1.5)}  # Pieces the game lights up, with another paint.
game_name = {KIND + old: new for new, (_, *olds) in GAME.items() for old in olds} | {KIND + 'window glass': WINDOW, KIND + 'lamp glass': WINDOW}

def game_paint(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); return m
# Densely cut shapes keep their look with far fewer faces.
LIGHTER = {'Cab': .16, 'Door left': .30, 'Door right': .30, 'Windshield': .16, 'Back window': .2, 'Door window': .16, 'Words': .7, 'Wiper blade': .3, 'Wiper arm': .4, 'Dash': .4, 'Seat': .4, 'Seat middle': .3, 'Seat back': .4, 'Back middle': .3, 'Headrest': .3, 'Radio key': .1, 'Pedal': .15, 'Pedal rib': .3, 'Dial ring': .5, 'Hinge leaf': .12, 'Hinge': .4, 'Rope hook': .4, 'Gate end': .1, 'Latch plate': .15,
    'Latch lever': .12, 'Guard post': .5, 'Guard foot': .15, 'Leaf spring': .15, 'Tail lamp': .3, 'Cross member': .12, 'Spare': .4, 'Exhaust': .4, 'Rear flap': .1, 'Mud flap': .1, 'Tank strap': .1, 'Lamp ring': .5, 'Lamp bowl': .4, 'Lamp rib': .5, 'Belt guide': .1, 'Belt buckle': .1, 'Wheel face': .55, 'Rim': .45, 'Tyre': .4, 'Bumper': .6, 'Bumper line': .5, 'Grille': .4, 'Grille slat': .3, 'Door pull': .2, 'Arm rest': .3, 'Steering rim': .5, 'Mirror arm': .4, 'Mirror': .5, 'Vent slat': 1, 'Knob': .5, 'Switch base': .15, 'Beacon switch': .15, 'Slider': .1, 'Stalk end': .15, 'Battery': .2, 'Tool box': .2, 'Engine': .2, 'Gearbox': .2, 'Fuel tank': .4}
def outside(me, middle):
    """Keeps the side of a window that faces out. The other side only makes it darker, and the cut edges, which are under the seals, would bend what it mirrors."""
    import bmesh; b = bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b, geom=[f for f in b.faces if f.normal.dot(f.calc_center_median() - middle) < .02], context='FACES')
    faces = sum((f.normal * f.calc_area() for f in b.faces), V((0, 0, 0))).normalized(); bmesh.ops.delete(b, geom=[f for f in b.faces if f.normal.dot(faces) < .75], context='FACES'); b.to_mesh(me); b.free()

def parts_of(*names): return [o for n in names for o in bpy.data.collections[KIND + n].objects if o.type == 'MESH']
def named(o): return o.name.split('.')[0]
def reach_y(o): return sum((o.matrix_world @ V(c)).y for c in o.bound_box) / 8
hands = [o for o in parts_of('inside') if named(o) == 'Dial hand']; hands.sort(key=reach_y)  # From right to left: the clock on the right, speed, revs.
speed_hand, rev_hand = hands[1], hands[2]; beacon = [o for o in parts_of('cab') if named(o) == 'Beacon']
brakes = [o for o in parts_of('under') if named(o) == 'Tail lamp' and o.data.materials[0].name == KIND + 'red lens' and abs(reach_y(o)) < .64]
apart = [speed_hand, rev_hand, *beacon, *brakes]
FACE_MIDDLE = lambda x: FACE @ V((x, .004, 0))
PIECES = {
    'Body': ([o for o in parts_of('cab', 'bed', 'guard', 'under', 'inside') if o not in apart], V((0, 0, 0))),
    'Door left': (parts_of('door left'), V((.365, .735, 0))), 'Door right': (parts_of('door right'), V((.365, -.735, 0))),
    'Gate left': (parts_of('gate left'), V((MIDDLE, .738, FLOOR))), 'Gate right': (parts_of('gate right'), V((MIDDLE, -.738, FLOOR))), 'Gate back': (parts_of('gate back'), V((X1, 0, FLOOR))),
    'Wheel front left': (parts_of('wheel front left'), V((0, TRACK, RADIUS))), 'Wheel front right': (parts_of('wheel front right'), V((0, -TRACK, RADIUS))), 'Wheel back left': (parts_of('wheel back left'), V((REAR, TRACK, RADIUS))), 'Wheel back right': (parts_of('wheel back right'), V((REAR, -TRACK, RADIUS))),
    'Steering wheel': (parts_of('steering wheel'), V(PIVOT)), 'Speed hand': ([speed_hand], FACE_MIDDLE(0)), 'Rev hand': ([rev_hand], FACE_MIDDLE(.108)), 'Beacon': (beacon, V((-.22, 0, 1.85))), 'Brake lamps': (brakes, V((X1, 0, .565))),
}
SMALL = ('Lamp rib', 'Dial mark', 'Radio key', 'Wheel nut', 'Valve', 'Pedal rib', 'Mat rib', 'Vent slat', 'Rope hook', 'Plate bolt', 'Knob', 'Slider', 'Slot')  # Too small to see from farther away.
def lighten():
    """Every object as plain points and faces, for both distances. All at once, because Blender works out the whole scene again each time it's asked."""
    dg = bpy.context.evaluated_depsgraph_get(); work = bpy.data.scenes.new('Work'); todo, out_ = {}, {}
    for objects, _ in PIECES.values():
        for o in objects:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); tris = sum(len(p.vertices) - 2 for p in me.polygons)
            for far in (0, 1):
                if far and named(o) in SMALL: continue
                c = bpy.data.objects.new('Light', me); work.collection.objects.link(c); ratio = LIGHTER.get(named(o), 1) * (.22 if far else 1); todo[o.name, far] = c
                if ratio < 1 and tris > 60: c.modifiers.new('Lighter', 'DECIMATE').ratio = max(ratio, 40 / tris)
    bpy.context.window_manager.windows[0].scene = work; work.view_layers[0].update(); dg = bpy.context.evaluated_depsgraph_get()
    for key, c in todo.items(): out_[key] = bpy.data.meshes.new_from_object(c.evaluated_get(dg))
    return out_
TURN = Matrix(((0, 1, 0, 0), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))  # So the truck looks along Unity's +Z, with its right side along +X.
shelf = bpy.data.scenes.get('Truck for the game') or bpy.data.scenes.new('Truck for the game'); report = {}

def join(name, objects, at, far):
    """Everything in a piece as one mesh, seen from where it turns."""
    import bmesh; b = bmesh.new(); mats = []; middle = V((-.1, 0, 1.2))
    for o in objects:
        if far and named(o) in SMALL: continue
        me = light[o.name, far]; me.transform(o.matrix_world); slot = []
        if me.materials[0].name == KIND + 'window glass': outside(me, middle)
        for m in me.materials:
            n = game_name[m.name]
            if n not in mats: mats.append(n)
            slot.append(mats.index(n))
        me.transform(TURN @ Matrix.Translation(-at))
        if o.matrix_world.determinant() < 0: me.flip_normals()
        for p in me.polygons: p.material_index = slot[p.material_index] if slot else 0
        b.from_mesh(me)
    out_ = bpy.data.meshes.new(name); b.to_mesh(out_); b.free()
    for n in mats: out_.materials.append(game_paint(n))
    out_.polygons.foreach_set('use_smooth', [True] * len(out_.polygons)); out_.set_sharp_from_angle(angle=math.radians(35)); o = bpy.data.objects.new(name, out_); shelf.collection.objects.link(o); o.location = TURN @ at; report[name] = (sum(len(p.vertices) - 2 for p in out_.polygons), len(mats)); return o

for o in list(shelf.collection.objects): bpy.data.objects.remove(o, do_unlink=True)
light = lighten(); made = [join(f'{n}_LOD{far}', objects, at, far) for n, (objects, at) in PIECES.items() for far in (0, 1)]

def shade(all_, rays=40, reach=1.6):
    """How much of the sky each corner can't see, in the green of its vertex color. The cab would be as bright as outside without it."""
    v, f = [], []
    for o in all_:
        n = len(v); clear_ = {i for i, m in enumerate(o.data.materials) if m.name == WINDOW}; v += [q.co + o.location for q in o.data.vertices]; f += [tuple(n + i for i in p.vertices) for p in o.data.polygons if p.material_index not in clear_]
    tree = BVHTree.FromPolygons(v, f); ways = [V((math.sqrt(1 - z * z) * math.cos(2.39996 * k), math.sqrt(1 - z * z) * math.sin(2.39996 * k), z)) for k in range(rays) for z in [1 - (k + .5) / rays]]
    for o in all_:
        me = o.data; seen, colors = {}, []; normals = [n.vector.copy() for n in me.corner_normals]  # Writing colors one by one would make Blender work the normals out again each time.
        for i, loop in enumerate(me.loops):
            n = normals[i]; key = (loop.vertex_index, round(n.x, 1), round(n.y, 1), round(n.z, 1))
            if key not in seen:
                p = me.vertices[loop.vertex_index].co + o.location + n * .006; q = n.to_track_quat('Z', 'Y'); free = 0
                for w in ways:
                    hit = tree.ray_cast(p, q @ w, reach); free += 1 if hit[0] is None else (hit[3] / reach) * .35
                seen[key] = 1 - free / rays
            colors += (0, seen[key], 0, 1)
        me.color_attributes.new('Shade', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', colors)
for far in (0, 1): shade([o for o in made if o.name.endswith(f'_LOD{far}')], 40 if far == 0 else 24)

window = bpy.context.window_manager.windows[0]; window.scene = shelf; bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + 'Kei truck.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, colors_type='LINEAR')
one = lambda name, color, rough, metal, glow, bump: dict(name=name, a=color, b=color, rough=rough, metal=metal, glow=glow, scale=1, bump=bump, stretch=[1, 1, 1], lo=.35, hi=.65, shaded=0 if glow else 1)
json.dump([one(n, *look_) for n, (look_, *_) in GAME.items()] + [one(f'Truck {n.lower()} lit', color, .3, 0, glow, 0) for n, (_, color, glow) in SHINES.items()], open(OUT + 'truck materials.json', 'w'), indent=1)
for n, r in report.items(): print('PIECE', n, *r)
for far in (0, 1): print('TOTAL', far, sum(r[0] for n, r in report.items() if n.endswith(str(far))))
unity = lambda q: tuple(round(x, 4) for x in ((lambda t: (-t.x, t.z, -t.y))(TURN.to_3x3() @ q)))
print('AXES wheel', unity((T(PIVOT) @ LEAN).to_3x3().col[2]), 'at', unity(V(PIVOT)), 'dials', unity(FACE.to_3x3().col[1]), 'eye', unity(V(VIEWS['seat'][0])))
