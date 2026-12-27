"""A light copy of the astronaut for the game: few triangles, with the folds, seams, patches and colors baked into one set of textures. Run after build.py. Saves an FBX with the poses, and textures, in game/Assets/Art/Astronaut/. In Unity, run "Space Race/Build astronauts" after."""
import os, re, time
GAME = ROOT + 'game/Assets/Art/Astronaut/'; os.makedirs(GAME, exist_ok=True); SIZE = globals().get('SIZE') or 2048
# What to thin out and to how many triangles a piece, what only leaves its picture, how sharp its texture is, and which bake it goes in. Neighbors go in different bakes, so nothing picks up the color of the piece next to it.
LAUNCH = [('suit', {'Suit': 7600}, 'Rib edge|Flank seam|Seat seam|Side seam|Yoke cord|Sleeve seam|Patch|Flag|Zip|Zip pull|Name patch|Word|Pocket|Pocket flap|Pocket tab|Port base|Port|Port cap', 1., 0), ('boots', {'Boot': 1000}, 'Boot strap|Boot edge|Boot buckle|Boot buckle pin|Pull loop', 1., 1), ('soles', {'Sole': 260}, '', .8, 0), ('gloves', {'Glove': 1500}, 'Glove seam', 1.2, 1), ('cuffs', {'Cuff': 150, 'Wrist ring': 190, 'Wrist latch': 36, 'Cuff band': 110}, '', 1., 2),
          ('helmet', {'Helmet': 1500}, 'Nape edge', 1.1, 0), ('rims', {'Face seal': 420, 'Helmet foot': 380, 'Neck ring': 380, 'Neck seal': 480, 'Neck latch': 60}, 'Neck ring band', 1., 1), ('padding', {'Face padding': 420}, '', .6, 3), ('face', {'Face': 1500}, 'Brows', 2.6, 4), ('eyes', {'Eye': 110}, '', 2.6, 1), ('cap', {'Radio cap': 260}, 'Cap edge', .8, 2), ('microphone', {'Microphone': 180, 'Microphone tip': 52}, '', 1., 1), ('hinges', {'Visor frame': 560, 'Hinge': 110, 'Visor arm': 60}, 'Hinge ring|Hinge bolt', 1.1, 2)]
def stem(o): return o.name.split('.')[0]
def still(o):
    """The mesh as it is at rest, without the thickness that never shows."""
    off = [m for m in o.modifiers if m.type in ('ARMATURE', 'SOLIDIFY') and m.show_viewport]
    for m in off: m.show_viewport = False
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(g), preserve_all_data_layers=True, depsgraph=g)
    for m in off: m.show_viewport = True
    return me
def thin(o, count, hidden=None):
    me = still(o); n = bpy.data.objects.new('Light ' + o.name, me); INTO.objects.link(n)
    for g in o.vertex_groups: n.vertex_groups.new(name=g.name)
    bpy.ops.object.select_all(action='DESELECT'); n.select_set(True); bpy.context.view_layer.objects.active = n
    if hidden:
        v = verts(n); me.calc_loop_triangles(); mid = np.array([p.center[:] for p in me.polygons]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT'); me.polygons.foreach_set('select', hidden(mid)); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.delete(type='FACE'); bpy.ops.object.mode_set(mode='OBJECT')
    me.calc_loop_triangles(); have = len(me.loop_triangles)
    if have > count: d = n.modifiers.new('Thin', 'DECIMATE'); d.ratio = count / have; d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='Thin')
    n.data.polygons.foreach_set('use_smooth', [True] * len(n.data.polygons)); n.data.materials.clear(); return n
def merged(objects):
    """One still object out of many. Baking tests every object for every pixel, so this saves minutes."""
    made = []
    for o in objects: n = bpy.data.objects.new('Whole', still(o)); INTO.objects.link(n); made.append(n)
    bpy.ops.object.select_all(action='DESELECT')
    for n in made: n.select_set(True)
    bpy.context.view_layer.objects.active = made[0]
    if len(made) > 1: bpy.ops.object.join()
    return made[0]
def show_as(m, what):
    """Makes a material glow with one of its own settings, so it can be baked flat. Gives back how to undo it."""
    t = m.node_tree; b = shader(m, 'BSDF_PRINCIPLED'); out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); old = out.inputs[0].links[0].from_socket; glow = b.inputs['Emission Strength'].default_value > 0; e = t.nodes.new('ShaderNodeEmission'); extra = [e]
    if what == 'color':
        k = b.inputs['Emission Color' if glow else 'Base Color']
        if k.links: t.links.new(k.links[0].from_socket, e.inputs[0])
        else: e.inputs[0].default_value = k.default_value
    else: e.inputs[0].default_value = (b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value, float(glow), 1)
    t.links.new(e.outputs[0], out.inputs[0]); return lambda: (t.links.new(old, out.inputs[0]), [t.nodes.remove(n) for n in extra])
def picture(name, data, size):
    i = bpy.data.images.get(name)
    if i: bpy.data.images.remove(i)
    i = bpy.data.images.new(name, size, size, alpha=False, float_buffer=False, is_data=data); i.generated_color = (.5, .5, 1, 1) if 'normal' in name else (0, 0, 0, 1); return i
def save(a, path, color):
    """Saves pixels, and gives them back as a picture that Blender can use."""
    i = bpy.data.images.new('Out', a.shape[1], a.shape[0], alpha=True, is_data=True); i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(a.astype(np.float32).ravel()); i.filepath_raw = path; i.file_format = 'PNG'; i.save(); bpy.data.images.remove(i)
    i = bpy.data.images.load(path, check_existing=False); i.colorspace_settings.name = 'sRGB' if color else 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; return i
def pixels(i, size):
    """A picture's pixels at the finished size. The bakes are twice as large, so lines come out smooth."""
    n = i.size[0]; a = np.empty(n * n * 4, np.float32); i.pixels.foreach_get(a); a = a.reshape(n, n, 4); return a if n == size else (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
def pick(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
def joined(objects):
    pick(objects)
    if len(objects) > 1: bpy.ops.object.join()
    return objects[0]

def keep_poses(rig):
    """Makes a clip out of each pose, because Unity reads poses from animations."""
    made = []; rig.animation_data_create()
    for name, pose in POSES.items():
        a = bpy.data.actions.new(name.capitalize()); rig.animation_data.action = a; pose().show(rig)
        for p in rig.pose.bones:
            for frame in (1, 2): p.keyframe_insert('rotation_quaternion', frame=frame); p.keyframe_insert('location', frame=frame)
        made.append(a)
    return made
def lighten(title, rig, plan, clear, hidden={}, levels=((1, SIZE), (.36, SIZE // 2), (.14, SIZE // 4))):
    """Builds, bakes and saves the light model. clear is the visor, which stays see-through and keeps its own material. levels says how many triangles are left at each distance and how large the texture is. Gives the finished objects of each level."""
    t0 = time.time(); s = scene(); piece('light ' + title); rig.data.pose_position = 'REST'; kids = list(rig.children); before = {o: o.hide_render for o in s.collection.all_objects if o.type in ('MESH', 'CURVE', 'FONT')}; by = {}
    for o in kids: by.setdefault(stem(o), []).append(o)
    named = {n for _, low, extra, *_ in plan for n in [*low, *filter(None, extra.split('|'))]}; assert named | set(clear) == set(by), named ^ (set(by) - set(clear))
    turns = sorted({x[4] for x in plan}); full = {k: merged([o for _, low, extra, _, turn_ in plan if turn_ == k for n in [*low, *filter(None, extra.split('|'))] for o in by[n]]) for k in turns}; mats = {x for o in kids for x in o.data.materials if x}
    # The weave is finer than a pixel here and would only sparkle, so it stays out.
    grain = [(n, n.inputs['Strength'].default_value) for x in mats for n in x.node_tree.nodes if n.type == 'BUMP']; done, counts = [], []
    for level, (share, size) in enumerate(levels):
        parts = [(joined([thin(o, max(12, k * share), hidden.get(n)) for n, k in low.items() for o in by[n]]), sharp, turn_) for _, low, extra, sharp, turn_ in plan]; tag = f'{title}_LOD{level}'
        # One sheet of texture for all of it.
        for o, *_ in parts: [o.data.uv_layers.remove(u) for u in list(o.data.uv_layers)]; o.data.uv_layers.new(name='UV')
        pick([x[0] for x in parts]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0, area_weight=.5); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
        for o, sharp, _ in parts: u = np.empty(len(o.data.loops) * 2, np.float32); o.data.uv_layers[0].data.foreach_get('uv', u); o.data.uv_layers[0].data.foreach_set('uv', u * sharp)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=(8 if size > 1024 else 5) / size); bpy.ops.object.mode_set(mode='OBJECT')
        sheets = {k: picture(tag + ' ' + k, k != 'color', size if k == 'shade' else size * 2) for k in ('color', 'normal', 'surface', 'shade')}
        m = bpy.data.materials.get(tag) or bpy.data.materials.new(tag); m.use_nodes = True; nodes, links = m.node_tree.nodes, m.node_tree.links; nodes.clear(); tex = {k: nodes.new('ShaderNodeTexImage') for k in sheets}
        for k in sheets: tex[k].image = sheets[k]
        for o, *_ in parts: o.data.materials.append(m)
        lows = {k: joined([x[0] for x in parts if x[2] == k]) for k in turns}
        s.render.engine = 'CYCLES'; s.cycles.samples = 4; bake = s.render.bake; bake.use_selected_to_active = True; bake.cage_extrusion = globals().get('REACH') or .014; bake.max_ray_distance = .034; bake.margin = 8; bake.use_clear = False
        for n, _ in grain: n.inputs['Strength'].default_value = 0
        everyone = [o for o in s.collection.all_objects if o.type in ('MESH', 'CURVE', 'FONT')]
        for what in ('normal', 'color', 'surface'):
            undo = [show_as(x, what) for x in mats if shader_of(x)] if what != 'normal' else []; nodes.active = tex[what]
            for k in turns:
                for o in everyone: o.hide_render = o not in (full[k], lows[k])
                pick([lows[k], full[k]]); bpy.ops.object.bake(type='NORMAL' if what == 'normal' else 'EMIT')
            for u in undo: u()
        for n, k in grain: n.inputs['Strength'].default_value = k
        one = joined(list(lows.values())); one.name = tag
        for o in list(s.collection.all_objects): o.hide_render = o != one if o.type in ('MESH', 'CURVE', 'FONT') else o.hide_render
        pick([one]); s.cycles.samples = 32; bake.use_selected_to_active = False; bake.margin = 4; s.world.light_settings.distance = .12; nodes.active = tex['shade']; bpy.ops.object.bake(type='AO')
        # Packed the way Unity reads them: metal in red, shade in green, smoothness in alpha. Blue says what glows.
        a, b, c_, n = (pixels(sheets[k], size) for k in ('surface', 'shade', 'color', 'normal')); shade = .25 + .75 * b[..., 0]; c_[..., 3] = n[..., 3] = 1; d = n[..., :3] * 2 - 1; n[..., :3] = d / np.maximum(np.linalg.norm(d, axis=-1), 1e-6)[..., None] / 2 + .5
        final = {'color': save(c_, GAME + tag + ' color.png', True), 'normal': save(n, GAME + tag + ' normal.png', False), 'surface': save(np.stack([a[..., 0], shade, a[..., 2], 1 - a[..., 1]], -1), GAME + tag + ' surface.png', False)}
        for i in sheets.values(): bpy.data.images.remove(i)
        # The finished material, for pictures from Blender.
        nodes.remove(tex['shade']); bs, out, nm, sep, mul, inv = (nodes.new('ShaderNode' + x) for x in ('BsdfPrincipled', 'OutputMaterial', 'NormalMap', 'SeparateColor', 'Mix', 'Invert')); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = .6
        for k in final: tex[k].image = final[k]
        for x, y in ((tex['color'].outputs[0], mul.inputs[6]), (sep.outputs[1], mul.inputs[7]), (mul.outputs[2], bs.inputs['Base Color']), (tex['normal'].outputs[0], nm.inputs['Color']), (nm.outputs[0], bs.inputs['Normal']), (tex['surface'].outputs[0], sep.inputs[0]), (sep.outputs[0], bs.inputs['Metallic']), (sep.outputs[2], bs.inputs['Emission Strength']), (tex['color'].outputs[0], bs.inputs['Emission Color']), (tex['surface'].outputs[1], inv.inputs['Color']), (inv.outputs[0], bs.inputs['Roughness']), (bs.outputs[0], out.inputs[0])): links.new(x, y)
        glass = []
        for n_name, k in clear.items():
            for o in by[n_name]: g = thin(o, k * share); g.data.materials.append(o.data.materials[0]); g.name = f'{title} {n_name.lower()}_LOD{level}'; glass.append(g)
        for o in (one, *glass): tidy(o); x = o.modifiers.new('Skeleton', 'ARMATURE'); x.object = rig; o.parent = rig
        done.append((one, *glass)); counts.append(sum(len(p.vertices) - 2 for o in done[-1] for p in o.data.polygons)); print('level', level, round(time.time() - t0, 1), flush=True)
    for o in full.values(): bpy.data.objects.remove(o, do_unlink=True)
    for o, h in before.items(): o.hide_render = h
    rig.data.pose_position = 'POSE'; clips = keep_poses(rig); s.frame_start, s.frame_end = 1, 2
    pick([rig, *(o for level in done for o in level)]); bpy.ops.export_scene.fbx(filepath=GAME + title + '.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, use_tspace=True, use_armature_deform_only=False)
    rig.animation_data_clear(); [bpy.data.actions.remove(a) for a in clips]; print('LIGHT', title, 'triangles by level', counts, 'time', round(time.time() - t0, 1), flush=True); return done
def shader_of(m): return any(n.type == 'BSDF_PRINCIPLED' for n in m.node_tree.nodes)
def tidy(o):
    """Four bones a point at most, adding up to one."""
    names = [g.name for g in o.vertex_groups]; W = np.zeros((len(o.data.vertices), len(names)))
    for p in o.data.vertices:
        for g in p.groups: W[p.index, g.group] = g.weight
    top = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, top, 0, 1); assert (W.sum(1) > 0).all(), o.name; W /= W.sum(1)[:, None]
    for k, n in enumerate(names):
        g = o.vertex_groups[n]; g.remove(range(len(W)))
        for i in np.nonzero(W[:, k] > .002)[0]: g.add([int(i)], float(W[i, k]), 'REPLACE')
def only(level, rig, done):
    """Shows one level of detail, or the full model with None."""
    mine = {o for l in done for o in l}
    for o in rig.children: o.hide_render = o.hide_viewport = (o not in done[level]) if level is not None else o in mine
def under_others(p):
    """Cloth that the cuffs, the boots and the neck ring always cover."""
    s, r, _ = arm_at(p); return ((s > UPPER + FORE - .096) & (r < .09)) | (p[:, 2] < TOP - .060)
if globals().get('LIGHTEN', True): LIGHT = lighten('Launch suit', RIG, LAUNCH, {'Visor': 360}, {'Face': lambda p: opening(p) < -.006, 'Suit': under_others})
