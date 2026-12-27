"""A map of the site for the game to grow grass on: red is how much grows, and green and blue are the ground's height, from 8 m under the pad to 24 m over it, in 65535 steps. x and y go the way Unity's x and z do on the model. Needs save from textures.py, and has to run before coast.py takes the name `away`."""
import numpy as np
from mathutils.bvhtree import BVHTree
POINTS = 1024  # Over the whole model, S meters.
OPEN = ('Dunes', 'Dunes near', 'Pines', 'Sand fence')  # Grass can stand under these.
def tree(objects):
    v, f = [], []
    for o in objects: n = len(v); v += [o.matrix_world @ p.co for p in o.data.vertices]; f += [[n + i for i in q.vertices] for q in o.data.polygons]
    return BVHTree.FromPolygons(v, f)
bpy.context.view_layer.update()
solid = [o for o in s.collection.all_objects if o.type == 'MESH' and 'cloud' not in o.name]; plain = lambda o: o.name.split('.')[0]
sand_tree, rest = tree([o for o in solid if plain(o).startswith('Dunes')]), tree([o for o in solid if plain(o) not in OPEN])
grows, high = np.zeros((POINTS, POINTS)), np.zeros((POINTS, POINTS)); down = Vector((0, 0, -1))
for j in range(POINTS):
    for i in range(POINTS):
        x, y = -((i + .5) / POINTS - .5) * S, -((j + .5) / POINTS - .5) * S; top = Vector((x, y, 200)); hit = sand_tree.ray_cast(top, down)[0]
        if hit is None: continue
        high[j, i] = hit.z; c = cover(x, y) * smooth(4, 7, from_line(x, y, RX, RY))
        if c > 0 and rest.ray_cast(top, down)[0] is None: grows[j, i] = c
# Nothing leans into a wall.
edge = np.pad(grows, 1); grows = np.where(np.min([np.roll(edge, (a, b), (0, 1)) for a in (-1, 0, 1) for b in (-1, 0, 1)], 0)[1:-1, 1:-1] > 0, grows, 0)
steps = np.round((high + 8) / 32 * 65535); save('Grass.png', np.stack([grows, steps // 256 / 255, steps % 256 / 255], 2)[::-1])
print('grass on', round(grows.mean() * S * S), 'square meters')
