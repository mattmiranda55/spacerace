"""The helmet: one round shell, a wide smoked visor that swings up on two side hinges, and a hard ring that locks to the suit."""
shell = paint('helmet shell', '#e6e3db', .20, coat=.7, edge=0); trimc = paint('helmet trim', '#2b2e33', .34, coat=.3, edge=0); lining = paint('helmet lining', '#55585d', .9, edge=0); stripe = paint('helmet stripe', '#cf5a28', .22, coat=.7, edge=0)
smoke = bpy.data.materials.get(KIND + 'visor') or bpy.data.materials.new(KIND + 'visor'); smoke.use_nodes = True; t = smoke.node_tree; t.nodes.clear(); n_, l_ = t.nodes, t.links
clear, shine, blend, edge_, out_ = (n_.new('ShaderNode' + k) for k in ('BsdfTransparent', 'BsdfGlossy', 'MixShader', 'Fresnel', 'OutputMaterial')); clear.inputs[0].default_value = linear('#d6d1c8'); shine.inputs[0].default_value = linear('#f5dcbc'); shine.inputs['Roughness'].default_value = .03; edge_.inputs['IOR'].default_value = 1.62
l_.new(edge_.outputs[0], blend.inputs[0]); l_.new(clear.outputs[0], blend.inputs[1]); l_.new(shine.outputs[0], blend.inputs[2]); l_.new(blend.outputs[0], out_.inputs[0]); smoke.diffuse_color = linear('#3a3632')[:3] + (.6,)

HC = arr((0, -.006, 1.676 + SOLE)); HR = arr((.136, .159, .155)); RING = V((0, .004, 1.497 + SOLE)); TILT = Matrix.Rotation(math.radians(6), 4, 'X')
def dome(p): q = p - HC; return grow(ball(q, (0, 0, 0), HR), capsule(p, (0, .000, 1.530 + SOLE), (0, .002, 1.60 + SOLE), .108, .112), .05)
def around(p): q = (p - HC) / HR; return np.arctan2(q[..., 0], -q[..., 1]), np.arctan2(q[..., 2], np.hypot(q[..., 0], q[..., 1]))
def window(p, grown=0.):
    """The opening for the face: wide, with soft corners, higher in the middle than at the hinges."""
    a, e = around(p); w, up, down = math.radians(74), .72 - .10 * (a / 1.3) ** 2, -.68 + .26 * (a / 1.3) ** 2; mid, half = (up + down) / 2, (up - down) / 2; k = (np.abs(a / w) ** 3.4 + np.abs((e - mid) / half) ** 3.0) ** (1 / 3.2); return (1 - k) * .085 + grown
def crown(p): a, e = around(p); q = p - HC; return np.minimum(.0085 - np.abs(np.abs(q[..., 0] - .0) - .0), np.where((q[..., 2] > 0) | (q[..., 1] > 0), 1, -1)) - np.where(e < -.35, 1, 0)
def nape(p): q = p - HC; return .5 * (1 - (np.abs(q[..., 0] / .088) ** 3 + np.abs((q[..., 2] + .066) / .036) ** 3) ** (1 / 3)) * .07 - np.maximum(.06 - q[..., 1], 0)
def bottom(p): return p[..., 2] - (1.527 + SOLE) - .10 * p[..., 1]
piece('helmet'); on_head = lambda o: rigid(o, 'Head')
low, high = HC - arr((.17, .19, .19)), HC + arr((.17, .19, .18))
dent = lambda p: -.0016 * np.exp(-(nape(p) / .0025) ** 2)
v, f, rest = solid(dome, low, high, .0050, (window, crown, nape, bottom), keep=lambda p: (window(p) < 0) & (bottom(p) > 0), detail=dent); m = v[f].mean(1)
kind = np.where(nape(m) > 0, 2, np.where(crown(m) > 0, 1, 0)); o = skinned('Helmet', v, f, [shell, stripe, trimc, lining, lining, lining], kind); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .009; t.offset = -1; t.material_offset = 3; t.material_offset_rim = 3; on_head(o)
_, rim = borders(f, kind); N = normals(v, f); rims = chains(rim); face_rim = max(rims, key=lambda c: v[c[0]][:, 2].max()); pairs_ = lambda c: [(a, b) for a, b in zip(c[0], c[0][1:] + c[0][:1])]
cords('Face seal', v, N, pairs_(face_rim), round_rect(.009, .0052, .0024, 3), black, on_head, .0004)
seam_, _ = borders(f, (kind == 2) * 1); cords('Nape edge', v, N, seam_, circle(.0016, 8), black, on_head)
base = min(rims, key=lambda c: v[c[0]][:, 2].min()); cords('Helmet foot', v, N, pairs_(base), round_rect(.014, .010, .003, 3), trimc, on_head, .0008)
# The visor lies on the outside of the shell.
v, f, rest = solid(dome, low, high, .0050, (lambda p: window(p, .011),), keep=lambda p: window(p, .011) > 0, detail=lambda p: np.full(len(p), .0052)); o = skinned('Visor', v, f, smoke); VISOR = o; on_head(o); _, rim = borders(f, np.zeros(len(f))); cords('Visor frame', v, normals(v, f), rim, round_rect(.0085, .0062, .0022, 3), trimc, on_head)
for k in (-1, 1):
    a = k * math.radians(80); x = V((HR[0] * math.sin(a) * 1.0, HC[1] - HR[1] * math.cos(a), HC[2] - .002)); hit = V(pull(arr(x)[None], dome, 6)[0]); n = V(slope(arr(hit)[None], dome)[0]); q = frame(hit, n) @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    on_head(lathe('Hinge', [(.0295, -.006), (.0295, .0075), (.0270, .0105), (.0190, .0115), (.0175, .0100), (.0005, .0100)], trimc, 48, place=q)); on_head(lathe('Hinge ring', [(.0178, .0098), (.0170, .0118), (.0135, .0118), (.0130, .0098)], stripe, 40, place=q)); on_head(lathe('Hinge bolt', [(.0080, .0098), (.0075, .0122), (.0005, .0122)], steel, 6, place=q, smooth=20))
# The neck ring stays on the suit.
q = Matrix.Translation(RING) @ TILT; on_neck = lambda o: rigid(o, 'Chest')
on_neck(lathe('Neck ring', [(.106, -.020), (.1165, -.020), (.1185, -.012), (.1215, -.009), (.1215, .008), (.1185, .011), (.110, .011)], steel, 128, place=q)); on_neck(lathe('Neck ring band', [(.1210, -.0045), (.1228, -.0035), (.1228, .0025), (.1210, .0035)], trimc, 128, place=q))
on_neck(lathe('Neck seal', [(.113, .010), (.113, .016), (.108, .021), (.112, .026), (.107, .031), (.100, .034)], black, 96, place=q))
for a in (-52, 52, 180):
    r_ = Matrix.Rotation(math.radians(a - 90), 4, 'Z'); on_neck(block('Neck latch', (.012, .034, .017), stripe if a == 180 else trimc, place=q @ r_, at=(.1235, 0, 0), r=.004))
