"""A made-up, friendly face in a stylized look, under a soft radio cap. Simple shapes on purpose: a face that is nearly real looks creepy."""
EYES = 1.668 + SOLE; H0 = arr((0, .004, EYES))  # The middle of the head, level with the eyes.
EYE_AT = arr((.0305, -.0600, -.0010)); EYE_R = .0172; LID = .0024
def half(p): q = p - H0; return np.stack([np.abs(q[..., 0]), q[..., 1], q[..., 2]], -1)
def skull(q):
    """The head and neck without features. The cap grows from this too, so it always lies on the head."""
    h = grow(ball(q, (0, .022, .030), (.0755, .0965, .083)), ball(q, (0, -.022, -.034), (.0590, .0580, .0660)), .035)
    h = grow(h, ball(q, (.0330, -.0400, -.0400), (.0260, .0260, .0260)), .030)  # Cheeks.
    h = grow(h, capsule(q, (.0400, .000, -.058), (.0100, -.0560, -.0860), .0180, .0160), .030); h = grow(h, ball(q, (0, -.0660, -.0880), (.0180, .0150, .0140)), .024)
    h = grow(h, capsule(q, (0, -.0695, .0205), (.0420, -.0560, .0225), .0070, .0065), .026)  # Brow bone.
    return grow(h, capsule(q, (0, .026, -.075), (0, .026, -.185), .057, .060), .025)
def almond(p):
    """How far inside the opening between the lids, seen from the front. Its outer corner sits a little higher."""
    q = half(p) - EYE_AT; s = q[..., 0]; z = q[..., 2] - .07 * s; t = np.abs(s / .0158); top = .0076 * (1 - np.minimum(t, 1.2) ** 2.3); low = -.0066 * (1 - np.minimum(t, 1.2) ** 2.1); return np.minimum(top - z, z - low) * .85, z - top, s
def smile(x): return -.0635 + 9. * x**2  # The line between the lips, by distance from the middle.
def front(q): return step(-.030, -.055, q[..., 1])
def face(p):
    q = half(p); x, z = q[..., 0], q[..., 2]; h = skull(q)
    h = -grow(-h, ball(q, (.0310, -.0900, -.0010), (.0190, .0150, .0125)), .016)  # Eye sockets.
    h = grow(h, capsule(q, (0, -.0720, .0040), (0, -.0890, -.0270), .0052, .0074), .016); h = grow(h, ball(q, (0, -.0905, -.0290), (.0080, .0084, .0072)), .009); h = grow(h, ball(q, (.0088, -.0830, -.0320), (.0060, .0080, .0056)), .009)  # Nose.
    h = grow(h, ball(q, (0, -.0650, -.0640), (.0260, .0170, .0190)), .022)
    d = z - smile(x); f = front(q); lips_ = .0024 * np.exp(-((d - .0040) / .0030) ** 2) * np.maximum(1 - (x / .0200) ** 2, 0) + .0034 * np.exp(-((d + .0052) / .0040) ** 2) * np.maximum(1 - (x / .0165) ** 2, 0)
    crease = .0021 * np.exp(-(d / .0014) ** 2) * step(.0240, .0170, x) + .0007 * np.exp(-((x - .0225)**2 + d**2) / .0036**2); h = h + f * (crease - lips_)
    lid = np.linalg.norm(q - EYE_AT, axis=-1) - (EYE_R + LID); h = grow(h, lid, .0045); return np.maximum(h, np.minimum(almond(p)[0], EYE_AT[1] + .004 - q[..., 1]))
def cap(p): q = half(p); h = grow(skull(q) - .0045, ball(q, (.0660, .012, -.014), (.0215, .034, .038)), .020); return grow(h, capsule(q, (0, .028, -.040), (0, .028, -.130), .0610, .0650), .030)
def opening(p): q = p - H0; return .5 * (1 - (np.abs(q[..., 0] / .0600) ** 2.5 + np.abs((q[..., 2] + .020) / .0790) ** 2.5) ** .4) * .1 - np.maximum(q[..., 1] + .018, 0)
def lashes(p): a, over, s = almond(p); return np.minimum(np.minimum(over + .0010, .0002 + .0014 * step(-.016, .010, s) - over), .0166 - np.abs(s)) - np.maximum((p - H0)[..., 1] + .045, 0)
def lips(p): q = half(p); x = q[..., 0]; d = q[..., 2] - smile(x); w = np.maximum(1 - (x / .0205) ** 2, 0); up = .0068 * w ** .7 - .0010 * np.exp(-(x / .0035) ** 2); low = -.0092 * np.maximum(1 - (x / .0190) ** 2, 0) ** .7; return np.minimum(up - d, d - low) - np.maximum(q[..., 1] + .050, 0)
def brow(p):
    """Two soft brows that sit on the skin: thick by the nose, thin at the temple."""
    q = half(p); x, z = q[..., 0], q[..., 2]; t = np.clip((x - .0140) / .0340, 0, 1); mid = .0252 + .0046 * np.sin(t * 2.8) - .0042 * t; side = np.hypot(np.maximum(np.abs(x - .0310) - .0170, 0), z - mid) - (.0040 - .0024 * t**1.5); return -grow(-(face(p) - .0020), -np.maximum(side, q[..., 1] + .02), .0022)

flesh = paint('skin', '#b5805f', .50, grain=.06, grain_size=1600, edge=0); b_ = shader(flesh, 'BSDF_PRINCIPLED'); b_.inputs['Subsurface Weight'].default_value = .18; b_.inputs['Subsurface Radius'].default_value = (.010, .0035, .0018); b_.inputs['Subsurface Scale'].default_value = 1.
# A flush on the cheeks, nose and ears, kept per point as 'Warm'.
n_ = flesh.node_tree.nodes; w_ = n_.new('ShaderNodeAttribute'); w_.attribute_name = 'Warm'; x_ = n_.new('ShaderNodeMix'); x_.data_type = 'RGBA'; x_.inputs[6].default_value = linear('#b5805f'); x_.inputs[7].default_value = linear('#b3624a'); flesh.node_tree.links.new(w_.outputs['Fac'], x_.inputs[0]); flesh.node_tree.links.new(x_.outputs[2], b_.inputs['Base Color'])
lip = paint('lips', '#a0604f', .42, edge=0); hair = paint('hair', '#2c1f18', .75, grain=.5, grain_size=1800, edge=0); eyewhite = paint('eye white', '#e9e5de', .15, coat=1., edge=0); iris = paint('iris', '#5a3a20', .15, coat=1., edge=0); ring_ = paint('iris edge', '#24160c', .15, coat=1., edge=0); pupil = paint('pupil', '#050505', .06, coat=1., edge=0); lash = paint('lashes', '#17110e', .7, edge=0); knit = paint('cap cloth', '#23262b', .9, grain=.9, grain_size=1500, edge=0)
piece('head'); on_skull = lambda o: rigid(o, 'Head')
v, f, rest = solid(face, H0 + arr((-.095, -.125, -.165)), H0 + arr((.095, .135, .125)), .0014, (lips, lashes), keep=lambda p: (opening(p) > -.012) | (p[:, 2] < H0[2] - .07)); m = v[f].mean(1)
o = skinned('Face', v, f, [flesh, lip, lash], np.where(lashes(m) > 0, 2, np.where(lips(m) > 0, 1, 0))); q = half(v); warm = .60 * np.exp(-(((q - arr((.040, -.062, -.034))) / arr((.020, .04, .016))) ** 2).sum(-1)) + .35 * np.exp(-(((q - arr((0, -.095, -.029))) / arr((.013, .02, .011))) ** 2).sum(-1)); o.data.attributes.new('Warm', 'FLOAT', 'POINT').data.foreach_set('value', np.clip(warm, 0, 1).astype(np.float32)); on_skull(o)
v, f, rest = solid(brow, H0 + arr((-.06, -.095, .008)), H0 + arr((.06, -.02, .042)), .0013); on_skull(skinned('Brows', v, f, hair))
for k in (-1, 1):
    steps_ = (.01, 7, 14.5, 14.6, 22, 29, 29.1, 32.5, 32.6, 45, 60, 80, 100); prof = [(EYE_R * math.sin(math.radians(a)), EYE_R * math.cos(math.radians(a))) for a in steps_]; q = Matrix.Translation(V(H0 + EYE_AT * arr((k, 1, 1)))) @ Matrix.Rotation(math.radians(2.5 * k), 4, 'Z') @ Matrix.Rotation(math.radians(90), 4, 'X')
    o = lathe('Eye', prof, [pupil, iris, ring_, eyewhite], 48, place=q); o.data.polygons.foreach_set('material_index', [(0, 0, 0, 1, 1, 1, 2, 2, 3, 3, 3, 3)[min(i // 48, 11)] for i in range(len(o.data.polygons))]); on_skull(o)
v, f, rest = solid(cap, H0 + arr((-.11, -.13, -.16)), H0 + arr((.11, .14, .135)), .0036, (opening, lambda p: (p[..., 2] - H0[2]) + .108 - .15 * (p[..., 1] - H0[1])), keep=lambda p: (opening(p) < 0) & (p[:, 2] - H0[2] > -.108 + .15 * (p[:, 1] - H0[1])), fine=False); o = skinned('Radio cap', v, f, knit); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .003; t.offset = -1; on_skull(o)
a_, b_ = borders(f, np.zeros(len(f))); cords('Cap edge', v, normals(v, f), b_, circle(.0026, 8), black, on_skull)
on_skull(sweep('Microphone', curve([V(H0) + V((.068, -.030, -.050)), V(H0) + V((.060, -.074, -.076)), V(H0) + V((.034, -.100, -.084))], 8), circle(.0019, 8), black)); on_skull(rod('Microphone tip', V(H0) + V((.038, -.098, -.083)), V(H0) + V((.023, -.106, -.084)), .0045, black, 14))
