"""Daylight, cameras, and shoot(), which renders one of VIEWS. camera() reads the scene from s, and the loops in the other files reuse that name."""
import os
s_ = scene(); c_ = s_.cycles; c_.transparent_max_bounces = 32; piece('ground')
floor_ = paint('pad concrete', '#a29d92', .85, edge=0, grain=.6, grain_size=60, mottle='#8f8a80'); thing('Ground', [(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [(0, 1, 2, 3)], floor_, smooth=0); sand_ = paint('far sand', '#b59f78', .95, edge=0); thing('Far ground', [(-3000, -3000, -.02), (3000, -3000, -.02), (3000, 3000, -.02), (-3000, 3000, -.02)], [(0, 1, 2, 3)], sand_, smooth=0)
day = bpy.data.worlds.get('Kei day') or bpy.data.worlds.new('Kei day'); day.use_nodes = True; t = day.node_tree; t.nodes.clear(); air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(32); air.sun_rotation = math.radians(40)
light = t.nodes.new('ShaderNodeBackground'); light.inputs['Strength'].default_value = .12; t.links.new(air.outputs[0], light.inputs[0]); t.links.new(light.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0]); s_.world = day; s_.view_settings.exposure = .35
sun = bpy.data.objects['Cabin sun']; sun.data.energy = 4.2
def day_from(x, y, z): sun.rotation_euler = V((x, y, z)).to_track_quat('Z', 'Y').to_euler()
FRONT_SUN, BACK_SUN = (.75, .55, .62), (-.70, .50, .65)
VIEWS = {
    'front': ((3.9, 2.75, 1.55), (-.95, -.02, .80), 42, FRONT_SUN), 'side': ((-1.1, -7.4, 1.25), (-1.1, 0, .88), 58, (.35, -.75, .6)), 'back': ((-5.6, 2.6, 2.0), (-1.05, -.05, .80), 42, BACK_SUN),
    'dials': ((-.12, DRIVER, 1.42), (.36, DRIVER, 1.13), 30, (.6, .55, .7)), 'nose': ((2.55, .85, 1.12), (.45, 0, .88), 42, FRONT_SUN), 'seat': ((-.36, DRIVER, 1.47), (.50, DRIVER + .12, 1.14), 17, (.6, .55, .7)), 'cab': ((-.02, .56, 1.52), (.33, -.32, 1.0), 19, (.3, .75, .7)), 'open': ((1.7, -3.3, 1.55), (-.75, -.1, .85), 34, (.45, -.70, .6)),
}
def turn(name, at, axis, degrees):
    """Swings a piece on its hinge."""
    q = T(at) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ T(-V(at))
    for o in bpy.data.collections[KIND + name].objects: o.matrix_world = q @ o.matrix_world
def open_up(way=1):
    turn('door right', (.365, -.735, 0), 'Z', 62 * way); turn('door left', (.365, .735, 0), 'Z', -62 * way); turn('gate right', (0, -.738, FLOOR), 'X', 172 * way); turn('gate back', (X1, 0, FLOOR), 'Y', -90 * way)
def shoot(view, wide=1600, samples=64):
    global s
    s = s_; os.makedirs(ROOT + PICTURES, exist_ok=True); eye, at, lens_, light_ = VIEWS[view]; day_from(*light_); s_.camera = camera(view, eye, at, lens_); c_.samples = samples; s_.render.resolution_x, s_.render.resolution_y = wide, wide * 10 // 16; s_.render.resolution_percentage = 100
    if view == 'open': open_up()
    s_.view_settings.exposure = 1.75 if view in ('seat', 'cab', 'dials') else .35; s_.render.filepath = ROOT + PICTURES + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name)
    if view == 'open': open_up(-1)
    print('rendered', view)
