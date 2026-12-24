"""Cameras and render settings."""
s = scene(); s.render.engine = 'CYCLES'; c = s.cycles
p = bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type = 'METAL'; p.get_devices_for_type('METAL')
for d in p.devices: d.use = True
c.device = 'GPU'; c.samples = 160; c.use_denoising = True; c.preview_samples = 48; c.use_preview_denoising = True; c.max_bounces = 10; c.diffuse_bounces = 6
s.render.resolution_x, s.render.resolution_y = 1920, 1080; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - High Contrast'; s.view_settings.exposure = 1.15

def camera(name, eye, at, lens, tilt=0.):
    name = 'Cabin ' + name; o = bpy.data.objects.get(name)
    if not o: o = bpy.data.objects.new(name, bpy.data.cameras.new(name)); s.collection.objects.link(o)
    o.data.lens = lens; o.data.clip_start = .02; o.data.clip_end = 5000; o.location = eye; o.rotation_euler = ((V(at) - V(eye)).to_track_quat('-Z', 'Y') @ __import__('mathutils').Quaternion((0, 0, 1), tilt)).to_euler(); return o
WIDE = camera('wide', (0, -1.46, 1.60), (0, .35, 1.06), 11.5)
HATCH = camera('from the hatch', (.80, -1.18, 1.70), (-.30, .45, .88), 15)
SEAT = camera('from the left middle seat', (-.30, .84, 1.41), (-.05, .16, 1.70), 13)
CLOSE = camera('close to the crew', (.98, -.62, 1.62), (.12, .42, 1.12), 24)
BEHIND = camera('at the lockers', (.42, .30, 1.72), (-.10, 1.75, 1.60), 17)
WINDOW = camera('at the left window', (-.55, -.10, 1.62), (-1.6, .28, 1.44), 26)
PILOT = camera('at the screens', (0, .74, 1.45), (0, .285, 1.765), 16)
LEFT = camera('along the screens', (-.52, .62, 1.70), (-.02, .28, 1.775), 20)
if not s.camera: s.camera = WIDE

def shoot(cam, name, samples=48, percent=60):
    """Renders to out/cabin."""
    keep = s.camera, c.samples; s.camera = cam; c.samples = samples; s.render.resolution_percentage = percent; s.render.filepath = ROOT + 'out/cabin/' + name + '.png'
    bpy.ops.render.render(write_still=True, scene=s.name); s.camera, c.samples = keep; s.render.resolution_percentage = 100
