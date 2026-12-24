"""Cameras for each satellite: which pieces show, how far the camera looks above the horizon, and where the sun is (right, up, behind)."""
VIEWS = {
    'flat': (camera('flat', (5.6, -13.6, 8.0), (.55, 0, -.1), 29), ('flat',), 9, (.40, .55, .74)),
    'flat close': (camera('flat close', (2.5, -3.5, 2.5), (.10, 0, .06), 34), ('flat',), 0, (.40, .58, .72)),
    'survey': (camera('survey', (3.2, -9.8, 4.6), (0, 0, 1.42), 32), ('survey',), 9, (.42, .40, .82)),
    'survey close': (camera('survey close', (1.7, -3.7, 2.5), (-.02, 0, 1.45), 34), ('survey',), 6, (.40, .38, .84)),
    'flat folding': (camera('flat folding', (.8, -17.0, 6.0), (.6, 0, -.1), 36), ('flat folding',), 12, (.35, .50, .80)),
    'survey folding': (camera('survey folding', (1.2, -13.0, 5.4), (.1, 0, 1.45), 42), ('survey folding',), 12, (.40, .40, .82)),
    'ring': (camera('ring', (2.6, -12.4, 5.2), (2.35, 0, 2.0), 31), ('ring', 'ring slab'), 9, (.40, .42, .82)),
    'stack': (camera('stack', (2.2, -13.0, 6.6), (3.0, 0, 2.2), 28), ('stack', 'stack plate'), 9, (.34, .50, .80)),
}
fill = bpy.data.objects.get('Satellite fill') or bpy.data.objects.new('Satellite fill', bpy.data.lights.new('Satellite fill', 'SUN'))
if fill.name not in s.collection.objects: s.collection.objects.link(fill)
fill.data.energy = .42; fill.data.angle = math.radians(120); fill.data.color = linear('#cfe0f5')[:3]
def shoot(view, name, samples=48, percent=60):
    """Renders to out/satellites."""
    cam, shown, above, towards = VIEWS[view]; attitude(cam, above, towards); fill.rotation_euler = (cam.rotation_euler.to_matrix() @ V((-.5, .1, .85))).to_track_quat('Z', 'Y').to_euler()
    for x in {x for v in VIEWS.values() for x in v[1]}: bpy.data.collections[KIND + x].hide_render = x not in shown
    s.camera = cam; c.samples = samples; s.render.resolution_percentage = percent; s.render.filepath = ROOT + 'out/satellites/' + name + '.png'; bpy.ops.render.render(write_still=True, scene=s.name)
