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

# From outside: a camera, how far its middle looks above the horizon in degrees, and where the sun is (right, up, behind).
OUTSIDE = {
    'hero': (camera('the ship over Earth', (9.0, -10.5, 8.4), (0, 0, .1), 36, 1.05), 7, (.22, .60, .78)),
    'front': (camera('the hatch side', (0, -36, .6), (0, 0, .13), 71), 60, (.55, .45, .70)),
    'back': (camera('the solar side', (0, 36, .6), (0, 0, .13), 71), 60, (-.55, .45, .70)),
    'capsule': (camera('the capsule', (5.0, -7.4, 3.0), (.1, 0, 1.75), 34), 4, (.60, .50, .62)),
    'nose': (camera('its nose', (2.6, -4.2, 8.4), (0, .35, 3.1), 32), -14, (.50, .62, .60)),
    'pod': (camera('an engine pod', (4.6, -3.6, .1), (1.45, -1.35, .62), 40), 6, (.55, .50, .66)),
    'behind': (camera('the trunk from behind', (6.0, -8.0, -9.8), (0, 0, -1.6), 36), 10, (.50, .55, .66)),
}
def attitude(cam, above, towards):
    """Turns the sky so the horizon lies level in a camera's picture, and puts the sun where it's wanted."""
    turn = next(n for n in s.world.node_tree.nodes if n.type == 'VECTOR_ROTATE'); sun = bpy.data.objects['Cabin sun']
    if cam is None: turn.inputs['Rotation'].default_value = (0, 0, 0); sun.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler(); return
    right, up, behind = (cam.rotation_euler.to_matrix().col[k].copy() for k in range(3)); q = math.radians(59.8 + above); down = -behind * math.cos(q) - up * math.sin(q); ahead = (-behind - down * down.dot(-behind)).normalized()
    here = Matrix((down, ahead, down.cross(ahead))).transposed(); there = Matrix((DOWN, north, DOWN.cross(north))).transposed(); turn.inputs['Rotation'].default_value = (there @ here.transposed()).to_euler('XYZ')
    sun.rotation_euler = (right * towards[0] + up * towards[1] + behind * towards[2]).to_track_quat('Z', 'Y').to_euler()

def shoot(cam, name, samples=48, percent=60, hide=()):
    """Renders to out/cabin. cam is a camera in the cabin, or the name of one outside."""
    if isinstance(cam, str): cam, above, towards = OUTSIDE[cam]; attitude(cam, above, towards)
    else: attitude(None, 0, None)
    keep = s.camera, c.samples; s.camera = cam; c.samples = samples; s.render.resolution_percentage = percent; s.render.filepath = ROOT + 'out/cabin/' + name + '.png'
    for x in hide: bpy.data.collections['Cabin ' + x].hide_render = True
    bpy.ops.render.render(write_still=True, scene=s.name)
    for x in hide: bpy.data.collections['Cabin ' + x].hide_render = False
    s.camera, c.samples = keep; s.render.resolution_percentage = 100; attitude(None, 0, None)
