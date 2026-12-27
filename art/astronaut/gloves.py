"""Gloves with ribbed knuckles, a pale guard on the back of the hand, and a hard cuff that locks to the sleeve."""
WRIST = arr(JOINTS['wrist']); AC, PD = arr(ACROSS), arr(DOWN_PALM); DIG = [(n, [arr(x) for x in p], r) for n, p, r in digits()]
grip_ = paint('glove grip', '#1d1f23', .62, grain=.9, grain_size=700, edge=0); glove = paint('glove', '#30343a', .74, grain=.5, grain_size=1300, edge=0)
def hand_at(p): q = p - WRIST; return q @ AX, q @ AC, q @ PD  # Along, toward the thumb, out of the palm.
def fingers(p): return np.stack([np.min([capsule(p, b[k], b[k + 1], r * (1.06 - .05 * k) + FAT, r * (1.01 - .05 * k) + FAT) for k in range(3)], 0) for _, b, r in DIG], -1)
def palm(p):
    s, a, d = hand_at(p); h = np.full(p.shape[:-1], 9.)
    for (n, b, r) in DIG[1:]: h = grow(h, capsule(p, WRIST + AX * .012 + AC * ((b[0] - WRIST) @ AC) * .62, b[0], .0165, .0135), .014)
    h = grow(h, capsule(p, WRIST + AX * .020 + AC * .014 + PD * .006, DIG[0][1][1], .0175, .0150), .018); h = grow(h, capsule(p, WRIST + AX * .020 - AC * .020 + PD * .006, WRIST + AX * .068 - AC * .024 + PD * .006, .0150, .0130), .016); return grow(h, capsule(p, WRIST - AX * .050, WRIST + AX * .006, .0335, .0300), .026) - FAT * 1.6
def hand(p): return grow(palm(p), fingers(p).min(-1), .009)
def guard(p): s, a, d = hand_at(p); return np.minimum((1 - (np.abs((s - .060) / .034) ** 3.2 + np.abs((a - .002) / .038) ** 3.2) ** (1 / 3.2)) * .034, -d - .006)
def grip(p): s, a, d = hand_at(p); return np.minimum(d - .004 - .0 * a, s - .012)
def knuckles(p):
    out = np.zeros(len(p)); w = fingers(p); i = w.argmin(1)
    for k, (n, b, r) in enumerate(DIG):
        for j in (1, 2): e = b[j + 1] - b[j - 1]; e = e / np.linalg.norm(e); s = (p - b[j]) @ e; out += np.where(i == k, .0011 * np.cos(np.clip(s / .0044, -2.5, 2.5) * math.pi) * np.exp(-(s / .010) ** 2) * (hand_at(p)[2] - (b[j] - WRIST) @ PD < .003), 0)
    g = guard(p); s = hand_at(p)[0]; return out + .0022 * step(0, .004, g) + .0014 * (1 - np.abs(noise(np.stack([s / .010, p[:, 1] / .05, p[:, 2] * 0], -1))) * 2) * np.exp(-((s - .004) / .016) ** 2)
def hand_weights(p, s_):
    """Each finger bends on its own; the palm holds them."""
    w = fingers(p); i = w.argmin(1); W = np.zeros((len(p), len(NAMES))); seg = lambda a, b: capsule(p, a, b, 0, 0)
    base = step(-.008, .008, w.min(1) - palm(p) + .001)  # 1 on the palm.
    for k, (n, b, r) in enumerate(DIG):
        on = i == k; e = [(b[j + 1] - b[j]) / np.linalg.norm(b[j + 1] - b[j]) for j in range(3)]; t0 = step(-.008, .010, (p - b[0]) @ e[0]); t1 = step(-.007, .007, (p - b[1]) @ ((e[0] + e[1]) / 2)); t2 = step(-.006, .006, (p - b[2]) @ ((e[1] + e[2]) / 2)); t0 = np.maximum(t0, t1); t1 = np.maximum(t1, t2)
        for j, x in enumerate((t0 * (1 - t1), t1 * (1 - t2), t2)): W[on, INDEX[s_ + n + PARTS[j]]] = (x * (1 - base))[on]
    s = hand_at(p)[0]; W[:, INDEX[s_ + 'LowerArm']] = 1 - step(-.026, .004, s); W[:, INDEX[s_ + 'Hand']] = 0; W[:, INDEX[s_ + 'Hand']] = np.maximum(1 - W.sum(1), 0); return W
def mirrored(v, f): return v * arr((-1, 1, 1)), f[:, ::-1]
piece('gloves')
pts_ = np.concatenate([b for _, b, _ in DIG] + [[WRIST - AX * .05]]); v, f, rest = solid(hand, pts_.min(0) - .045, pts_.max(0) + .045, .0030, (guard, grip), keep=lambda p: hand_at(p)[0] > -.045, detail=knuckles); m = rest[f].mean(1); kind = np.where(guard(m) > 0, 1, np.where(grip(m) > 0, 2, 0)); edges_, _ = borders(f, (kind == 1) * 1)
def launch_cuff(s_):
    k = side(s_); a = flip(JOINTS['wrist'], k); q = Matrix.Translation(a) @ flip(ARM, k).to_track_quat('Z', 'Y').to_matrix().to_4x4(); arm = lambda o: rigid(o, s_ + 'LowerArm')
    arm(lathe('Cuff', [(.0445, -.100), (.0490, -.099), (.0505, -.095), (.0500, -.060), (.0475, -.034), (.0440, -.033)], bone, 72, place=q)); arm(lathe('Cuff band', [(.0500, -.080), (.0522, -.079), (.0522, -.071), (.0500, -.070)], cord, 72, place=q))
    arm(lathe('Wrist ring', [(.0420, -.036), (.0485, -.036), (.0505, -.034), (.0505, -.022), (.0485, -.020), (.0400, -.019)], steel, 72, place=q)); arm(block('Wrist latch', (.016, .010, .012), trimc, place=q @ Matrix.Rotation(math.radians(200 if k > 0 else -20), 4, 'Z'), at=(.0505, 0, -.028), r=.003))
for s_ in ('Left', 'Right'):
    w, g = (v, f) if s_ == 'Left' else mirrored(v, f); W = hand_weights(rest, s_); o = skinned('Glove', w, g, [bone, coal, grip_] if FAT else [glove, bone, grip_], kind); groups(o, W); hold = Skin.__new__(Skin); hold.v, hold.f, hold.W = w, g, W; hold.tree = BVHTree.FromPolygons(w.tolist(), g.tolist())
    cords('Glove seam', w, normals(w, g), edges_, circle(.0011, 6), black, hold.wear, .0002, gap=.003); (cuff if FAT else launch_cuff)(s_)
