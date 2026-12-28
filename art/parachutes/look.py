"""The capsule under its parachutes at three moments, high over the sea, and shoot(), which renders one of VIEWS."""
import os
s_ = scene()

# The hatch over the parachutes is gone, and there's a bay behind it.
COVER = [(p.x, p.y) for p in rounded([(-.55, 1.84, 0), (.55, 1.84, 0), (.37, 2.66, 0), (-.37, 2.66, 0)], .08, 10)]
carve(skin_shape, [prism('Bay tool', COVER, -2.6, -.9, gray)]); INTO = bpy.data.collections['Cabin outside']
n = len(COVER); front = [(x, -math.sqrt(radius(z) ** 2 - x * x) + .012, z) for x, z in COVER]; back = [(x * .92, -1.05, 2.25 + (z - 2.25) * .92) for x, z in COVER]
thing('Bay', front + back, [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)] + [tuple(range(n, 2 * n))], paint('bay', '#34363a', .75, edge=0, wear=.4), smooth=30)
for x, z, w, h in ((-.20, 2.08, .42, .30), (.22, 2.06, .40, .28), (.0, 2.38, .46, .22)): block('Empty bag', (w, .16, h), paint('bag', '#8d8571', .9, edge=0, grain=.5, grain_size=50), place=Matrix.Translation((x, -1.16, z)), r=.06)
for o in list(bpy.data.collections['Cabin outside'].objects):  # The cover's own seam and rivets went with it.
    if o.name.startswith('Cover gap') or o.name.startswith('Rivet') and o.matrix_world.translation.z > 1.8: bpy.data.objects.remove(o, do_unlink=True)

# One capsule, shown three times.
whole = bpy.data.collections.new('Whole capsule')
for name in ('outside', 'docking', 'nose cap'): c = bpy.data.collections['Cabin ' + name]; whole.children.link(c); s_.collection.children.unlink(c)
for c in list(s_.collection.children): s_.collection.children.unlink(c)  # The cabin's inside isn't needed here.
CORNERS = [V(front[min(range(n), key=lambda k: math.dist(COVER[k], c))]) + V((0, -.03, 0)) for c in ((-.40, 2.60), (.40, 2.60))] + [out(90, 3.22).translation + V((0, .03, 0))]
def capsule(at, tilt, knot):
    """Hangs one from a knot over its nose, a little on its side, because its straps start on the hatch side."""
    m = Matrix.Translation(at) @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Translation((0, 0, -knot)); e = bpy.data.objects.new('Capsule', None); e.instance_type, e.instance_collection = 'COLLECTION', whole; e.matrix_world = m; s_.collection.objects.link(e)
    for c in CORNERS: band('Bridle', m @ c, V(at)); lathe('Strap end', [(.07, -.02), (.075, .02), (.05, .04), (.0005, .04)], link, 24, place=m @ frame(c, c - V((0, 0, c.z))) @ FLAT)
    ring_link(V(at), .13)

def cluster(name, spec, knot, riser, lean, turns, shape=None, full=1., seeds=(1, 2, 3)):
    for k, a in enumerate(turns):
        up = leaning((0, 0, 0), lean, a).to_3x3() @ V((0, 0, 1)); foot = V(knot) + up * riser; band('Riser', V(knot), foot, .07); ring_link(foot, .09); canopy(f'{name} {k}', spec, leaning(foot, lean, a), seeds[k], shape, full)

piece('mains'); KNOT = 8.4
capsule((0, 0, 0), -11, KNOT); cluster('Main', MAIN, (0, 0, 0), 7.5, 20.2, (90, 210, 330))
piece('drogues'); FAR = V((600, 0, 0))
capsule(FAR, -8, KNOT); cluster('Drogue', DROGUE, FAR, 9.0, 9.5, (20, 200))
piece('opening'); NEXT = V((1200, 0, 0))
capsule(NEXT, -10, KNOT); cluster('Reefed', MAIN, NEXT, 7.5, 8.2, (90, 210, 330), REEFED, .22)

# Late morning, a kilometer over the sea.
sea = paint('sea', '#123a4c', .16, edge=0); t = sea.node_tree; w = t.nodes.new('ShaderNodeTexNoise'); w.inputs['Scale'].default_value = .02; w.inputs['Detail'].default_value = 8; co = t.nodes.new('ShaderNodeTexCoord'); b = t.nodes.new('ShaderNodeBump'); b.inputs['Distance'].default_value = 6; b.inputs['Strength'].default_value = .5
t.links.new(co.outputs['Object'], w.inputs['Vector']); t.links.new(w.outputs[0], b.inputs['Height']); t.links.new(b.outputs[0], shader(sea, 'BSDF_PRINCIPLED').inputs['Normal'])
piece('sea'); thing('Sea', [(x * 2e5, y * 2e5, -900) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], sea, smooth=0)
day = bpy.data.worlds.new('Chute day'); day.use_nodes = True; t = day.node_tree; t.nodes.clear(); air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(38); air.sun_rotation = math.radians(40); air.altitude = 900
light = t.nodes.new('ShaderNodeBackground'); light.inputs['Strength'].default_value = .11; t.links.new(air.outputs[0], light.inputs[0]); t.links.new(light.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0]); s_.world = day
for o in list(s_.objects):
    if o.type == 'LIGHT': bpy.data.objects.remove(o, do_unlink=True)
d = bpy.data.lights.new('Chute sun', 'SUN'); d.energy, d.angle, d.color = 4.4, .009, linear('#fff1dd')[:3]; sun_ = bpy.data.objects.new('Chute sun', d); s_.collection.objects.link(sun_)
eye_ = bpy.data.objects.new('Chute camera', bpy.data.cameras.new('Chute camera')); eye_.data.clip_end = 5e5; s_.collection.objects.link(eye_); s_.camera = eye_

FRONT, BEHIND = (.55, -.60, .62), (-.45, .70, .55)
# Where the camera is and looks, its lens, where the sun is, and how wide and tall.
VIEWS = {
    'mains': ((61, -103, 7), (0, 0, 23.5), 42, FRONT, (4, 5)), 'against the sun': ((-23, -87, -19), (0, 0, 24), 36, BEHIND, (4, 5)),
    'looking up': ((3.6, -5.2, -7.5), (0, 0, 24), 20, BEHIND, (1, 1)), 'canopy': ((30, -54, 59), (2, 0, 47), 42, FRONT, (16, 10)),
    'capsule': ((9.5, -13.5, -3.4), (0, 0, -4.2), 40, FRONT, (4, 5)), 'drogues': ((622, -28, 9), (600, 0, 5.2), 40, FRONT, (4, 5)), 'opening': ((1254, -91, 7), (1200, 0, 25), 42, FRONT, (4, 5)),
}
def shoot(view, wide=1000, samples=32):
    eye, at, lens, sun, (a, c) = VIEWS[view]; eye_.location, eye_.data.lens = eye, lens; eye_.rotation_euler = (V(at) - V(eye)).to_track_quat('-Z', 'Y').to_euler(); sun_.rotation_euler = V(sun).to_track_quat('Z', 'Y').to_euler()
    s_.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(g, 'use', g.type == 'METAL') for g in p.devices]
    s_.cycles.device = 'GPU'; s_.cycles.samples = samples; s_.cycles.use_denoising = True; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * c // a, 100; s_.view_settings.view_transform = 'AgX'; s_.view_settings.exposure = .3
    s_.render.image_settings.file_format = 'PNG'; os.makedirs(ROOT + PICTURES, exist_ok=True); s_.render.filepath = ROOT + PICTURES + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
print(sum(len(o.data.polygons) for c in ('mains',) for o in bpy.data.collections['Cabin ' + c].objects if o.type == 'MESH'), 'faces in the mains')
