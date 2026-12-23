"""Builds the launch site in Blender and saves it for Unity. In Blender: ROOT = '<repo>/'; exec(open(ROOT + 'art/outer-banks/export.py').read())"""
exec(open(ROOT + 'art/outer-banks/scene.py').read())
SITE = ROOT + 'game/Assets/LookTest/Site/'
window = bpy.context.window_manager.windows[0]; window.scene = s; bpy.context.view_layer.update()
marks = []
for name, at in (('Mark eye', s.camera.location), ('Mark look', Vector((-3.5, 0, 12.2))), ('Mark sun', Vector((math.sin(ro) * math.cos(el), math.cos(ro) * math.cos(el), math.sin(el))) * 1000)):
    e = bpy.data.objects.new(name, None); e.location = at; s.collection.objects.link(e); marks.append(e)
for o in s.collection.all_objects:
    plain = o.name.split('.')[0]; old = bpy.data.objects.get(plain)
    if old and old != o: old.name = plain + ' old'
    o.name = plain
bpy.ops.object.select_all(action='DESELECT')
for o in s.collection.all_objects:
    if (o.type == 'MESH' and 'cloud' not in o.name) or o in marks: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=SITE + 'OuterBanks.fbx', use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, colors_type='LINEAR')
used = {m.material.name for o in s.collection.all_objects for m in o.material_slots}; used |= {b for n in used if n in MADE for b in MADE[n].get('blend', ())}
json.dump([m for n, m in MADE.items() if n in used], open(SITE + 'materials.json', 'w'), indent=1)
for e in marks: bpy.data.objects.remove(e)
exec(open(ROOT + 'art/outer-banks/textures.py').read())

# The sky and clouds, from just under the horizon up.
hidden = [o for o in s.collection.all_objects if o.type == 'MESH' and 'cloud' not in o.name]
for o in hidden: o.hide_render = True
cam = bpy.data.objects.new('Panorama', bpy.data.cameras.new('Panorama')); cam.data.type = 'PANO'; cam.data.panorama_type = 'EQUIRECTANGULAR'; cam.data.clip_end = 100000; cam.location = (0, 0, 10); cam.rotation_euler = (math.pi / 2, 0, 0); s.collection.objects.link(cam)
old = s.camera; s.camera = cam; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = False
r.resolution_x, r.resolution_y = 8192, 4096; r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = 0, 1, .48, 1
r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '16'; r.image_settings.exr_codec = 'DWAA'; r.filepath = SITE + 'Sky.exr'; bpy.ops.render.render(write_still=True, scene=s.name)
s.camera = old; bpy.data.objects.remove(cam); r.engine = 'BLENDER_EEVEE'; r.resolution_x, r.resolution_y = 1600, 1000; r.use_border = False; r.image_settings.file_format = 'PNG'
for o in hidden: o.hide_render = False
print('exported')
