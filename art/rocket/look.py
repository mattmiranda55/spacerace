"""Scenes and cameras for the rocket, and shoot(), which renders one to out/rocket."""
s = scene(); c = s.cycles; space_world = s.world
day = bpy.data.worlds.get('Rocket day') or bpy.data.worlds.new('Rocket day'); day.use_nodes = True; t = day.node_tree; t.nodes.clear()
air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(24); air.sun_rotation = math.radians(215); air.altitude = 0
light = t.nodes.new('ShaderNodeBackground'); light.inputs['Strength'].default_value = .10; t.links.new(air.outputs[0], light.inputs[0]); t.links.new(light.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0])
TOP = BOOSTER + UPPER
piece('lineup'); copy(land, UP)
for x, crewed in ((-8.5, False), (8.5, True)):
    at = T((x, 0, 0)); copy(stand, at); stand_booster(at)
    if crewed: copy(upper, at @ T((0, 0, BOOSTER))); copy(crew, at @ T((0, 0, TOP)))
    else: head(at @ T((0, 0, BOOSTER)))
piece('landed'); copy(land, UP); at = T((0, 0, GROUND - FOOT)); stand_booster(at, True); head(at @ T((0, 0, BOOSTER)))
OUT = 9.0  # How far the upper stage has come out of the jaws.
piece('leaving'); at = T((0, 0, -TOP)); stand_booster(at); head(at @ T((0, 0, BOOSTER)), 1.); copy(upper, T((0, 0, OUT - UPPER))); copy(cargo, T((0, 0, OUT)))
piece('open'); at = T((0, 0, -TOP)); stand_booster(at); head(at @ T((0, 0, BOOSTER)), 1.); copy(upper, T((0, 0, -UPPER))); copy(cargo, UP)

# A camera, the piece it shows, the picture's size, and for space how far it looks above the horizon and where the sun is (right, up, behind).
VIEWS = {
    'lineup': (camera('lineup', (13, -104, -3.6), (0, 0, 28.0), 47), 'lineup', (1400, 1800), None),
    'crew top': (camera('crew top', (21, -21, 47), (8.5, 0, 57.2), 42), 'lineup', (1920, 1080), None),
    'base': (camera('base', (-3.4, -13.5, -3.4), (-8.3, 0, 4.0), 26), 'lineup', (1920, 1080), None),
    'landed': (camera('landed', (22, -58, -4.0), (0, 0, 27.5), 29), 'landed', (1400, 1800), None),
    'legs': (camera('legs', (11.5, -20.0, -4.6), (0, 0, .8), 25), 'landed', (1920, 1080), None),
    'open': (camera('open', (9.0, -29.0, 17.0), (0, 0, 4.4), 29), 'open', (1920, 1080), (10, (.45, .40, .80))),
    'leaving': (camera('leaving', (14.0, -34.0, 25.0), (0, 0, 6.6), 29), 'leaving', (1920, 1080), (12, (.45, .45, .77))),
    'engines': (camera('engines', (4.6, -6.6, -TOP - 7.4), (0, 0, -TOP + .8), 34), 'open', (1920, 1080), (8, (.40, .15, .90))),
}
sun = bpy.data.objects['Cabin sun']; fill = bpy.data.objects.get('Rocket fill') or bpy.data.objects.new('Rocket fill', bpy.data.lights.new('Rocket fill', 'SUN'))
if fill.name not in s.collection.objects: s.collection.objects.link(fill)
fill.data.angle = math.radians(120); fill.data.color = linear('#cfe0f5')[:3]
def shoot(view, name, samples=48, percent=60):
    cam, shown, size, orbit = VIEWS[view]
    for x in {q[1] for q in VIEWS.values()}: bpy.data.collections[KIND + x].hide_render = x != shown
    if orbit: s.world = space_world; attitude(cam, *orbit); fill.data.energy = .45; sun.data.energy = 3.5; fill.rotation_euler = (cam.rotation_euler.to_matrix() @ V((-.5, .1, .85))).to_track_quat('Z', 'Y').to_euler(); s.view_settings.exposure = 1.15
    else: s.world = day; sun.rotation_euler = V((-.52, -.74, .43)).to_track_quat('Z', 'Y').to_euler(); fill.data.energy = 0; sun.data.energy = 5.; s.view_settings.exposure = .45
    s.camera = cam; c.samples = samples; s.render.resolution_x, s.render.resolution_y = size; s.render.resolution_percentage = percent; s.render.filepath = ROOT + 'out/rocket/' + name + '.png'; bpy.ops.render.render(write_still=True, scene=s.name)
