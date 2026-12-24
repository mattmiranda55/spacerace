"""Daylight, and shoot(), which renders one of VIEWS to the folder in PICTURES."""
s = scene(); c = s.cycles; space_world = s.world
day = bpy.data.worlds.get('Rocket day') or bpy.data.worlds.new('Rocket day'); day.use_nodes = True; t = day.node_tree; t.nodes.clear()
air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(24); air.sun_rotation = math.radians(215); air.altitude = 0
light = t.nodes.new('ShaderNodeBackground'); light.inputs['Strength'].default_value = .10; t.links.new(air.outputs[0], light.inputs[0]); t.links.new(light.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0])
plain = bpy.data.worlds.get('Rocket studio') or bpy.data.worlds.new('Rocket studio'); plain.use_nodes = True; t = plain.node_tree; t.nodes.clear(); light = t.nodes.new('ShaderNodeBackground'); light.inputs[0].default_value = linear('#d5d8da'); light.inputs['Strength'].default_value = .8; t.links.new(light.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0])
sun = bpy.data.objects['Cabin sun']; fill = bpy.data.objects.get('Rocket fill') or bpy.data.objects.new('Rocket fill', bpy.data.lights.new('Rocket fill', 'SUN'))
if fill.name not in s.collection.objects: s.collection.objects.link(fill)
fill.data.angle = math.radians(120); fill.data.color = linear('#cfe0f5')[:3]
def shoot(view, name, samples=48, percent=60):
    """A view is a camera, the piece it shows, the picture's size, and for space how far it looks above the horizon and where the sun is (right, up, behind). Daylight views have None there, and 'studio' is a plain light background."""
    cam, shown, size, orbit = VIEWS[view]
    for x in {q[1] for q in VIEWS.values()}: bpy.data.collections[KIND + x].hide_render = x != shown
    if orbit == 'studio': s.world = plain; sun.rotation_euler = (cam.rotation_euler.to_matrix() @ V((-.55, .55, .63))).to_track_quat('Z', 'Y').to_euler(); sun.data.energy = 3.2; fill.data.energy = 0; s.view_settings.exposure = .5
    elif orbit: s.world = space_world; attitude(cam, *orbit); fill.data.energy = .45; sun.data.energy = 3.5; fill.rotation_euler = (cam.rotation_euler.to_matrix() @ V((-.5, .1, .85))).to_track_quat('Z', 'Y').to_euler(); s.view_settings.exposure = 1.15
    else: s.world = day; sun.rotation_euler = V(DAYLIGHT).to_track_quat('Z', 'Y').to_euler(); fill.data.energy = 0; sun.data.energy = 5.; s.view_settings.exposure = .45
    s.camera = cam; c.samples = samples; s.render.resolution_x, s.render.resolution_y = size; s.render.resolution_percentage = percent; s.render.filepath = ROOT + PICTURES + name + '.png'; bpy.ops.render.render(write_still=True, scene=s.name)
