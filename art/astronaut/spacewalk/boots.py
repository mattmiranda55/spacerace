"""Moon boots: soft white uppers under the trouser hem, on a thick charcoal sole with deep lugs and a toe bumper."""
lug = paint('sole', '#33373d', .82, grain=.5, grain_size=500, edge=0); toecap = paint('boot toe', '#2a2d33', .70, grain=.3, grain_size=700, edge=0)
FOOT = arr(JOINTS['ankle']); SPLAY = Matrix.Rotation(math.radians(5), 4, 'Z'); TURN = arr(SPLAY.to_3x3()); B0 = arr((FOOT[0], FOOT[1], 0)); TOP = .235
def foot(p): return (p - B0) @ TURN
def upper(p):
    q = foot(p); z = q[..., 2]; h = grow(ball(q, (0, .030, .074), (.0540, .0600, .0620)), capsule(q, (0, -.002, .120), (.002, -.100, .074), .0590, .0440), .05); h = grow(h, ball(q, (.003, -.124, .056), (.0620, .0800, .0460)), .04); h = grow(h, ball(q, (.004, -.165, .050), (.0540, .0520, .0390)), .03)
    leg = np.maximum(np.hypot(q[..., 0], q[..., 1] - .006) - .080, np.maximum(z - TOP - .01, .10 - z)); return np.maximum(grow(leg, h, .04), .032 - z)
def outline(flat):
    def c2(a, b, ra, rb): a, b = arr(a), arr(b); t = np.clip(((flat - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); return np.linalg.norm(flat - a - t[..., None] * (b - a), axis=-1) - (ra + (rb - ra) * t)
    return grow(c2((0, .038), (.003, -.110), .0560, .0650), c2((.003, -.110), (.004, -.172), .0650, .0560), .02)
def under(p):
    q = foot(p); z = q[..., 2]; y = q[..., 1]; d = outline(q[..., :2]); rise = .012 * step(-.14, -.23, y) + .020 * step(-.175, -.225, y) * step(.030, .045, z); lugs = step(-.15, .35, np.cos(y / .0262 * 2 * math.pi)); d = d - .0035 * step(.020, .036, z) + .0060 * (1 - lugs) * step(.0215, .0185, z)
    return np.maximum(np.maximum(d, np.abs(z - .0255 - rise * .5) - (.0235 + rise * .5)), np.minimum((.5 - lugs) * .012, .0125 - z)) * .9
def creases(p): q = foot(p); z = q[:, 2]; t = np.arctan2(q[:, 1], q[:, 0]); a = 1 - np.abs(noise(np.stack([(z + .014 * np.sin(t)) / .030, np.cos(t) * .8, np.sin(t) * .8], -1))) * 2.; b = 1 - np.abs(noise(np.stack([q[:, 1] / .024, q[:, 0] * 8, z * 8], -1))) * 2.; return .0040 * a * np.exp(-((z - .140) / .045) ** 2) + .0024 * b * np.exp(-((q[:, 1] + .080) / .035) ** 2) * step(.06, .08, z) - .0014 * np.exp(-(tip(p) / .003) ** 2)
def tip(p): q = foot(p); return np.minimum(-.150 - q[..., 1] - q[..., 0] ** 2 * 5, .074 - q[..., 2])
def boot_weights(p, s_): q = foot(p); W = np.zeros((len(p), len(NAMES))); leg = step(.100, .175, q[:, 2] + .25 * np.maximum(q[:, 1], 0)); toe = step(-.100, -.150, q[:, 1]) * (1 - leg); W[:, INDEX[s_ + 'LowerLeg']] = leg; W[:, INDEX[s_ + 'Toes']] = toe; W[:, INDEX[s_ + 'Foot']] = np.maximum(1 - leg - toe, 0); return W
piece('boots'); lo, hi = B0 + arr((-.12, -.27, -.01)), B0 + arr((.13, .14, TOP + .03)); v, f, rest = solid(upper, lo, hi, .0050, (tip,), keep=lambda p: (p[:, 2] < TOP) & (p[:, 2] > .034), detail=creases); m = rest[f].mean(1); kind = np.where(tip(m) > 0, 1, 0); sv, sf, srest = solid(under, lo, B0 + arr((.13, .14, .09)), .0048)
for s_ in ('Left', 'Right'):
    k = side(s_); w, g = (v, f) if k > 0 else mirrored(v, f); W = boot_weights(rest, s_); groups(skinned('Boot', w, g, [bone, toecap], kind), W); hold = Skin.__new__(Skin); hold.v, hold.f, hold.W = w, g, W; hold.tree = BVHTree.FromPolygons(w.tolist(), g.tolist())
    w2, g2 = (sv, sf) if k > 0 else mirrored(sv, sf); o = skinned('Sole', w2, g2, lug); groups(o, boot_weights(srest, s_)); o.data.set_sharp_from_angle(angle=math.radians(38)); M = Matrix.Diagonal((k, 1, 1, 1)) @ Matrix.Translation(B0) @ SPLAY
    # A strap over the instep, from one side of the sole to the other.
    ray = [hold.tree.ray_cast(M @ V((math.cos(a) * .2, -.084 - .010 * math.sin(a), .050 + math.sin(a) * .2)), M.to_3x3() @ V((-math.cos(a), .08 * math.sin(a), -math.sin(a))), .3) for a in [math.pi * i / 40 for i in range(-3, 44)]]; ray = [r for r in ray if r[0]]; p, u = (smooth_path(arr([r[i] for r in ray]), False, 4) for i in (0, 1))
    hold.wear(sweep('Boot strap', [V(x) for x in p + u * .0018], round_rect(.026, .0040, .0015, 2), cord, up=[V(x) for x in u])); i = 9 if k > 0 else 9; a, n = V(p[i]), V(u[i]); hold.wear(block('Boot buckle', (.034, .007, .024), steel, place=frame(a + n * .0055, n), r=.0022))
