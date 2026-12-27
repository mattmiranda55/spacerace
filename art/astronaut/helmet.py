"""The helmet: one round shell, a wide smoked visor that swings up on two side hinges, and a hard ring that locks to the suit."""
shell = paint('helmet shell', '#e6e3db', .20, coat=.7, edge=0); trimc = paint('helmet trim', '#2b2e33', .34, coat=.3, edge=0); lining = paint('helmet lining', '#55585d', .9, edge=0); stripe = paint('helmet stripe', '#cf5a28', .22, coat=.7, edge=0)
smoke = bpy.data.materials.get(KIND + 'visor') or bpy.data.materials.new(KIND + 'visor'); smoke.use_nodes = True; t = smoke.node_tree; t.nodes.clear(); n_, l_ = t.nodes, t.links
clear, shine, blend, edge_, out_ = (n_.new('ShaderNode' + k) for k in ('BsdfTransparent', 'BsdfGlossy', 'MixShader', 'Fresnel', 'OutputMaterial')); clear.inputs[0].default_value = linear('#d6d1c8'); shine.inputs[0].default_value = linear('#f5dcbc'); shine.inputs['Roughness'].default_value = .03; edge_.inputs['IOR'].default_value = 1.62
l_.new(edge_.outputs[0], blend.inputs[0]); l_.new(clear.outputs[0], blend.inputs[1]); l_.new(shine.outputs[0], blend.inputs[2]); l_.new(blend.outputs[0], out_.inputs[0]); smoke.diffuse_color = linear('#3a3632')[:3] + (.6,)

EYE = arr((0, .004, EYES)); HC = EYE + arr((0, .002, .010)); HR = arr((.1155, .1460, .1320)); NECK = .985; RING = V((0, .004, 1.503 + SOLE)); TILT = Matrix.Rotation(math.radians(6), 4, 'X') @ Matrix.Diagonal((NECK, NECK, 1, 1))
def dome(p):
    """The shell: a round crown that narrows to the jaw, about 2 cm off the head all round."""
    h = grow(ball(p, HC, HR), ball(p, EYE + arr((0, -.030, -.078)), (.0940, .1130, .0780)), .045); h = grow(h, ball(p, EYE + arr((0, .030, -.070)), (.0950, .1120, .0800)), .045); return grow(h, capsule(p, (0, .004, 1.530 + SOLE), (0, .004, 1.58 + SOLE), .0985, .0985), .030)
def around(p): q = p - EYE; return np.arctan2(q[..., 0], -q[..., 1]), np.arctan2(q[..., 2], np.hypot(q[..., 0], q[..., 1]))
def window(p, grown=0.):
    """The opening: from above the brows to below the chin, wrapping back to the temples and narrowing toward the hinges."""
    a, e = around(p); w = math.radians(55); t = np.minimum(np.abs(a) / w, 1.3); up, down = .560 - .16 * t**2, -.715 + .30 * t**2; mid, half = (up + down) / 2, (up - down) / 2; k = (np.abs(a / w) ** 2.9 + np.abs((e - mid) / half) ** 2.7) ** (1 / 2.8); return (1 - k) * .088 + grown
def crown(p): q = p - HC; return np.minimum(.0080 - np.abs(q[..., 0]), q[..., 2] + np.where(q[..., 1] > 0, .035, -.02))
def nape(p): q = p - HC; return .5 * (1 - (np.abs(q[..., 0] / .068) ** 3 + np.abs((q[..., 2] + .066) / .030) ** 3) ** (1 / 3)) * .06 - np.maximum(.06 - q[..., 1], 0)
def bottom(p): return p[..., 2] - (1.527 + SOLE) - .10 * p[..., 1]
piece('helmet'); on_head = lambda o: rigid(o, 'Head'); on_visor = lambda o: rigid(o, 'Visor')
low, high = HC - arr((.15, .18, .19)), HC + arr((.15, .18, .16))
v, f, rest = solid(dome, low, high, .0046, (window, crown, nape, bottom), keep=lambda p: (window(p) < 0) & (bottom(p) > 0)); m = v[f].mean(1)
kind = np.where(nape(m) > 0, 2, np.where(crown(m) > 0, 1, 0)); o = skinned('Helmet', v, f, [shell, stripe, trimc, lining, lining, lining], kind); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .007; t.offset = -1; t.material_offset = 3; t.material_offset_rim = 3; on_head(o)
_, rim = borders(f, kind); N = normals(v, f); rims = chains(rim); face_rim = max(rims, key=lambda c: v[c[0]][:, 2].max()); pairs_ = lambda c: [(a, b) for a, b in zip(c[0], c[0][1:] + c[0][:1])]
cords('Face seal', v, N, pairs_(face_rim), round_rect(.0085, .0050, .0022, 3), black, on_head, .0002); seam_, _ = borders(f, (kind == 2) * 1); cords('Nape edge', v, N, seam_, circle(.0016, 8), black, on_head)
base = min(rims, key=lambda c: v[c[0]][:, 2].min()); cords('Helmet foot', v, N, pairs_(base), round_rect(.010, .0060, .0025, 3), trimc, on_head, .0003)
# Padding that fills the space between the shell and the face.
cushion = paint('face padding', '#3b4047', .88, grain=.7, grain_size=1300, edge=0)
def padding(p):
    q = p - EYE; x, z = np.abs(q[..., 0]), q[..., 2] + .024; hole = (1 - (np.abs(x / (.0630 + .10 * np.minimum(z, 0) - .05 * np.maximum(z, 0) + .55 * np.maximum(-.070 - q[..., 1], 0))) ** 2.4 + np.abs(z / .0800) ** 2.6) ** .4) * .070
    h = -grow(-(dome(p) + .0085), -hole, .014); h = -grow(-h, -(q[..., 1] - .005), .010); return np.maximum(h, -(cap(p) - .0015))
v, f, rest = solid(padding, low, high, .0040, (bottom,), keep=lambda p: bottom(p) > .004, fine=False); on_head(skinned('Face padding', v, f, cushion))
# The visor lies on the outside of the shell and turns on two hinges.
VISOR_OFF = .0078; v, f, rest = solid(dome, low, high, .0046, (lambda p: window(p, .0095),), keep=lambda p: window(p, .0095) > 0, detail=lambda p: np.full(len(p), VISOR_OFF)); VISOR = skinned('Visor', v, f, smoke); on_visor(VISOR); _, rim = borders(f, np.zeros(len(f))); cords('Visor frame', v, normals(v, f), rim, round_rect(.0090, .0062, .0022, 3), trimc, on_visor)
edge_line = v[np.unique(rim)]; hub = arr(JOINTS['hinge'])
for k in (-1, 1):
    hit = pull((hub + arr((k * .115, 0, 0)))[None], dome, 6)[0]; n = V((k, 0, 0)); q = frame(V(hit), n) @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    on_visor(lathe('Hinge', [(.0215, -.008), (.0215, .0095), (.0195, .0120), (.0140, .0128), (.0130, .0116), (.0005, .0116)], trimc, 48, place=q)); on_visor(lathe('Hinge ring', [(.0132, .0114), (.0126, .0131), (.0098, .0131), (.0094, .0114)], stripe, 40, place=q)); on_visor(lathe('Hinge bolt', [(.0058, .0114), (.0054, .0134), (.0005, .0134)], steel, 6, place=q, smooth=20))
    # A flat arm from the hinge to the frame, lying along the shell.
    one = edge_line[(edge_line[:, 0] * k > 0)]; tip = one[np.argmin(np.abs(one[:, 2] - (EYE[2] + .004)))]; way = np.linspace(0, 1, 14)[:, None] * (tip - hit) + hit; way = pull(way, dome, 5); u = slope(way, dome); on_visor(sweep('Visor arm', [V(a + b * .0088) for a, b in zip(way, u)], round_rect(.024, .0048, .002, 3), trimc, up=[V(b) for b in u]))
# The neck ring stays on the suit.
q = Matrix.Translation(RING) @ TILT; on_neck = lambda o: rigid(o, 'Chest')
on_neck(lathe('Neck ring', [(.110, -.010), (.1205, -.010), (.1235, -.007), (.1235, .006), (.1205, .009), (.108, .009)], steel, 128, place=q)); on_neck(lathe('Neck ring band', [(.1230, -.0035), (.1246, -.0025), (.1246, .0015), (.1230, .0025)], trimc, 128, place=q))
on_neck(lathe('Neck seal', [(.1160, .006), (.1165, .011), (.1125, .0155), (.1145, .020), (.1095, .0245), (.1110, .029), (.1040, .034), (.1010, .040)], black, 96, place=q))
for a in (-52, 52, 180):
    r_ = Matrix.Rotation(math.radians(a - 90), 4, 'Z'); on_neck(block('Neck latch', (.012, .034, .017), stripe if a == 180 else trimc, place=q @ r_, at=(.1245, 0, 0), r=.004))
