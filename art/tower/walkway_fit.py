"""Measures how close the crew's walkway comes to the ship and the tower, in place and as it swings away. Run it after walkway.py. Every line starts with FIT."""
from mathutils.bvhtree import BVHTree
from mathutils import Vector
def gather(c, M, box, skip=()):
    """The parts of a collection, and of those in it, that come near a box, as one surface."""
    v, f = [], []
    def add(o, W):
        if o.instance_type == 'COLLECTION':
            for q in o.instance_collection.objects: add(q, W @ q.matrix_world)
            return
        if o.type != 'MESH' or o.name.split('.')[0] in skip: return
        p = [W @ Vector(x) for x in o.bound_box]
        if any(max(q[i] for q in p) < box[0][i] or min(q[i] for q in p) > box[1][i] for i in range(3)): return
        k = len(v); v.extend(W @ x.co for x in o.data.vertices); f.extend(tuple(k + i for i in p.vertices) for p in o.data.polygons)
    for o in c.objects: add(o, M @ o.matrix_world)
    return v, f
everywhere = ((-99, -99, 0), (99, 99, 200)); near_ = ((-14, -45, CREW - 9), (30, 12, CREW + 9)); HOOD_ = ('Hood folds', 'Hood lining', 'Hood lip', 'Hood collar', 'Hood floor')
av, af = gather(arm_, UP, everywhere, HOOD_); solid = {'ship': gather(rocket_, turned('Z', -90), near_), 'tower': gather(tower_, UP, near_), 'landing': gather(stays, T((0, 0, CREW)), near_, ('Hinge', 'Hinge lug', 'Turning motor'))}
trees = {n: BVHTree.FromPolygons(*q) for n, q in solid.items()}
for by in (0, 5, 15, 40, 70, AWAY):
    M = swung(by); pts = [M @ p for p in av]; mine = BVHTree.FromPolygons(pts, af)
    for n, tree_ in trees.items():
        hits = tree_.overlap(mine); names = ''
        if hits: p = pts[af[hits[0][1]][0]]; names = f'at {p.x:.2f} {p.y:.2f} {p.z - CREW:.2f}'
        d = min((h[3] for h in (tree_.find_nearest(p, 8) for p in pts[::7]) if h[0]), default=8); print('FIT', f'walkway at {by} degrees and {n}:', f'CROSS, {len(hits)} faces {names}' if hits else f'{d * 100:.0f} cm apart', flush=True)
# The catch arms and their carriage climb past the landing, with the walkway swung away.
whole_ = ((-99, -99, -99), (99, 99, 200)); moving = {'carriage': gather(carriage_, UP, whole_), **{f'catch arm at {by}': gather(catch_arm_, T((PIVOT, -APART, 0)) @ turned('Z', by), whole_) for by in (66, 40, 0)}}
away_pts = [swung(AWAY) @ p for p in av]; still_ = {'landing': gather(stays, T((0, 0, CREW)), ((-99, -99, CREW - 9), (99, 99, 200))), 'walkway swung away': (away_pts, af)}
for m, (sv, sf) in still_.items():
    tree_ = BVHTree.FromPolygons(sv, sf)
    for n, (v, f) in moving.items():
        hits = [z for z in range(58, 93) if tree_.overlap(BVHTree.FromPolygons([p + Vector((0, 0, z)) for p in v], f))]; print('FIT', n, 'climbing past the', m + ':', f'CROSS with the rails at {hits[0]} to {hits[-1]} m' if hits else 'clear', flush=True)
