"""A plain, made-up face under a soft radio cap. It only has to hold up behind a dark visor."""
EYES = 1.668 + SOLE; H0 = arr((0, .004, EYES))  # The middle of the head, level with the eyes.
def face(p):
    q = p - H0; q = np.stack([np.abs(q[..., 0]), q[..., 1], q[..., 2]], -1); b = lambda c, r: ball(q, c, r); c = lambda a, d, ra, rb: capsule(q, a, d, ra, rb)
    h = grow(b((0, .022, .030), (.0755, .0965, .083)), b((0, -.026, -.040), (.0555, .058, .076)), .035); h = grow(h, c((.046, -.004, -.066), (.010, -.062, -.096), .019, .015), .035); h = grow(h, b((.042, -.045, -.024), (.018, .018, .014)), .030)
    h = grow(h, c((.042, -.062, .021), (.008, -.077, .017), .0085, .0085), .018); h = grow(h, b((0, -.077, -.101), (.019, .015, .014)), .022)
    h = -grow(-h, b((.0320, -.0900, .0010), (.0165, .0170, .0105)), .012)
    h = grow(h, np.minimum(c((0, -.079, .006), (0, -.1035, -.033), .0066, .0088), b((.0100, -.0935, -.0375), (.0085, .0110, .0072))), .010); h = np.maximum(h, -b((.0070, -.0990, -.0455), (.0040, .0062, .0042)))
    h = grow(h, b((0, -.073, -.071), (.026, .015, .018)), .018); lip = np.minimum(c((.019, -.0815, -.0705), (.004, -.0915, -.0665), .0035, .0050), c((.018, -.0815, -.0745), (0, -.0900, -.0795), .0035, .0064)); h = grow(h, lip, .004); h = np.maximum(h, -c((.024, -.0830, -.0722), (0, -.0985, -.0722), .0004, .0013))
    lid = np.linalg.norm(q - EYE_AT, axis=-1) - .01395; e = q - EYE_AT; slot = .0168 - np.hypot(e[..., 0], np.abs(e[..., 2] + .0009) + .0128); lid = np.maximum(np.maximum(lid, slot), -(np.linalg.norm(q - EYE_AT, axis=-1) - .0123)); h = grow(h, lid, .0035)
    return grow(h, c((0, .026, -.075), (0, .026, -.185), .057, .060), .025)
EYE_AT = arr((.0318, -.0660, .0005))
def cap(p): q = p - H0; q = np.stack([np.abs(q[..., 0]), q[..., 1], q[..., 2]], -1); h = grow(ball(q, (0, .022, .030), (.0815, .1025, .089)), ball(q, (.066, .010, -.012), (.022, .034, .040)), .022); return grow(h, capsule(q, (.050, .012, -.050), (.030, -.030, -.098), .024, .018), .03)
def opening(p): q = p - H0; return .5 * (1 - (np.abs(q[..., 0] / .0580) ** 2.5 + np.abs((q[..., 2] + .024) / .083) ** 2.5) ** .4) * .1 - np.maximum(q[..., 1] + .018, 0)
def brows(p): q = p - H0; x = np.abs(q[..., 0]); return np.minimum(.0027 - .05 * np.maximum(x - .036, 0) - np.abs(q[..., 2] - (.0200 + .0030 * np.sin((x - .012) * 75))), np.minimum(x - .0145, .0510 - x)) - np.maximum(q[..., 1] + .040, 0)
def lips(p): q = p - H0; x = np.abs(q[..., 0]); up = -.0628 - .0014 * np.exp(-(x / .004) ** 2) - x * x * 19; low = -.0852 + x * x * 26; return np.minimum(np.minimum(up - q[..., 2], q[..., 2] - low), -.055 - q[..., 1])

flesh = paint('skin', '#a87a62', .56, grain=.10, grain_size=1600, edge=0); b_ = shader(flesh, 'BSDF_PRINCIPLED'); b_.inputs['Subsurface Weight'].default_value = .12; b_.inputs['Subsurface Radius'].default_value = (.010, .0035, .0018); b_.inputs['Subsurface Scale'].default_value = 1.
lip = paint('lips', '#8f5a4c', .5, edge=0); hair = paint('hair', '#3a2a20', .7, grain=.8, grain_size=1800, edge=0); eyewhite = paint('eye white', '#d9d4cc', .12, coat=1., edge=0); iris = paint('iris', '#4a3423', .10, coat=1., edge=0); pupil = paint('pupil', '#050505', .06, coat=1., edge=0); knit = paint('cap cloth', '#23262b', .9, grain=.9, grain_size=1500, edge=0)
piece('head')
v, f, rest = solid(face, H0 + arr((-.095, -.125, -.165)), H0 + arr((.095, .135, .125)), .0019, (brows, lips), keep=lambda p: (opening(p) > -.012) | (p[:, 2] < H0[2] - .07)); m = v[f].mean(1)
rigid(skinned('Face', v, f, [flesh, hair, lip], np.where(brows(m) > 0, 1, np.where(lips(m) > 0, 2, 0))), 'Head')
for k in (-1, 1):
    c_ = V(H0 + EYE_AT * arr((k, 1, 1))); prof = [(.0123 * math.sin(a), .0123 * math.cos(a)) for a in [math.radians(x) for x in (0.01, 5, 10.5, 10.6, 18, 27, 27.1, 40, 60, 80, 100)]]; q = Matrix.Translation(c_) @ Matrix.Rotation(math.radians(90), 4, 'X')
    o = lathe('Eye', prof, [pupil, iris, eyewhite], 40, place=q); o.data.polygons.foreach_set('material_index', [0 if i // 40 < 2 else 1 if i // 40 < 5 else 2 for i in range(len(o.data.polygons))]); rigid(o, 'Head')
v, f, rest = solid(cap, H0 + arr((-.11, -.13, -.14)), H0 + arr((.11, .14, .135)), .0036, (opening,), keep=lambda p: (opening(p) < 0) & (p[:, 2] > H0[2] - .125 + .3 * p[:, 1]), fine=False); o = skinned('Radio cap', v, f, knit); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .003; t.offset = -1; rigid(o, 'Head')
a_, b_ = borders(f, np.zeros(len(f))); cords('Cap edge', v, normals(v, f), b_, circle(.0028, 8), black, lambda o: rigid(o, 'Head'))
rigid(sweep('Microphone', curve([V(H0) + V((.066, -.028, -.050)), V(H0) + V((.056, -.078, -.074)), V(H0) + V((.030, -.108, -.082))], 8), circle(.0019, 8), black), 'Head'); rigid(rod('Microphone tip', V(H0) + V((.034, -.105, -.081)), V(H0) + V((.018, -.113, -.082)), .0050, black, 14), 'Head')
