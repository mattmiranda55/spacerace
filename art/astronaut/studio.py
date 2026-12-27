"""A plain photo studio, and pictures from it."""
s = scene(); s.render.engine = 'CYCLES'; c = s.cycles; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices_for_type('METAL')
for d in p.devices: d.use = d.type == 'METAL'
c.device = 'GPU'; c.use_denoising = True; c.max_bounces = 8; c.diffuse_bounces = 4; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = .0
w = s.world = bpy.data.worlds.get('Astronaut studio') or bpy.data.worlds.new('Astronaut studio'); w.use_nodes = True; b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = linear('#8f969e'); b.inputs[1].default_value = .42
piece('studio'); ground = paint('studio ground', '#787d83', .7, edge=0)
thing('Backdrop', [(x, y, z) for y, z in [(-6, 0), (1.2, 0)] + [(1.2 + 1.2 * math.sin(a), 1.2 - 1.2 * math.cos(a)) for a in [math.pi / 2 * k / 10 for k in range(1, 11)]] + [(2.4, 6)] for x in (-7, 7)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(12)], ground, smooth=80)
def lamp(name, eye, look, power, size, color='#ffffff'):
    o = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA')); INTO.objects.link(o); o.data.energy = power; o.data.size = size; o.data.color = linear(color)[:3]; o.location = eye; o.rotation_euler = (V(look) - V(eye)).to_track_quat('-Z', 'Y').to_euler(); return o
lamp('Key', (-2.2, -2.6, 2.9), (0, 0, 1.1), 170, 1.1, '#fff1e2'); lamp('Fill', (3.0, -2.2, 1.6), (0, 0, 1.0), 40, 2.2, '#dfeaff'); lamp('Rim', (1.9, 1.7, 2.6), (0, 0, 1.2), 150, .7); lamp('Rim 2', (-2.0, 1.6, 1.9), (0, 0, 1.0), 80, .6)
def camera(name, eye, look, lens):
    name = KIND + name; o = bpy.data.objects.get(name) or bpy.data.objects.new(name, bpy.data.cameras.new(name))
    if o.name not in s.collection.objects: s.collection.objects.link(o)
    o.data.lens = lens; o.data.clip_start = .02; o.location = eye; o.rotation_euler = (V(look) - V(eye)).to_track_quat('-Z', 'Y').to_euler(); return o
VIEWS = {'front': ((0, -5.4, 1.15), (0, 0, .93), 85), 'three': ((-3.0, -4.3, 1.45), (0, 0, .93), 85), 'side': ((0, -5.4, 1.15), (0, 0, .93), 85), 'back': ((-3.0, -4.3, 1.45), (0, 0, .93), 85), 'bust': ((-.95, -1.75, 1.66), (0, -.01, 1.50), 75), 'nape': ((-.95, -1.75, 1.66), (0, -.01, 1.50), 75), 'face': ((-.42, -1.25, 1.72), (0, -.01, 1.675), 85), 'head on': ((0, -1.32, 1.70), (0, -.01, 1.675), 85), 'head side': ((0, -1.32, 1.70), (0, -.01, 1.675), 85), 'hands': ((-1.1, -1.35, 1.0), (-.36, -.05, .98), 85), 'boots': ((-1.3, -1.7, .65), (0, -.03, .22), 75)}
TURNS = {'head side': 90, 'side': 90, 'back': 200, 'nape': 150}
def shoot(view, name, wide=700, high=1100, samples=40):
    RIG.rotation_euler.z = math.radians(TURNS.get(view, 0) if isinstance(view, str) else 0); s.camera = camera(view, *VIEWS[view]) if isinstance(view, str) else view; s.render.resolution_x, s.render.resolution_y = wide, high; s.render.resolution_percentage = 100; c.samples = samples; s.render.filepath = ROOT + 'out/astronaut/' + name + '.png'; bpy.data.collections[KIND + 'studio'].hide_render = False; bpy.ops.render.render(write_still=True, scene=s.name)
