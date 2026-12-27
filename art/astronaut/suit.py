"""The launch suit's cloth: a bone colored coverall with a charcoal yoke, ribbed joints and a slanted zip.
Its shape is one formula, body(points). Panels are drawn on it by lines that are zero on their edge."""
bone = paint('bone cloth', '#dedad0', .80, grain=.55, grain_size=1500, edge=0, wear=.25)
stone = paint('stone cloth', '#b4b0a6', .84, grain=.6, grain_size=1300, edge=0, wear=.2)
coal = paint('coal cloth', '#30343a', .86, grain=.8, grain_size=1300, edge=0)
ribs = paint('rib cloth', '#24272c', .78, grain=.5, grain_size=1800, edge=0)
cord = paint('cord', '#cf5a28', .62, edge=0)
stitch = paint('seam cord', '#8f8b82', .8, edge=0)
black = paint('black', '#121316', .55, edge=0)
steel = paint('steel', '#b9bcc0', .26, 1., edge=0)

SH, EL, WR, HI, KN, AN = (arr(JOINTS[k]) for k in ('shoulder', 'elbow', 'wrist', 'hip', 'knee', 'ankle')); AX = arr(ARM)
TORSO = [(z + SOLE, *q) for z, *q in ((.835, .130, .100, .012), (.90, .172, .124, .014), (.96, .180, .128, .012), (1.05, .163, .114, .006), (1.14, .160, .112, .004), (1.25, .172, .122, .006), (1.34, .180, .126, .012), (1.41, .166, .112, .016), (1.455, .134, .112, .008), (1.49, .113, .113, .004), (1.53, .110, .110, .004))]  # Height, half width, half depth, middle.
SLEEVE = [(-.05, .052), (.0, .067), (.05, .070), (.10, .066), (.20, .060), (.292, .0565), (.36, .0575), (.46, .050), (.55, .044), (.60, .043)]  # Along the arm.
LEG = [(z + SOLE, r) for z, r in ((.96, .098), (.88, .100), (.76, .094), (.64, .083), (.55, .074), (.50, .071), (.44, .068), (.37, .063), (.33, .056), (.28, .053), (.10, .050))]
def arm_at(p): q = p - SH; q = np.stack([np.abs(p[..., 0]) - SH[0], q[..., 1], q[..., 2]], -1); s = q @ AX; r = q - s[..., None] * AX; return s, np.linalg.norm(r, axis=-1), r
def leg_mid(z): t = np.clip((HI[2] - z) / (HI[2] - KN[2]), 0, 1); u = np.clip((KN[2] - z) / (KN[2] - AN[2]), 0, 1); return HI[0] + (KN[0] - HI[0]) * t + (AN[0] - KN[0]) * u, HI[1] + (KN[1] - HI[1]) * t + (AN[1] + .008 - KN[1]) * u
def torso(p):
    z = p[..., 2]; w, d, m = (table(z, [(r[0], r[k]) for r in TORSO]) for k in (1, 2, 3)); x, y = np.abs(p[..., 0]) / w, np.abs(p[..., 1] - m) / d; k = (x**2.35 + y**2.35) ** (1 / 2.35)
    return np.maximum(np.maximum((k - 1) * np.minimum(w, d) * .95, z - TORSO[-1][0]), TORSO[0][0] - z)
def plain(p):
    """The body in smooth cloth, with no folds."""
    z = p[..., 2]; q = np.stack([np.abs(p[..., 0]), p[..., 1], z], -1); s, r, _ = arm_at(p); arm = np.maximum(r - table(s, SLEEVE), np.maximum(-.05 - s, s - (UPPER + FORE + .02))) * .97
    mx, my = leg_mid(z); leg = np.maximum((np.hypot((q[..., 0] - mx) / .92, q[..., 1] - my) - table(z, LEG)) * .95, np.maximum(z - (HI[2] + .05), AN[2] + .02 - z))
    body = grow(torso(p), capsule(q, (.05, .014, 1.405 + SOLE), (SH[0] - .010, SH[1], SH[2] - .004), .084, .070), .07); body = grow(body, ball(q, (.074, .070, .915 + SOLE), (.092, .078, .098)), .05)
    return grow(grow(body, leg, .035), arm, .035)

# --- Where the panels are. Each is above zero inside.
ELBOW, KNEE_AT = UPPER, float(KN[2])
def in_arm(p): s, r, _ = arm_at(p); return np.minimum(.11 - r, s + .02)
def yoke(p): q = (p - arr((0, .012, 1.570 + SOLE))) / arr((.315, .34, .262)); k = np.linalg.norm(q, axis=-1); return (1 - k) * .24
def band(v, mid, half): return half - np.abs(v - mid)
def elbows(p): s, r, _ = arm_at(p); return np.minimum(band(s, ELBOW, .052), .10 - r)
def knees(p): return band(p[..., 2] - .10 * np.minimum(p[..., 1] - KN[1], 0) * 0, KNEE_AT + .002, .060)
def belt(p): return np.minimum(band(p[..., 2] - .10 * p[..., 1], 1.052 + SOLE, .030), .26 - np.abs(p[..., 0]))
def armband(p): s, r, _ = arm_at(p); return np.minimum(band(s, .158, .0085), .10 - r)
def seat_patch(p):
    q = np.abs(p[..., 0]); mx, my = leg_mid(p[..., 2]); inner = .012 - (q - mx + .035) + (p[..., 1] - my) * 1.2 - .046 - ((p[..., 2] - (.745 + SOLE)) / .20) ** 2 * .060; back = -ball(np.stack([q, p[..., 1], p[..., 2]], -1), (.060, .140, .895 + SOLE), (.105, .090, .115)); return -grow(-inner, -back, .04)
def flank(p):
    """The softer panel down each side of the chest."""
    z = p[..., 2] - SOLE; return np.minimum(np.abs(p[..., 0]) - table(z, ((1.05, .118), (1.15, .110), (1.28, .122), (1.40, .150))) - .012 * (p[..., 1] > 0), .5)
PANELS = [(yoke, 1), (elbows, 2), (knees, 2), (belt, 2), (seat_patch, 3), (flank, 4), (armband, 5)]
ZIP = (V((.052, 0, 1.50 + SOLE)), V((-.082, 0, 1.07 + SOLE)))
def zipper(p): a, b = ZIP; n = arr((b.z - a.z, 0, a.x - b.x)); return ((p - arr(a)) @ (n / np.linalg.norm(n)))
def outseam(p): return p[..., 1] - .010 - .0 * p[..., 0]
def sleeve_seam(p): _, _, r = arm_at(p); return r[..., 1] - .012
def shin(p): return p[..., 1] - .02
LINES = [zipper, outseam, sleeve_seam]
def region(p):
    """Which panel each point is in: 0 bone, 1 yoke, 2 ribs, 3 seat, 4 flank, 5 arm band."""
    z = p[:, 2]; s, r, _ = arm_at(p); arm = (r < .105) & (s > .055); leg = z < .86 + SOLE; out = np.zeros(len(p), int)
    out[(flank(p) > 0) & ~arm & (z > 1.05 + SOLE) & (z < 1.44 + SOLE)] = 4; out[(seat_patch(p) > 0) & (z > .56 + SOLE) & (z < 1.02 + SOLE) & ~arm] = 3; out[(knees(p) > 0) & ~arm] = 2; out[(elbows(p) > 0) & arm] = 2; out[(armband(p) > 0) & arm] = 5; out[(belt(p) > 0) & ~arm] = 2; out[(yoke(p) > 0)] = 1; return out
CLOTHS = [bone, coal, ribs, coal, stone, cord]

def folds(p, n):
    """How far the cloth stands off the plain shape: creases at the joints, pull lines on the chest, ribs where it bends."""
    z = p[:, 2] - SOLE; s, r, off = arm_at(p); x = np.abs(p[:, 0]); arm = step(.115, .095, r) * step(.0, .06, s); mx, my = leg_mid(p[:, 2]); leg = step(.90, .80, z) * (1 - arm); body = (1 - arm) * (1 - leg); flat = np.sign(p[:, 0]) * 7.3
    turn = np.arctan2(off[:, 1], off @ np.cross(AX, (0, 1, 0))); warp = noise(np.stack([s * 9, np.cos(turn) * 1.1, np.sin(turn) * 1.1 + flat], -1))
    a = 1 - np.abs(noise(np.stack([(s + .030 * np.sin(turn + flat) + warp * .012) / .027, np.cos(turn) * .75, np.sin(turn) * .9 + flat], -1))) * 2.2
    amount = .30 + 1.0 * np.exp(-((s - ELBOW) / .10) ** 2) + .9 * np.exp(-((s - .03) / .06) ** 2) + .8 * np.exp(-((s - .50) / .06) ** 2); d = arm * a * .0042 * amount
    t = np.arctan2(p[:, 1] - my, x - mx); warp = noise(np.stack([z * 8, np.cos(t), np.sin(t) + flat], -1))
    a = 1 - np.abs(noise(np.stack([(z + .040 * np.sin(t * 1. + flat) + warp * .02) / .036, np.cos(t) * .7, np.sin(t) * .7 + flat], -1))) * 2.2
    amount = .35 + .9 * np.exp(-((z - .50) / .10) ** 2) + 1.2 * np.exp(-((z - .84) / .07) ** 2) + 1.0 * np.exp(-((z - .40) / .04) ** 2); d += step(.35, .39, z) * leg * a * .0050 * amount
    q = np.stack([p[:, 0] / .13, p[:, 1] / .13, z / .038 + p[:, 0] * 6], -1); w = noise(np.stack([p[:, 0] / .16, p[:, 1] / .16, z / .16], -1)); a = 1 - np.abs(noise(q + w[:, None] * .7)) * 2.2
    amount = .28 + 1.1 * np.exp(-((z - 1.12) / .06) ** 2) + .9 * np.exp(-((z - 1.0) / .05) ** 2) + .9 * np.exp(-(((x - .17) / .05) ** 2 + ((z - 1.33) / .08) ** 2)); d += body * a * .0044 * amount
    return d + .0015 * noise(p / .11)

def rib(p, k):
    s, r, _ = arm_at(p); z = p[:, 2]; along = np.where((r < .10) & (s > .08), s, np.where(z < .7, z, z - .10 * p[:, 1])); pitch = np.where((r < .10) & (s > .08), .0149, np.where(z < .7, .0172, .0100)); mid = np.where((r < .10) & (s > .08), ELBOW, np.where(z < .7, KNEE_AT, 1.052 + SOLE)); q = ((along - mid) / pitch) % 1
    return np.where(k == 2, np.sin(np.pi * q) ** .7 * np.where(along == s, .0050, np.where(z < .7, .0058, .0032)) - .0028, 0)

# --- Building it.
FINE = globals().get('FINE', .0052)
v, q = surface(plain, (-.66, -.20, AN[2] - .01), (.66, .24, 1.60 + SOLE), FINE); v = pull(v, plain); v, q = finer(v, q); v = pull(v, plain, 1)
# Open ends at the neck, the wrists and the ankles, which the ring, the gloves and the boots cover.
def ends(p): s, r, _ = arm_at(p); return np.minimum(np.minimum(np.maximum(1.494 + SOLE - p[..., 2] + .10 * p[..., 1], np.hypot(p[..., 0], p[..., 1] - .004) - .1185), np.where(r < .09, UPPER + FORE - .004 - s, 1)), p[..., 2] - (.29 + SOLE))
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
arm_part = lambda p: (arm_at(p)[1] < .10) & (arm_at(p)[0] > .05)
SEAMS = {'yoke': pairs[(left != right) & ((left == 1) | (right == 1))], 'rib': pairs[(left != right) & ((left == 2) | (right == 2)) & (left != 1) & (right != 1)], 'seat': between(0, 3), 'flank': between(0, 4),
         'zip': along_line(0, lambda p: (p[:, 1] < 0) & (p[:, 2] > 1.082 + SOLE) & ~arm_part(p)), 'side': along_line(1, lambda p: ~arm_part(p) & (np.abs(p[:, 0]) > .10) & (p[:, 2] < 1.02 + SOLE) & (np.abs(p[:, 0]) > leg_mid(p[:, 2])[0])), 'sleeve': along_line(2, lambda p: arm_part(p) & (arm_at(p)[2][:, 2] > 0))}
# Cloth puffs up between seams and dips into them.
from mathutils.kdtree import KDTree
line_points = np.unique(np.concatenate([s.ravel() for s in SEAMS.values()])); tree = KDTree(len(line_points))
for i, k in enumerate(line_points): tree.insert(v[k], i)
tree.balance(); near = np.array([tree.find(p)[2] for p in v])
pk = np.zeros(len(v), int); np.maximum.at(pk, f.ravel(), np.repeat(kind, 3)); is_rib = np.zeros(len(v)); np.maximum.at(is_rib, f.ravel(), np.repeat((kind == 2) * 1, 3))
REST = v.copy(); lift = np.where(is_rib > 0, rib(v, np.where(is_rib > 0, 2, 0)) * step(.0, .006, near) + .0015, folds(v, n) * step(0, .03, near)) + .0042 * (1 - np.exp(-near / .011)) - .0030
v = v + n * lift[:, None]; N = normals(v, f)

# --- Weights, from a plain closed body without fingers.
wv, wq = surface(plain, (-.66, -.20, AN[2] - .02), (.66, .24, 1.60 + SOLE), .013); wv = pull(wv, plain)
SKIN = Skin(wv, wq, heat(wv, wq, [b for b in NAMES if not any(x in b for x in ('Toes', 'Foot', 'Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Little', 'Head', 'Visor'))]), 5)
piece('suit')
SUIT = thing('Suit', v, f.tolist(), CLOTHS, of=kind.tolist(), smooth=0); SUIT.data.polygons.foreach_set('use_smooth', [True] * len(f)); groups(SUIT, SKIN.at(REST))

def piping(name, edges, r, m, flat=1., lift=0.): cords(name, v, N, edges, [(a, b * flat) for a, b in circle(r, 8)], m, SKIN.wear, lift)
piping('Yoke cord', SEAMS['yoke'], .0026, cord, lift=.0012); piping('Seat seam', SEAMS['seat'], .0016, black, lift=.0006); piping('Rib edge', SEAMS['rib'], .0022, black, lift=.0008)
piping('Flank seam', SEAMS['flank'], .0013, stitch, lift=.0004); piping('Side seam', SEAMS['side'], .0013, stitch, lift=.0004); piping('Sleeve seam', SEAMS['sleeve'], .0013, stitch, lift=.0004); piping('Zip', SEAMS['zip'], .0052, black, .45, lift=.0014)
print('suit', len(v), 'points', len(f), 'triangles')
