"""Builds the launch site and rocket parts in Blender and saves them for Unity. In Blender: ROOT = '<repo>/'; RENDER_SKY = True; exec(open(ROOT + 'art/outer-banks/export.py').read()). RENDER_SKY = False keeps the saved sky and takes 3 s instead of 50. PARTS_ONLY = True saves nothing but the rocket parts, the heavy lifter's pad and the list of materials."""
if 'PARTS_ONLY' not in globals(): PARTS_ONLY = False
exec(open(ROOT + 'art/outer-banks/scene.py').read())
import os
SITE = ROOT + 'game/Assets/Art/'; os.makedirs(SITE, exist_ok=True)
window = bpy.context.window_manager.windows[0]

def save_models(scene, name):
    window.scene = scene; bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
    for o in scene.collection.all_objects:
        if o.type != 'MESH' or 'cloud' in o.name: continue
        plain = o.name.split('.')[0]; old = bpy.data.objects.get(plain)
        if old and old != o: old.name = plain + ' old'
        o.name = plain; o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=SITE + name, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, colors_type='LINEAR')

old = bpy.data.scenes.get('Rocket parts')
if old:
    for o in list(old.collection.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.scenes.remove(old)
shelf = bpy.data.scenes.new('Rocket parts'); make_parts(shelf)
save_models(shelf, 'Rocket parts.fbx')
exec(open(ROOT + 'art/outer-banks/heavy_pad.py').read())
stand = bpy.data.scenes.new('Heavy pad'); make_heavy_pad(stand); save_models(stand, 'Heavy pad.fbx')
if not PARTS_ONLY: save_models(s, 'Outer Banks.fbx')
used = {m.material.name for o in [*s.collection.all_objects, *shelf.collection.all_objects, *stand.collection.all_objects] for m in o.material_slots}; used |= {b for n in used if n in MADE for b in MADE[n].get('blend', ())}
json.dump([m for n, m in MADE.items() if n in used], open(SITE + 'materials.json', 'w'), indent=1)
if not PARTS_ONLY: exec(open(ROOT + 'art/outer-banks/textures.py').read()); exec(open(ROOT + 'art/outer-banks/grass.py').read()); exec(open(ROOT + 'art/outer-banks/coast.py').read())
if RENDER_SKY and not PARTS_ONLY: exec(open(ROOT + 'art/outer-banks/sky.py').read())
print('exported', len(used), 'materials')
