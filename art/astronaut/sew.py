"""Turns a suit's shape into cloth: cuts the panels, adds folds and ribs, and makes it follow the skeleton. The suit's own file says what goes where."""
v, q = surface(plain, *BOUNDS, FINE); v = pull(v, plain); v, q = finer(v, q); v = pull(v, plain, 1)
f = triangles(q); marks = np.zeros(len(v), int)
v, f, marks = cut(v, f, marks, ends, 1 << 12); f = f[ends(v[f].mean(1)) > 0]
for k, (g, _) in enumerate(PANELS): v, f, marks = cut(v, f, marks, g, 1 << k)
for k, g in enumerate(LINES): v, f, marks = cut(v, f, marks, g, 1 << (k + 8))
used = np.unique(f); renew = np.full(len(v), -1); renew[used] = np.arange(len(used)); v, marks, f = v[used], marks[used], renew[f]
kind = region(v[f].mean(1)); n = normals(v, f)
e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); who = np.tile(np.arange(len(f)), 3); key = np.sort(e, 1); o = np.lexsort((key[:, 1], key[:, 0])); key, who = key[o], who[o]; same = np.nonzero((key[1:] == key[:-1]).all(1))[0]
pairs, left, right = key[same], kind[who[same]], kind[who[same + 1]]
def between(*ks): return pairs[(left != right) & np.isin(left, ks) & np.isin(right, ks)]
def along_line(k, keep): p = pairs[((marks[pairs[:, 0]] & marks[pairs[:, 1]]) >> (k + 8) & 1).astype(bool) & (left == right)]; return p[keep(v[p].mean(1))]
SEAMS = seams()
# Cloth puffs up between seams and dips into them.
from mathutils.kdtree import KDTree
line_points = np.unique(np.concatenate([s.ravel() for s in SEAMS.values()])); tree = KDTree(len(line_points))
for i, k in enumerate(line_points): tree.insert(v[k], i)
tree.balance(); near = np.array([tree.find(p)[2] for p in v])
pk = np.zeros(len(v), int); np.maximum.at(pk, f.ravel(), np.repeat(kind, 3)); is_rib = np.zeros(len(v)); np.maximum.at(is_rib, f.ravel(), np.repeat((kind == 2) * 1, 3))
REST = v.copy(); lift = np.where(is_rib > 0, rib(v, np.where(is_rib > 0, 2, 0)) * step(.0, .006, near) + .0015, folds(v, n) * step(0, .03, near)) + .0042 * (1 - np.exp(-near / .011)) - .0030 + hem(v)
v = v + n * lift[:, None]; N = normals(v, f)

# --- Weights, from a plain closed body without fingers.
wv, wq = surface(plain, *BOUNDS, .013); wv = pull(wv, plain)
SKIN = Skin(wv, wq, heat(wv, wq, [b for b in NAMES if not any(x in b for x in ('Toes', 'Foot', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Little', 'Head', 'Visor'))]), 5)
piece('suit')
SUIT = thing('Suit', v, f.tolist(), CLOTHS, of=kind.tolist(), smooth=0); SUIT.data.polygons.foreach_set('use_smooth', [True] * len(f)); groups(SUIT, SKIN.at(REST))

def piping(name, edges, r, m, flat=1., lift=0.): cords(name, v, N, edges, [(a, b * flat) for a, b in circle(r, 8)], m, SKIN.wear, lift)
sew()
print('suit', len(v), 'points', len(f), 'triangles')
