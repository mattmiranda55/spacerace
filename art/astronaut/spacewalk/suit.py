"""The spacewalk suit's cloth: thick white layers over a pressure suit, a charcoal yoke, bellows at the waist, elbows and knees, and a jacket that ends in a loose hem.
Its shape is one formula, plain(points), like the launch suit's."""
bone = paint('bone cloth', '#e4e1d9', .84, grain=.75, grain_size=900, edge=0, wear=.22)
stone = paint('stone cloth', '#c3bfb5', .86, grain=.75, grain_size=900, edge=0, wear=.2)
coal = paint('coal cloth', '#30343a', .88, grain=.9, grain_size=900, edge=0)
ribs = paint('rib cloth', '#2a2d33', .80, grain=.6, grain_size=1300, edge=0)
cord = paint('cord', '#cf5a28', .62, edge=0); stitch = paint('seam cord', '#a09c92', .8, edge=0); black = paint('black', '#121316', .55, edge=0); steel = paint('steel', '#b9bcc0', .26, 1., edge=0)
SH, EL, WR, HI, KN, AN = (arr(JOINTS[k]) for k in ('shoulder', 'elbow', 'wrist', 'hip', 'knee', 'ankle')); AX = arr(ARM)
TORSO = [(z + SOLE, *q) for z, *q in ((.80, .150, .118, .014), (.88, .194, .148, .016), (.96, .202, .156, .014), (1.05, .194, .150, .010), (1.15, .202, .160, .008), (1.28, .210, .170, .008), (1.40, .206, .170, .008), (1.46, .186, .163, .004), (1.50, .163, .155, .002), (1.54, .150, .150, 0), (1.60, .150, .150, 0))]
SLEEVE = [(-.05, .088), (.0, .104), (.05, .106), (.12, .100), (.20, .093), (.292, .088), (.36, .086), (.42, .079), (.47, .068), (.52, .062), (.60, .060)]
LEG = [(z + SOLE, r) for z, r in ((.96, .110), (.88, .117), (.76, .110), (.64, .102), (.55, .096), (.50, .095), (.44, .095), (.34, .091), (.24, .092), (.17, .097), (.08, .098))]; OUTWARD = .022
def arm_at(p): q = p - SH; q = np.stack([np.abs(p[..., 0]) - SH[0], q[..., 1], q[..., 2]], -1); s = q @ AX; r = q - s[..., None] * AX; return s, np.linalg.norm(r, axis=-1), r
def leg_mid(z): t = np.clip((HI[2] - z) / (HI[2] - KN[2]), 0, 1); u = np.clip((KN[2] - z) / (KN[2] - AN[2]), 0, 1); return HI[0] + (KN[0] - HI[0]) * t + (AN[0] - KN[0]) * u + OUTWARD * step(.14, .44, z), HI[1] + (KN[1] - HI[1]) * t + (AN[1] + .008 - KN[1]) * u
def torso(p):
    z = p[..., 2]; w, d, m = (table(z, [(r[0], r[k]) for r in TORSO]) for k in (1, 2, 3)); x, y = np.abs(p[..., 0]) / w, np.abs(p[..., 1] - m) / d; e = 2 + .5 * step(1.50 + SOLE, 1.38 + SOLE, z); k = (x**e + y**e) ** (1 / e)
    return np.maximum(np.maximum((k - 1) * np.minimum(w, d) * .95, z - TORSO[-1][0]), TORSO[0][0] - z)
def plain(p):
    z = p[..., 2]; q = np.stack([np.abs(p[..., 0]), p[..., 1], z], -1); s, r, _ = arm_at(p); arm = np.maximum(r - table(s, SLEEVE), np.maximum(-.05 - s, s - (UPPER + FORE + .02))) * .97
    mx, my = leg_mid(z); leg = np.maximum((np.hypot((q[..., 0] - mx) / .92, q[..., 1] - my) - table(z, LEG)) * .95, np.maximum(z - (HI[2] + .05), .09 + SOLE - z))
    body = grow(torso(p), capsule(q, (.07, .012, 1.395 + SOLE), (SH[0] - .010, SH[1], SH[2] - .004), .125, .105), .06); body = grow(body, ball(q, (.080, .080, .915 + SOLE), (.104, .092, .105)), .05); return grow(grow(body, leg, .030), arm, .030)
ELBOW, KNEE_AT, WAIST = UPPER, float(KN[2]), 1.010 + SOLE; HEM = WAIST + .032
def level(p): return p[..., 2] - .10 * p[..., 1]  # Heights on the body lean down toward the front.
def band(v, mid, half): return half - np.abs(v - mid)
def yoke(p): q = (p - arr((0, .012, 1.600 + SOLE))) / arr((.330, .40, .235)); return (1 - np.linalg.norm(q, axis=-1)) * .235
def elbows(p): s, r, _ = arm_at(p); return np.minimum(band(s, ELBOW, .062), .14 - r)
def knees(p): return band(p[..., 2], KNEE_AT + .002, .076)
def belt(p): return np.minimum(band(level(p), WAIST, .032), .28 - np.abs(p[..., 0]))
def armband(p): s, r, _ = arm_at(p); return np.minimum(np.minimum(band(s, .188, .0105), .14 - r), torso(p) - .012)
def legband(p): return np.minimum(band(p[..., 2], .700 + SOLE, .0105), -p[..., 0])  # On the right leg only, to tell people apart.
def flank(p): z = p[..., 2] - SOLE; return np.minimum(np.abs(p[..., 0]) - table(z, ((1.03, .140), (1.15, .138), (1.28, .150), (1.40, .175))), .5)
def outseam(p): return p[..., 1] - .012
def sleeve_seam(p): _, _, r = arm_at(p); return r[..., 1] - .012
PANELS = [(yoke, 1), (elbows, 2), (knees, 2), (belt, 2), (legband, 5), (flank, 4), (armband, 5)]; LINES = [outseam, sleeve_seam]; CLOTHS = [bone, coal, ribs, coal, stone, cord]
def region(p):
    z = p[:, 2]; s, r, _ = arm_at(p); arm = (r < .140) & (s > .075); body = ~arm; out = np.zeros(len(p), int); out[(flank(p) > 0) & body & (level(p) > HEM) & (z < 1.42 + SOLE)] = 4
    out[(knees(p) > 0) & body] = 2; out[(legband(p) > 0) & body] = 5; out[(elbows(p) > 0) & arm] = 2; out[(armband(p) > 0) & arm] = 5; out[(belt(p) > 0) & body] = 2; out[yoke(p) > 0] = 1; return out
def folds(p, n):
    """Thick cloth: fewer and rounder folds than the launch suit, deepest beside the joints."""
    z = p[:, 2] - SOLE; s, r, off = arm_at(p); x = np.abs(p[:, 0]); arm = step(.150, .125, r) * step(.0, .07, s); mx, my = leg_mid(p[:, 2]); leg = step(.90, .80, z) * (1 - arm); body = (1 - arm) * (1 - leg); flat = np.sign(p[:, 0]) * 5.1
    def soft(a): return 1 - np.sqrt(np.abs(a) ** 2 + .02) * 2.0
    turn = np.arctan2(off[:, 1], off @ np.cross(AX, (0, 1, 0))); warp = noise(np.stack([s * 7, np.cos(turn), np.sin(turn) + flat], -1)); a = soft(noise(np.stack([(s + .035 * np.sin(turn + flat) + warp * .018) / .042, np.cos(turn) * .75, np.sin(turn) * .9 + flat], -1)))
    d = arm * a * .0068 * (.35 + .9 * np.exp(-((s - ELBOW) / .12) ** 2) + .9 * np.exp(-((s - .06) / .06) ** 2) + .8 * np.exp(-((s - .42) / .04) ** 2)) * step(.485, .445, s)
    t = np.arctan2(p[:, 1] - my, x - mx); warp = noise(np.stack([z * 7, np.cos(t), np.sin(t) + flat], -1)); a = soft(noise(np.stack([(z + .045 * np.sin(t + flat) + warp * .025) / .052, np.cos(t) * .7, np.sin(t) * .7 + flat], -1)))
    d += leg * a * .0075 * (.40 + .8 * np.exp(-((z - .50) / .13) ** 2) + 1.0 * np.exp(-((z - .84) / .08) ** 2) + 1.0 * np.exp(-((z - .22) / .06) ** 2))
    q = np.stack([p[:, 0] / .16, p[:, 1] / .16, z / .055 + p[:, 0] * 4], -1); w = noise(np.stack([p[:, 0] / .2, p[:, 1] / .2, z / .2], -1)); a = soft(noise(q + w[:, None] * .7)); d += body * a * .0058 * (.30 + 1.0 * np.exp(-((z - 1.10) / .05) ** 2) + 1.0 * np.exp(-((z - .93) / .05) ** 2) + .8 * np.exp(-(((x - .21) / .06) ** 2 + ((z - 1.30) / .09) ** 2)))
    return d + .0022 * noise(p / .13)
def rib(p, k):
    s, r, _ = arm_at(p); z = p[:, 2]; arm = (r < .140) & (s > .10); low = z < .7; along = np.where(arm, s, np.where(low, z, level(p))); pitch = np.where(arm, .0248, np.where(low, .0304, .0160)); mid = np.where(arm, ELBOW, np.where(low, KNEE_AT + .002, WAIST)); half_ = np.where(arm, .062, np.where(low, .076, .032)); q = ((along - mid + half_) / pitch) % 1
    return np.where(k == 2, np.sin(np.pi * q) ** .6 * np.where(arm, .0085, np.where(low, .0095, .0060)) - .0050, 0)
def hem(p):
    """The jacket and the trouser legs stand off what is under them."""
    s, r, _ = arm_at(p); arm = (r < .140) & (s > .075); return .0130 * step(HEM - .0005, HEM + .0045, level(p)) * step(1.16 + SOLE, 1.06 + SOLE, p[:, 2]) * ~arm
FINE = .0062; BOUNDS = (-.70, -.24, .08), (.70, .28, 1.62 + SOLE)
def ends(p): s, r, _ = arm_at(p); return np.minimum(np.minimum(np.maximum(1.528 + SOLE - p[..., 2], np.hypot(p[..., 0], p[..., 1]) - .158), np.where(r < .12, UPPER + FORE - .084 - s, 1)), p[..., 2] - (.172 + SOLE))
arm_part = lambda p: (arm_at(p)[1] < .135) & (arm_at(p)[0] > .08)
def seams(): return {'yoke': pairs[(left != right) & ((left == 1) | (right == 1))], 'rib': pairs[(left != right) & ((left == 2) | (right == 2)) & (left != 1) & (right != 1)], 'flank': between(0, 4), 'side': along_line(0, lambda p: ~arm_part(p) & (p[:, 2] < WAIST) & (np.abs(p[:, 0]) > leg_mid(p[:, 2])[0])), 'sleeve': along_line(1, lambda p: arm_part(p) & (arm_at(p)[2][:, 2] > 0))}
def sew():
    piping('Yoke cord', SEAMS['yoke'], .0036, cord, lift=.0016); piping('Rib edge', SEAMS['rib'], .0028, black, lift=.0008)
    _, rim = borders(f, np.zeros(len(f))); piping('Trouser hem', rim[v[rim].mean(1)[:, 2] < .35], .0062, coal, lift=.0010)
    for k, n in (('flank', 'Flank seam'), ('side', 'Side seam'), ('sleeve', 'Sleeve seam')): piping(n, SEAMS[k], .0016, stitch, lift=.0005)
