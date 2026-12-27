"""Boots to the middle of the calf, with a pale rubber sole, two straps and a loop to pull them on."""
leather = paint('boot', '#282b30', .50, grain=.35, grain_size=900, edge=0); toecap = paint('boot toe', '#1c1e21', .42, grain=.15, grain_size=900, edge=0); sole_ = paint('sole', '#a9a59b', .74, grain=.2, grain_size=700, edge=0)
FOOT = arr(JOINTS['ankle']); SPLAY = Matrix.Rotation(math.radians(4), 4, 'Z'); TURN = arr(SPLAY.to_3x3()); TOP = .345 + SOLE; B0 = arr((FOOT[0], FOOT[1], 0))
def foot(p): return (p - B0) @ TURN  # From the ankle's spot on the floor: x across, y back, z up.
def shaft(z):
    """The middle of the leg at a height, as foot() sees it."""
    k = step(.13, .24, z); x, y = leg_mid(z); w = np.stack([x - B0[0], y - B0[1], 0 * z], -1) @ TURN; return w[..., 0] * k, w[..., 1] * k
def upper(p):
    q = foot(p); z = q[..., 2]; mx, my = shaft(z); r = table(z, ((.08, .049), (.13, .050), (.18, .054), (.27, .064), (.36, .0705), (.40, .072))); leg = np.maximum(np.hypot((q[..., 0] - mx) / .95, q[..., 1] - my) - r, np.maximum(z - TOP - .01, .09 - z)) * .95
    h = grow(ball(q, (0, .028, .062), (.0385, .0480, .052)), capsule(q, (0, -.004, .108), (.002, -.100, .060), .046, .032), .05); h = grow(h, ball(q, (.003, -.118, .046), (.0500, .0660, .0370)), .035); h = grow(h, ball(q, (.004, -.155, .042), (.0440, .0450, .0310)), .03); return np.maximum(grow(leg, h, .045), .016 - z)
def under(p):
    q = foot(p); flat = np.stack([q[..., 0], q[..., 1]], -1); c2 = lambda a, b, ra, rb: (lambda t: np.linalg.norm(flat - arr(a) - t[..., None] * (arr(b) - arr(a)), axis=-1) - (ra + (rb - ra) * t))(np.clip(((flat - arr(a)) @ (arr(b) - arr(a))) / ((arr(b) - arr(a)) @ (arr(b) - arr(a))), 0, 1))
    d = np.minimum(grow(c2((0, .036), (.003, -.105), .0415, .0520), c2((.003, -.105), (.004, -.158), .0520, .0440), .02), 9); z = q[..., 2]; lift = .010 * step(-.13, -.21, q[..., 1]); h = np.maximum(d + .002 * step(.030, .012, z) + .0016 * step(.2, .7, np.cos(q[..., 1] / .0125 * 2 * math.pi)) * step(.021, .017, z), np.abs(z - .0155 - lift) - .0135); arch = np.minimum(np.minimum(q[..., 1] + .052, .000 - q[..., 1]), .0085 - z); return np.maximum(h, arch)
def toes(p): q = foot(p); return np.minimum(-.112 - q[..., 1] - q[..., 0] ** 2 * 6, .075 - q[..., 2])
def heel(p): q = foot(p); return np.minimum(q[..., 1] - .040 + .25 * (q[..., 2] - .05), .112 - q[..., 2])
def creases(p):
    q = foot(p); z = q[:, 2]; t = np.arctan2(q[:, 1], q[:, 0]); a = 1 - np.abs(noise(np.stack([(z + .012 * np.sin(t)) / .024, np.cos(t) * .8, np.sin(t) * .8], -1))) * 2.2; b = 1 - np.abs(noise(np.stack([q[:, 1] / .017, q[:, 0] * 9, z * 9], -1))) * 2.2
    return .0034 * a * np.exp(-((z - .140) / .045) ** 2) + .0012 * a * step(.15, .2, z) + .0018 * b * np.exp(-((q[:, 1] + .085) / .022) ** 2) * step(.055, .07, z) - .0012 * np.exp(-(toes(p) / .002) ** 2) - .0012 * np.exp(-(heel(p) / .002) ** 2)
def boot_weights(p, s_):
    q = foot(p); W = np.zeros((len(p), len(NAMES))); leg = step(.085, .150, q[:, 2] + .25 * np.maximum(q[:, 1], 0)); toe = step(-.100, -.140, q[:, 1]) * (1 - leg); W[:, INDEX[s_ + 'LowerLeg']] = leg; W[:, INDEX[s_ + 'Toes']] = toe; W[:, INDEX[s_ + 'Foot']] = np.maximum(1 - leg - toe, 0); return W
piece('boots'); lo, hi = B0 + arr((-.10, -.24, -.01)), B0 + arr((.11, .11, TOP + .03))
v, f, rest = solid(upper, lo, hi, .0044, (toes, heel), keep=lambda p: (p[:, 2] < TOP - .10 * (p[:, 1] - FOOT[1])) & (p[:, 2] > .0175), detail=creases); m = rest[f].mean(1); kind = np.where((toes(m) > 0) | (heel(m) > 0), 1, 0); _, rim = borders(f, kind); rim = [e for e in rim if v[e[0]][2] > .2]
sv, sf, srest = solid(under, lo, B0 + arr((.11, .11, .05)), .0044)
for s_ in ('Left', 'Right'):
    k = side(s_); w, g = (v, f) if k > 0 else mirrored(v, f); W = boot_weights(rest, s_); o = skinned('Boot', w, g, [leather, toecap], kind); groups(o, W); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .003; t.offset = -1
    hold = Skin.__new__(Skin); hold.v, hold.f, hold.W = w, g, W; hold.tree = BVHTree.FromPolygons(w.tolist(), g.tolist()); cords('Boot edge', w, normals(w, g), rim, circle(.0040, 8), cord, hold.wear, .0005)
    w2, g2 = (sv, sf) if k > 0 else mirrored(sv, sf); o = skinned('Sole', w2, g2, sole_); groups(o, boot_weights(srest, s_)); o.data.set_sharp_from_angle(angle=math.radians(40))
    M = Matrix.Diagonal((k, 1, 1, 1)) @ Matrix.Translation(B0) @ SPLAY
    def loop(z, tilt, name, m, wide=.024, off=.0035):
        """A strap round the boot at a height, leaning forward by tilt."""
        ray = []
        for a in [2 * math.pi * i / 72 for i in range(72)]:
            d = M.to_3x3() @ V((math.cos(a), math.sin(a), -tilt * math.sin(a) * -1)); c_ = M @ V((*(float(x) for x in shaft(arr(z))), z)); h = hold.tree.ray_cast(c_ + d * .16, -d, .16); ray.append((h[0], h[1]))
        p = smooth_path(arr([r[0] for r in ray]), True, 4); u = smooth_path(arr([r[1] for r in ray]), True, 4); hold.wear(sweep(name, [V(x) for x in p + u * off * .5], round_rect(wide, off, .0014, 2), m, up=[V(x) for x in u], closed=True)); return ray
    for z, tilt in ((.300, .0), (.165, .10)):
        ray = loop(z, tilt, 'Boot strap', ribs); a, n = ray[0 if k > 0 else 0]; hold.wear(block('Boot buckle', (.030, .007, .030), steel, place=frame(a + n * .004, n), r=.0022)); hold.wear(block('Boot buckle pin', (.018, .006, .007), cord, place=frame(a + n * .0078, n), r=.002))
    mx, my = shaft(arr(TOP)); top = M @ V((float(mx), float(my) + .066, TOP - .035)); hold.wear(sweep('Pull loop', curve([top + V((0, .001, -.030)), top + V((0, .010, .010)), top + V((0, .010, .038)), top + V((0, -.002, .040)), top + V((0, -.004, .010))], 6), round_rect(.0025, .017, .001, 2), cord, up=(1, 0, 0)))
