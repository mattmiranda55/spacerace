"""The person: 1.78 m tall, standing with the arms held out a little. All sizes are in meters.
Up is z, the face looks to -y, and the left hand is at +x. Boots lift everyone by SOLE."""
import numpy as np, openvdb
from mathutils.bvhtree import BVHTree

TALL, SOLE = 1.78, .028
def at(x, y, z): return V((x, y, z + SOLE))
LEAN = math.radians(38)  # How far the arms are from hanging straight down.
ARM = V((math.sin(LEAN), 0, -math.cos(LEAN)))
JOINTS = {'hips': at(0, .005, .955), 'spine': at(0, .010, 1.06), 'chest': at(0, .015, 1.20), 'neck': at(0, .022, 1.475), 'head': at(0, .008, 1.565), 'top': at(0, .008, TALL), 'hinge': at(0, .000, 1.671), 'brow': at(0, -.140, 1.700),
          'collar': at(.030, .0, 1.405), 'shoulder': at(.180, .012, 1.402), 'hip': at(.090, .005, .915), 'knee': at(.098, -.004, .500), 'ankle': at(.104, .016, .082), 'ball': at(.112, -.112, .022), 'toe': at(.116, -.185, .022)}
UPPER, FORE = .292, .258  # Shoulder to elbow, elbow to wrist.
JOINTS['elbow'] = JOINTS['shoulder'] + ARM * UPPER + V((0, .006, 0))
JOINTS['wrist'] = JOINTS['shoulder'] + ARM * (UPPER + FORE) + V((0, -.004, 0))
JOINTS['palm'] = JOINTS['wrist'] + ARM * .085

# --- Distances to simple shapes, for whole arrays of points at once.
def arr(v): return np.asarray(v, float)
def grow(a, b, k):
    """Joins two shapes with a soft crease, k wide."""
    h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k / 4
def table(x, rows):
    """Reads a smooth value from rows of (x, value)."""
    xs, ys = arr([r[0] for r in rows]), arr([r[1] for r in rows]); o = np.argsort(xs); xs, ys = xs[o], ys[o]
    s = np.gradient(ys, xs); i = np.clip(np.searchsorted(xs, x) - 1, 0, len(xs) - 2); h = xs[i + 1] - xs[i]; t = np.clip((x - xs[i]) / h, 0, 1)
    return (2 * t**3 - 3 * t**2 + 1) * ys[i] + (t**3 - 2 * t**2 + t) * h * s[i] + (3 * t**2 - 2 * t**3) * ys[i + 1] + (t**3 - t**2) * h * s[i + 1]
def capsule(p, a, b, ra, rb):
    a, b = arr(a), arr(b); d = b - a; t = np.clip(((p - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(p - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
def ball(p, c, r):
    """A stretched ball. r is its three half sizes."""
    q = (p - arr(c)) / arr(r); k = np.linalg.norm(q, axis=-1); return (k - 1) * k / np.maximum(np.linalg.norm(q / arr(r), axis=-1), 1e-9)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def _hash(i): i = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 % 1000003).astype(np.int64); i = (i ^ (i >> 13)) * 1274126177; return ((i ^ (i >> 16)) & 0xffff) / 32767.5 - 1
def noise(p):
    """Smooth random numbers, about -1 to 1."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * f * (f * (f * 6 - 15) + 10); out = 0.
    for k in range(8): c = arr([k & 1, k >> 1 & 1, k >> 2 & 1]); out = out + _hash(i + c.astype(np.int64)) * np.prod(np.where(c > 0, f, 1 - f), axis=-1)
    return out

# --- From a distance to a mesh.
def surface(shape, low, high, size):
    """Quads where shape(points) is zero, size apart."""
    low, high = arr(low), arr(high); n = np.ceil((high - low) / size).astype(int) + 1; g = np.empty(n, np.float32); ys, zs = (low[k] + np.arange(n[k]) * size for k in (1, 2))
    for i in range(n[0]): g[i] = shape(np.stack(np.broadcast_arrays(low[0] + i * size, ys[:, None], zs[None, :]), -1))
    grid = openvdb.FloatGrid(1.); grid.copyFromArray(np.clip(g, -4 * size, 4 * size)); v, q = grid.convertToQuads(0.); return low + v * size, q.astype(int)
def pull(v, shape, times=2, e=.0006):
    """Moves points onto the surface."""
    for _ in range(times): n = slope(v, shape, e); v = v - n * shape(v)[:, None]
    return v
def slope(v, shape, e=.0015):
    n = np.stack([shape(v + arr(d) * e) - shape(v - arr(d) * e) for d in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], -1) / (2 * e); return n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
def finer(v, q):
    """Cuts every quad in four."""
    e = np.sort(np.stack([q, np.roll(q, -1, 1)], -1).reshape(-1, 2), 1); u, inv = np.unique(e, axis=0, return_inverse=True); inv = inv.reshape(-1, 4); n, m = len(v), len(v) + len(u)
    w = np.concatenate([v, v[u].mean(1), v[q].mean(1)]); c = m + np.arange(len(q)); return w, np.concatenate([np.stack([q[:, k], n + inv[:, k], c, n + inv[:, k - 1]], 1) for k in range(4)])
def triangles(q): return np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
def cut(v, f, marks, line, bit):
    """Splits triangles where line(points) changes sign, so a panel's edge is clean. Points on the edge get the bit in marks."""
    g = line(v); g = np.where(np.abs(g) < 2e-5, 2e-5, g); s = g > 0; split = s[f].any(1) & ~s[f].all(1); keep, t = f[~split], f[split]
    if not len(t): return v, f, marks
    lone = np.where(s[t].sum(1) == 1, s[t].argmax(1), (~s[t]).argmax(1)); r = np.arange(len(t)); a, b, c = t[r, lone], t[r, (lone + 1) % 3], t[r, (lone + 2) % 3]
    e = np.sort(np.concatenate([np.stack([a, b], 1), np.stack([a, c], 1)]), 1); u, inv = np.unique(e, axis=0, return_inverse=True); inv = inv.ravel(); k = g[u[:, 0]] / (g[u[:, 0]] - g[u[:, 1]])
    new = v[u[:, 0]] + (v[u[:, 1]] - v[u[:, 0]]) * k[:, None]; ab, ac = len(v) + inv[:len(t)], len(v) + inv[len(t):]
    return np.concatenate([v, new]), np.concatenate([keep, np.stack([a, ab, ac], 1), np.stack([ab, b, c], 1), np.stack([ab, c, ac], 1)]), np.concatenate([marks, (marks[u[:, 0]] & marks[u[:, 1]]) | bit])
def chains(edges):
    """Edges joined into lines. Gives (points, whether it closes)."""
    near = {}
    for a, b in edges: near.setdefault(a, []).append(b); near.setdefault(b, []).append(a)
    out, seen = [], set()
    for first in sorted(near, key=lambda k: len(near[k]) == 2):
        for go in near[first]:
            if (first, go) in seen: continue
            path = [first, go]; seen |= {(first, go), (go, first)}
            while len(near[path[-1]]) == 2:
                n = next((x for x in near[path[-1]] if (path[-1], x) not in seen), None)
                if n is None: break
                seen |= {(path[-1], n), (n, path[-1])}; path.append(n)
            out.append((path[:-1], True) if path[0] == path[-1] and len(path) > 3 else (path, False))
    return out
def normals(v, f):
    n = np.zeros_like(v); c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3): np.add.at(n, f[:, k], c)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]
def solid(shape, low, high, size, lines=(), keep=None, detail=None, fine=True):
    """A mesh of a shape, cut along lines. keep(points) says which triangles stay. detail(points, normals) moves the surface. Gives points, triangles and where each point was before the detail."""
    v, q = surface(shape, low, high, size); v = pull(v, shape)
    if fine: v, q = finer(v, q); v = pull(v, shape, 1)
    f = triangles(q); marks = np.zeros(len(v), int)
    for k, g in enumerate(lines): v, f, marks = cut(v, f, marks, g, 1 << k)
    if keep is not None: f = f[keep(v[f].mean(1))]; used = np.unique(f); new = np.full(len(v), -1); new[used] = np.arange(len(used)); v, f = v[used], new[f]
    rest = v.copy()
    if detail is not None: v = v + normals(v, f) * detail(rest)[:, None]
    return v, f, rest
def borders(f, kind):
    """The edges between panels of different kinds, and the edges of the mesh."""
    e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1); who = np.tile(np.arange(len(f)), 3); o = np.lexsort((e[:, 1], e[:, 0])); e, who = e[o], who[o]; same = np.zeros(len(e), bool); same[:-1] = (e[1:] == e[:-1]).all(1); i = np.nonzero(same)[0]; lone = ~same; lone[i + 1] = False
    return e[i][kind[who[i]] != kind[who[i + 1]]], e[lone]
def smooth_path(p, closed, times=6):
    p = p.copy()
    for _ in range(times): a = (np.roll(p, 1, 0) + np.roll(p, -1, 0)) / 2; p = np.where(closed | ((np.arange(len(p)) > 0) & (np.arange(len(p)) < len(p) - 1))[:, None], p * .5 + a * .5, p)
    return p
def cords(name, v, N, edges, prof, m, tie, lift=0., least=.05, gap=.004):
    """A cord along edges of a mesh. tie(object) makes it follow the skeleton."""
    for path, closed in chains(edges):
        p = v[path]; ring = np.concatenate([p, p[:1]]) if closed else p; u = N[path]; u = np.concatenate([u, u[:1]]) if closed else u
        if np.linalg.norm(np.diff(ring, axis=0), axis=1).sum() < least: continue
        if closed: p, u = smooth_path(p, True), smooth_path(N[path], True); p, u = np.concatenate([p, p[:1]]), np.concatenate([u, u[:1]])
        else: p, u = smooth_path(p, False), smooth_path(u, False)
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); c = max(8, int(run[-1] / gap)); t = np.linspace(0, run[-1], c + 1); t = t[:-1] if closed else t
        p, u = (np.stack([np.interp(t, run, a[:, k]) for k in range(3)], 1) for a in (p, u)); tie(sweep(name, [V(x) for x in p + u * lift], prof, m, up=[V(x) for x in u], closed=closed))
def skinned(name, v, f, mats, kind=None):
    o = thing(name, v, f.tolist(), mats, of=None if kind is None else kind.tolist(), smooth=0); o.data.polygons.foreach_set('use_smooth', [True] * len(f)); return o
