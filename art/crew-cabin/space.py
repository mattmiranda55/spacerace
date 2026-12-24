"""Space: Earth, stars and the sun, render settings, and a camera."""
s = scene()
w = s.world = bpy.data.worlds.get('Cabin space') or bpy.data.worlds.new('Cabin space'); w.use_nodes = True
t = w.node_tree; t.nodes.clear(); n, l = t.nodes, t.links
def math_node(op, a, b=None, c=None):
    m = n.new('ShaderNodeMath'); m.operation = op
    for i, q in enumerate((a, b, c)):
        if q is None: continue
        if isinstance(q, (int, float)): m.inputs[i].default_value = q
        else: l.new(q, m.inputs[i])
    return m.outputs[0]
def ramp(at, stops):
    r = n.new('ShaderNodeValToRGB'); e = r.color_ramp.elements; e[0].position, e[0].color = stops[0][0], linear(stops[0][1]); e[1].position, e[1].color = stops[-1][0], linear(stops[-1][1])
    for p, c in stops[1:-1]: e.new(p).color = linear(c)
    l.new(at, r.inputs[0]); return r.outputs[0]
turned = n.new('ShaderNodeVectorRotate'); turned.rotation_type = 'EULER_XYZ'; l.new(n.new('ShaderNodeTexCoord').outputs['Generated'], turned.inputs['Vector']); co = turned.outputs[0]  # attitude() turns the sky for pictures from outside.
SUN = V((.93, .10, .36)).normalized()
DOWN = V((-.36, .36, -.86)).normalized()  # Where Earth's middle is.
FAR = 1.157  # How far that is, in Earth radii, from an orbit 100 km up.
def vector(op, a, b, out='Vector'):
    m = n.new('ShaderNodeVectorMath'); m.operation = op
    for i, q in enumerate((a, b)):
        if isinstance(q, (V, float)): m.inputs['Scale' if op == 'SCALE' and i else i].default_value = q
        else: l.new(q, m.inputs['Scale' if op == 'SCALE' and i else i])
    return m.outputs[out]
dot = n.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = DOWN; l.new(co, dot.inputs[0]); up = dot.outputs['Value']
# Where each line of sight meets the ground, measured from Earth's middle.
reach = math_node('SUBTRACT', math_node('MULTIPLY', up, FAR), math_node('SQRT', math_node('MAXIMUM', math_node('SUBTRACT', 1., math_node('MULTIPLY', FAR * FAR, math_node('SUBTRACT', 1., math_node('MULTIPLY', up, up)))), 0.)))
spot = vector('SUBTRACT', vector('SCALE', co, reach), DOWN * FAR)
north = V((-.62, .78, 0)); north = (north - DOWN * north.dot(DOWN)).normalized(); east = north.cross(-DOWN)
place_on = n.new('ShaderNodeCombineXYZ')
for i, d in enumerate((east, north)): l.new(math_node('ADD', math_node('DIVIDE', vector('DOT_PRODUCT', spot, d, 'Value'), 1.04), .5), place_on.inputs[i])
pic = n.new('ShaderNodeTexImage'); pic.image = bpy.data.images.load(ROOT + 'art/crew-cabin/displays/earth.png', check_existing=True); pic.image.reload(); pic.extension = 'EXTEND'; l.new(place_on.outputs[0], pic.inputs[0])
day = n.new('ShaderNodeCombineColor'); lit = math_node('MULTIPLY', math_node('MAXIMUM', vector('DOT_PRODUCT', spot, SUN, 'Value'), .02), .62)
for i in range(3): l.new(lit, day.inputs[i])
edge = n.new('ShaderNodeMapRange'); edge.inputs['From Min'].default_value = .485; edge.inputs['From Max'].default_value = .503; l.new(up, edge.inputs['Value'])
air = ramp(edge.outputs[0], [(0, '#000000'), (.45, '#12397a'), (.85, '#8cc4f5'), (1, '#dcefff')])
inside = n.new('ShaderNodeMapRange'); inside.inputs['From Min'].default_value = .502; inside.inputs['From Max'].default_value = .506; l.new(up, inside.inputs['Value'])
star = n.new('ShaderNodeTexVoronoi'); star.inputs['Scale'].default_value = 90; l.new(co, star.inputs['Vector'])
stars = ramp(star.outputs['Distance'], [(.0, '#ffffff'), (.07, '#000000')])
def mix(f, a, b, kind='MIX'):
    m = n.new('ShaderNodeMix'); m.data_type = 'RGBA'; m.blend_type = kind; i = [x for x in m.inputs if x.enabled]
    if isinstance(f, (int, float)): i[0].default_value = f
    else: l.new(f, i[0])
    l.new(a, i[1]); l.new(b, i[2]); return next(o for o in m.outputs if o.enabled)
slant = math_node('POWER', math_node('ADD', vector('DOT_PRODUCT', spot, co, 'Value'), 1.), 5.); haze = n.new('ShaderNodeRGB'); haze.outputs[0].default_value = linear('#4f8fd6')
ground = mix(slant, mix(1., pic.outputs[0], day.outputs[0], 'MULTIPLY'), haze.outputs[0])
sky = mix(1., stars, air, 'ADD'); whole = mix(inside.outputs[0], sky, ground)
bg = n.new('ShaderNodeBackground'); bg.inputs['Strength'].default_value = 1.2; l.new(whole, bg.inputs[0]); l.new(bg.outputs[0], n.new('ShaderNodeOutputWorld').inputs[0])

o = bpy.data.objects.get('Cabin sun') or bpy.data.objects.new('Cabin sun', bpy.data.lights.new('Cabin sun', 'SUN'))
if o.name not in s.collection.objects: s.collection.objects.link(o)
o.data.energy = 3.5; o.data.angle = math.radians(.5); o.data.color = linear('#fff0dc')[:3]; o.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler()

s = scene(); s.render.engine = 'CYCLES'; c = s.cycles
p = bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type = 'METAL'; p.get_devices_for_type('METAL')
for d in p.devices: d.use = True
c.device = 'GPU'; c.samples = 160; c.use_denoising = True; c.preview_samples = 48; c.use_preview_denoising = True; c.max_bounces = 10; c.diffuse_bounces = 6
s.render.resolution_x, s.render.resolution_y = 1920, 1080; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - High Contrast'; s.view_settings.exposure = 1.15

def camera(name, eye, at, lens, tilt=0.):
    name = KIND + name; o = bpy.data.objects.get(name)
    if not o: o = bpy.data.objects.new(name, bpy.data.cameras.new(name)); s.collection.objects.link(o)
    o.data.lens = lens; o.data.clip_start = .02; o.data.clip_end = 5000; o.location = eye; o.rotation_euler = ((V(at) - V(eye)).to_track_quat('-Z', 'Y') @ __import__('mathutils').Quaternion((0, 0, 1), tilt)).to_euler(); return o

def attitude(cam, above, towards):
    """Turns the sky so the horizon lies level in a camera's picture, and puts the sun where it's wanted."""
    turn = next(n for n in s.world.node_tree.nodes if n.type == 'VECTOR_ROTATE'); sun = bpy.data.objects['Cabin sun']
    if cam is None: turn.inputs['Rotation'].default_value = (0, 0, 0); sun.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler(); return
    right, up, behind = (cam.rotation_euler.to_matrix().col[k].copy() for k in range(3)); q = math.radians(59.8 + above); down = -behind * math.cos(q) - up * math.sin(q); ahead = (-behind - down * down.dot(-behind)).normalized()
    here = Matrix((down, ahead, down.cross(ahead))).transposed(); there = Matrix((DOWN, north, DOWN.cross(north))).transposed(); turn.inputs['Rotation'].default_value = (there @ here.transposed()).to_euler('XYZ')
    sun.rotation_euler = (right * towards[0] + up * towards[1] + behind * towards[2]).to_track_quat('Z', 'Y').to_euler()
