"""Checks what crosses, and how much room there is. Run it after build.py. Every line starts with FIT."""
from mathutils.bvhtree import BVHTree
scene().view_layers[0].update(); g_ = bpy.context.evaluated_depsgraph_get()
def tris(name, want=None, skip=()):
    """What's in a piece, copies too, as one surface."""
    v, f = [], []
    def add(o, M):
        if o.instance_type == 'COLLECTION':
            for q in o.instance_collection.objects: add(q, M @ o.matrix_world @ q.matrix_world if M is None else M @ q.matrix_world)
            return
        base = o.name.split('.')[0]
        if o.type != 'MESH' or (want and base not in want) or base in skip: return
        m = o.evaluated_get(g_).to_mesh() if o.name in scene().objects else o.data; k = len(v); v.extend(M @ x.co for x in m.vertices); f.extend(tuple(k + i for i in p.vertices) for p in m.polygons)
    for o in bpy.data.collections[KIND + name].objects:
        if o.instance_type == 'COLLECTION':
            for q in o.instance_collection.objects: add(q, o.matrix_world @ q.matrix_world)
        else: add(o, o.matrix_world)
    return v, BVHTree.FromPolygons(v, f)
GEAR = ('Floor track', 'Floor joint')
things = {n: tris(n, skip=GEAR) for n in ('hull', 'way down', 'counter', 'table', 'deck', 'deck rail', 'ladder', 'seats', 'screens', 'lockers', 'beds', 'washroom', 'way in', 'way in open', 'racks', 'stowage', 'safety', 'ducts', 'worktop things', 'dome bags', 'dome lamps', 'people')}
for a, b, why in (('people', 'ladder', 'hands and feet touch'), ('people', 'deck', ''), ('people', 'counter', ''), ('people', 'racks', ''), ('people', 'table', ''), ('people', 'stowage', ''), ('people', 'way down', ''), ('seats', 'deck', ''), ('seats', 'deck rail', ''), ('seats', 'screens', ''), ('seats', 'hull', ''), ('ladder', 'deck', ''), ('ladder', 'beds', ''), ('racks', 'counter', ''), ('racks', 'way in', ''), ('stowage', 'counter', ''), ('stowage', 'racks', ''), ('stowage', 'ducts', ''), ('stowage', 'worktop things', ''), ('safety', 'racks', ''), ('safety', 'way in', ''), ('safety', 'counter', ''), ('safety', 'worktop things', ''), ('safety', 'stowage', ''), ('washroom', 'lockers', ''), ('washroom', 'way in', ''), ('way in open', 'washroom', ''), ('way in open', 'people', ''), ('way in open', 'deck', ''), ('way in open', 'safety', ''), ('way in open', 'way down', ''), ('beds', 'lockers', ''), ('dome bags', 'ducts', ''), ('dome bags', 'dome lamps', ''), ('dome lamps', 'ducts', '')):
    n = len(things[a][1].overlap(things[b][1])); d = 0 if n else min((h[3] for h in (things[b][1].find_nearest(p, 5) for p in things[a][0][::9]) if h[0]), default=9); print('FIT', f'{a} and {b}: ', f'CROSS, {n} faces' if n else f'{d * 1000:.0f} mm apart', why)
