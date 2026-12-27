"""Patches and words pressed onto a suit."""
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
def moon_patch(q): patch_on(q, circle(.0300, 40), cord, .0016); patch_on(q, circle(.0272, 40), navy, .0022); patch_on(q, circle(.0125, 32), thread, .0028); patch_on(q, [(x + .006, z + .004) for x, z in circle(.0115, 32)], navy, .0034)
def flag(q):
    w, h = .062, .036; patch_on(q, round_rect(w + .004, h + .004, .002), thread, .0014, 'Flag')
    red, blue = paint('flag red', '#a8303c', .85, grain=.5, grain_size=1800, edge=0), navy
    for i in range(0, 13, 2): z = -h / 2 + h * (i + .5) / 13; patch_on(q, [(-w / 2, z - h / 26), (w / 2, z - h / 26), (w / 2, z + h / 26), (-w / 2, z + h / 26)], red, .0022, 'Flag')
    patch_on(q, [(a * w, b * h) for a, b in ((.1, .5 - 7 / 13), (.5, .5 - 7 / 13), (.5, .5), (.1, .5))], blue, .0027, 'Flag')
    for r in range(5):
        for i in range(6 - r % 2): x, z = w * (.1 + .4 * (2 * i + 1 + r % 2) / 12), h * (.5 - 7 / 13 * (r + .5) / 5); patch_on(q, [(x + a, z + b) for a, b in circle(.0011, 6)], thread, .0032, 'Flag')
