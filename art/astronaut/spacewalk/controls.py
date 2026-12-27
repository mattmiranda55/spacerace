"""The controls on the chest, the hoses to the pack, a checklist on the left arm, and patches."""
screen_ = paint('screen', '#79cdbb', .30, edge=0); ink = paint('screen ink', '#0c2621', .4, edge=0); face_ = paint('panel face', '#24272c', .50, edge=.001); hull = paint('panel shell', '#e2dfd7', .42, edge=.003)
piece('controls'); on_suit = lambda o: rigid(o, 'Chest'); flat = Matrix.Rotation(-math.pi / 2, 4, 'X')
q = stuck((0, -1, 1.222 + SOLE), (0, 0, 1.222 + SOLE)) @ Matrix.Rotation(math.radians(-7), 4, 'X'); put = lambda x, y, z: q @ Matrix.Translation((x, y, z)); out = .034; SEEN = -1  # The wearer's right is at -x.
if q.col[0].xyz.x < 0: SEEN = 1
def spot(x, z, y=out): return put(x * -SEEN, y, z)
on_suit(block('Panel', (.206, .064, .128), hull, place=put(0, .002, 0), r=.017)); on_suit(block('Panel face', (.180, .005, .102), face_, place=put(0, out, 0), r=.0022))
on_suit(block('Screen frame', (.082, .007, .058), trimc, place=spot(-.040, .016, out + .003), r=.003)); on_suit(block('Screen', (.072, .002, .048), screen_, place=spot(-.040, .016, out + .0068), r=.0008))
for z, w in ((.030, .048), (.020, .034), (.010, .054), (.000, .026)): on_suit(block('Screen line', (w, .001, .0034), ink, place=spot(-.040 - .030 + w / 2 - .001, z, out + .0082), r=.0002))
for x, z, r in ((.034, .024, .0150), (.070, .024, .0115)): on_suit(lathe('Knob', [(r + .003, .000), (r + .003, .004), (r, .006), (r - .001, .018), (r - .003, .020), (.0005, .020)], steel, 40, place=spot(x, z, out + .002) @ flat)); on_suit(block('Knob mark', (.0030, .002, r * .9), cord, place=spot(x, z + r * .42, out + .0225), r=.0006))
for i in range(3): on_suit(block('Switch well', (.0175, .004, .0260), trimc, place=spot(.026 + i * .0235, -.027, out + .003), r=.002)); on_suit(block('Switch', (.0105, .009, .0170), cord if i == 2 else hull, place=spot(.026 + i * .0235, -.0265, out + .007) @ Matrix.Rotation(math.radians(14 if i % 2 else -14), 4, 'X'), r=.002))
for i in range(4): on_suit(block('Button', (.0130, .006, .0090), hull, place=spot(-.0660 + i * .0175, -.031, out + .003), r=.0018))
on_suit(sweep('Pull handle', rounded([put(-.034, .012, -.058), put(-.034, .020, -.086), put(.034, .020, -.086), put(.034, .012, -.058)] if False else [(q @ V(p)) for p in ((-.036, .010, -.052), (-.036, .018, -.088), (.036, .018, -.088), (.036, .010, -.052))], .010, 6, False), circle(.0052, 12), cord, up=q.col[1].xyz))
# A hose on each side, from the panel round the ribs to the pack, lying on the jacket.
for k in (-1, 1):
    way = []
    for a in np.linspace(-62, 74, 24): z = 1.118 + .00024 * (a + 62) - .022 * math.sin(math.radians((a + 62) / 136 * 180)) + SOLE; d = V((k * math.cos(math.radians(a)), math.sin(math.radians(a)), 0)); h = BODY.ray_cast(V((0, 0, z)) + d * (.236 if abs(a) < 45 else .40), -d, .5); r_ = min((h[0] - V((0, 0, z))).length, .236) if h[0] else .22; way.append(V((0, 0, z)) + d * (r_ + .0115))
    p = smooth_path(arr([x[:] for x in way]), False, 8); first = q @ V((k * (1 if q.col[0].xyz.x > 0 else -1) * .092, .010, -.040)); SKIN.wear(sweep('Hose', curve([first, *[V(x) for x in p[1:]], V((k * .150, .215, 1.142 + SOLE))], 3), circle(.0105, 14), ribs))
    for i in range(1, len(p) - 1, 2): d = V(p[i + 1]) - V(p[i - 1]); SKIN.wear(lathe('Hose ring', [(.0100, -.0022), (.0124, -.0014), (.0124, .0014), (.0100, .0022)], black, 20, place=Matrix.Translation(V(p[i])) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4()))
# Steel rings at the hips, with a hook on the right one.
for k in (-1, 1):
    h = stuck((k * .120, -1, WAIST), (k * .120, 0, WAIST)); hips_ = lambda o: SKIN.wear(o); hips_(block('Ring tab', (.028, .008, .034), coal, place=h @ Matrix.Translation((0, .004, 0)), r=.003)); ring = [h @ V((.017 * math.cos(t), .012, -.026 + .019 * math.sin(t))) for t in np.linspace(0, 2 * math.pi, 28)[:-1]]; hips_(sweep('Tether ring', ring, circle(.0030, 10), steel, up=h.col[1].xyz, closed=True))
    if k < 0: hook = [h @ V(p) for p in ((-.013, .016, -.045), (.013, .016, -.045), (.015, .016, -.112), (-.015, .016, -.112))]; hips_(sweep('Hook', rounded(hook, .012, 6), circle(.0042, 12), cord, up=h.col[1].xyz, closed=True)); hips_(block('Hook gate', (.0075, .0095, .034), steel, place=h @ Matrix.Translation((.0145, .016, -.078)), r=.002))
# A checklist strapped to the left forearm.
c_ = JOINTS['shoulder'] + ARM * .420; h = stuck(c_ + V((.12, -.40, .16)), c_, -ARM); fore = lambda o: rigid(o, 'LeftLowerArm'); fore(block('Checklist', (.074, .016, .058), hull, place=h @ Matrix.Translation((0, .006, 0)), r=.003)); fore(block('Checklist page', (.066, .003, .050), thread, place=h @ Matrix.Translation((0, .0145, 0)), r=.0008))
for i in range(4): w = (.050, .038, .046, .028)[i]; fore(block('Checklist line', (w, .0008, .0024), ink, place=h @ Matrix.Translation((.026 - w / 2, .0163, .014 - i * .0095)), r=.0002))
# A name, patches and a pocket.
h = stuck((.108, -1, 1.338 + SOLE), (.108, 0, 1.338 + SOLE)); patch_on(h, round_rect(.082, .024, .004), coal, .0016, 'Name patch'); write('CREW', h, .017, thread, .0024)
for k in (-1, 1): c_ = flip(JOINTS['shoulder'] + ARM * .115, k); (moon_patch if k < 0 else flag)(stuck(c_ + V((k * .4, -.12, .30)), c_, flip(-ARM, k)))
h = stuck((.70, -.55, .730 + SOLE), (.110, -.02, .730 + SOLE)); patch_on(h, round_rect(.104, .130, .014), bone, .0080, 'Pocket'); patch_on(h @ Matrix.Translation((0, 0, .046)), round_rect(.110, .046, .012), stone, .0125, 'Pocket flap'); patch_on(h @ Matrix.Translation((0, 0, .031)), round_rect(.028, .009, .003), cord, .0142, 'Pocket tab')
