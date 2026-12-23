"""Photographs the sky from just under the horizon up, with and without clouds, and works out how much light it throws on each side of a thing."""
hidden = [o for o in s.collection.all_objects if o.type == 'MESH']; cam = bpy.data.objects.new('Panorama', bpy.data.cameras.new('Panorama'))
cam.data.type = 'PANO'; cam.data.panorama_type = 'EQUIRECTANGULAR'; cam.data.clip_end = 100000; cam.location = (0, 0, 10); cam.rotation_euler = (math.pi / 2, 0, 0); s.collection.objects.link(cam)
old = s.camera; s.camera = cam; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = False; r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = 0, 1, .48, 1
r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '16'; r.image_settings.exr_codec = 'DWAA'
def shot(name, wide, clouds):
    for o in hidden: o.hide_render = not (clouds and 'cloud' in o.name)
    r.resolution_x, r.resolution_y = wide, wide // 2; r.filepath = SITE + name; bpy.ops.render.render(write_still=True, scene=s.name)
shot('Sky.exr', 8192, True); shot('Clear sky.exr', 1024, False)
s.camera = old; bpy.data.objects.remove(cam); r.engine = 'BLENDER_EEVEE'; r.resolution_x, r.resolution_y = 1600, 1000; r.use_border = False; r.image_settings.file_format = 'PNG'
for o in hidden: o.hide_render = False

im = bpy.data.images.load(SITE + 'Sky.exr'); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); a = a.reshape(h, w, 4)[..., :3]
h2, w2 = 64, 128; a = a[:h // h2 * h2].reshape(h2, h // h2, w2, w // w2, 3).mean((1, 3)); up = (.48 + .52 * (np.arange(h2) + .5) / h2 - .5) * np.pi; a = a[up > 0]; up = up[up > 0]
def ways(up, n): turn = ((np.arange(n) + .5) / n - .5) * 2 * np.pi; return np.stack([np.cos(up)[:, None] * np.sin(turn), np.cos(up)[:, None] * np.cos(turn), np.repeat(np.sin(up)[:, None], n, 1)], -1)
seen, facing = ways(up, w2), ways(((np.arange(32) + .5) / 32 - .5) * np.pi, 64); solid = np.cos(up) * (up[1] - up[0]) * 2 * np.pi / w2
light = np.einsum('ijkl,kl,klc->ijc', np.maximum(np.einsum('ijc,klc->ijkl', facing, seen), 0), np.repeat(solid[:, None], w2, 1), a) / np.pi
save_floats('Sky light.exr', light); print('sky light facing up', light[-1].mean(0), 'sideways', light[16].mean(0))
