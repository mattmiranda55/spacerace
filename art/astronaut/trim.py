"""Small things on the suit: an air port, a leg pocket, patches, a zip pull."""
font = bpy.data.fonts.load(sorted(__import__('glob').glob(ROOT + 'game/Assets/Menus/Fonts/Jost*.ttf'))[0], check_existing=True); thread = paint('patch thread', '#e9e4d8', .8, grain=.5, grain_size=1800, edge=0); navy = paint('patch blue', '#27405f', .85, grain=.6, grain_size=1800, edge=0)
piece('trim'); BODY = BVHTree.FromPolygons(verts(SUIT).tolist(), [tuple(p.vertices) for p in SUIT.data.polygons])
def stuck(eye, look, up=(0, 0, 1)):
    """A place on the suit, seen from eye toward look. Its y points off the cloth."""
    h = BODY.ray_cast(V(eye), (V(look) - V(eye)).normalized()); ring = [BODY.find_nearest(h[0] + V(d) * .012)[1] for d in ((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (0, -1, 0))]; return frame(h[0], sum(ring, V((0, 0, 0))), up)
def patch_on(place, outline, m, lift, name='Patch', wide=None):
    """A flat shape pressed onto the cloth."""
    import bmesh; b = bmesh.new(); vs = [b.verts.new((x, 0, z)) for x, z in outline]; b.faces.new(vs); bmesh.ops.triangulate(b, faces=b.faces[:])
    for _ in range(3): bmesh.ops.subdivide_edges(b, edges=[e for e in b.edges if e.calc_length() > .006], cuts=1); bmesh.ops.triangulate(b, faces=b.faces[:])
    out = place.col[1].xyz
    for x in b.verts: w = place @ x.co; h = BODY.ray_cast(w + out * .05, -out, .12); x.co = (h[0] if h[0] else w) + out * lift
    me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); me.materials.append(m); o = bpy.data.objects.new(name, me); INTO.objects.link(o); facing(o)
    if sum((p.normal for p in me.polygons), V((0, 0, 0))).dot(out) < 0: me.flip_normals()
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); t = o.modifiers.new('Thick', 'SOLIDIFY'); t.thickness = .0016; t.offset = -1; SKIN.wear(o); return o
def write(text, place, size, m, lift):
    c_ = bpy.data.curves.new('Word', 'FONT'); c_.body = text; c_.font = font; c_.size = size; c_.align_x = 'CENTER'; c_.align_y = 'CENTER'; c_.space_character = 1.15; o = bpy.data.objects.new('Word', c_); INTO.objects.link(o); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o, do_unlink=True); out = place.col[1].xyz
    for x in me.vertices: w = place @ V((-x.co.x, 0, x.co.y)); h = BODY.ray_cast(w + out * .05, -out, .12); x.co = (h[0] if h[0] else w) + out * lift
    me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new('Word', me); INTO.objects.link(o); SKIN.wear(o)
# Name on the chest, a round patch on the right arm, a flag on the left.
q = stuck((.082, -1, 1.300 + SOLE), (.082, 0, 1.300 + SOLE)); patch_on(q, round_rect(.082, .024, .004), coal, .0016, 'Name patch'); write('CREW', q, .017, thread, .0024)
for k in (-1, 1):
    c_ = flip(JOINTS['shoulder'] + ARM * .105, k); q = stuck(c_ + V((k * .4, -.10, .30)), c_, flip(-ARM, k))
    if k < 0: patch_on(q, circle(.0300, 40), cord, .0016); patch_on(q, circle(.0272, 40), navy, .0022); patch_on(q, circle(.0125, 32), thread, .0028); patch_on(q, [(x + .006, z + .004) for x, z in circle(.0115, 32)], navy, .0034)
    else:
        w, h = .062, .036; patch_on(q, round_rect(w + .004, h + .004, .002), thread, .0014, 'Flag')
        red, blue = paint('flag red', '#a8303c', .85, grain=.5, grain_size=1800, edge=0), navy
        for i in range(0, 13, 2): z = -h / 2 + h * (i + .5) / 13; patch_on(q, [(-w / 2, z - h / 26), (w / 2, z - h / 26), (w / 2, z + h / 26), (-w / 2, z + h / 26)], red, .0022, 'Flag')
        patch_on(q, [(a * w, b * h) for a, b in ((.1, .5 - 7 / 13), (.5, .5 - 7 / 13), (.5, .5), (.1, .5))], blue, .0027, 'Flag')
        for r in range(5):
            for i in range(6 - r % 2): x, z = w * (.1 + .4 * (2 * i + 1 + r % 2) / 12), h * (.5 - 7 / 13 * (r + .5) / 5); patch_on(q, [(x + a, z + b) for a, b in circle(.0011, 6)], thread, .0032, 'Flag')
# The air and power port on the right thigh.
q = stuck((-.60, -.50, .800 + SOLE), (-.090, -.02, .800 + SOLE)); leg_ = lambda o: rigid(o, 'RightUpperLeg'); r_ = q @ Matrix.Rotation(-math.pi / 2, 4, 'X'); patch_on(q, round_rect(.074, .098, .016), coal, .0022, 'Port base')
for z, r in ((.018, .0205), (-.026, .0130)): t = r_ @ Matrix.Translation((0, -z, 0)); leg_(lathe('Port', [(r + .004, -.004), (r + .004, .006), (r + .002, .008), (r, .008), (r - .002, .004), (.0005, .004)], steel, 40, place=t)); leg_(lathe('Port cap', [(r - .002, .003), (r - .003, .0085), (.0005, .0095)], cord if r > .015 else trimc, 32, place=t))
# A pocket on the left one.
q = stuck((.60, -.50, .775 + SOLE), (.090, -.02, .775 + SOLE)); patch_on(q, round_rect(.092, .125, .012), bone, .0060, 'Pocket'); patch_on(q @ Matrix.Translation((0, 0, .044)), round_rect(.096, .042, .010), stone, .0100, 'Pocket flap'); patch_on(q @ Matrix.Translation((0, 0, .030)), round_rect(.024, .008, .003), cord, .0116, 'Pocket tab')
a, b = ZIP; t = .93; x = a.lerp(b, t); q = stuck((x.x, -1, x.z), (x.x, 0, x.z)); o = block('Zip pull', (.010, .005, .034), cord, place=q @ Matrix.Rotation(math.atan2(a.x - b.x, a.z - b.z) * -1, 4, 'Y'), at=(0, .006, -.016), r=.002); SKIN.wear(o)
