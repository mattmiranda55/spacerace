"""Daylight, cameras, and shoot(), which renders one of VIEWS. The capsule and a plain rocket under it are there to judge the size."""
import os
s_ = scene(); c_ = s_.cycles; c_.transparent_max_bounces = 32; c_.max_bounces = 12
piece('rocket'); hold = T((0, 0, -HIGHER)) @ turned('Z', 90)  # The capsule's hatch faces -y in its own scene.
for c in [c for c in bpy.data.collections if c.name.startswith('Cabin ')]: copy(c, hold)
base_ = -HIGHER - 4.55 - .58; lathe('Rocket', [(2.02, base_ + .58), (2.30, base_), (2.30, base_ - 9.6)], paint_white, 160); lathe('Joint band', [(2.31, base_ - 9.6), (2.31, base_ - 15.0)], composite, 160); lathe('Booster', [(2.30, base_ - 15.0), (2.30, GROUND + 3.4)], paint_white, 160); lathe('Rocket stripe', [(2.306, base_ - 2.2), (2.306, base_ - 3.2)], poppy, 160); lathe('Engines', [(2.2, GROUND + 3.4), (1.9, GROUND + 1.6)], composite, 96)
stacked('SPACE RACE', 0, base_ - 19, 1.5, 1.7)
sand = paint('sand', '#b39a70', .95, edge=0, mottle='#8f8152', grain_size=.05); sea = paint('sea', '#2f5f73', .22, edge=0, grain=.6, grain_size=.35)
piece('ground'); lathe('Apron', [(46, GROUND - .3), (45.9, GROUND), (.0005, GROUND)], concrete, 128); lathe('Sand', [(420, GROUND - 1.2), (380, GROUND - .06), (.0005, GROUND - .06)], sand, 128, place=T((130, 60, 0))); lathe('Sea', [(60000, GROUND - 1), (.0005, GROUND - 1)], sea, 96)
for r in (24, 36): lathe('Joint', [(r - .03, GROUND + .004), (r + .03, GROUND + .004)], dark_seam, 160)
piece('people'); saved = ROOT + 'out/crew-tower/people.blend'  # Made by people.py.
if os.path.exists(saved):
    with bpy.data.libraries.load(saved) as (has, wants): wants.collections = has.collections
    for name, place in (('walk', T((10.4, .16, 0)) @ turned('Z', -90)), ('stand', T((POD - .35, -.78, 0)) @ turned('Z', 160)), ('stand', T((17.2, .55, 0)) @ turned('Z', -65))): copy(bpy.data.collections['Person ' + name], place)
WITH_PEOPLE = ('whole', 'top', 'arm', 'under', 'hall', 'room', 'cab')
day = bpy.data.worlds.get('Crewway day') or bpy.data.worlds.new('Crewway day'); day.use_nodes = True; t = day.node_tree; t.nodes.clear(); air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(26); air.sun_rotation = math.radians(150)
light_ = t.nodes.new('ShaderNodeBackground'); light_.inputs['Strength'].default_value = .11; t.links.new(air.outputs[0], light_.inputs[0]); t.links.new(light_.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0]); s_.world = day
sun = bpy.data.objects['Cabin sun']; sun.data.energy = 4.4; sun.rotation_euler = V(DAYLIGHT).to_track_quat('Z', 'Y').to_euler()
MID = (HALL0 + HALL1) / 2; EYE = 1.64
VIEWS = {  # Where the eye is, what it looks at, the lens, the exposure and the picture's shape.
    'whole': ((34, -112, -50), (9.5, 0, -21), 40, .35, (4, 5)), 'top': ((-9, -27, 7.5), (10.6, 0, .9), 38, .35, (16, 10)), 'arm': ((6.2, -12.5, 2.6), (8.8, 0, .75), 32, .35, (16, 10)), 'under': ((1.5, -15, -10), (10.8, 0, .4), 36, .5, (16, 10)),
    'hall': ((HALL1 + .10, .10, EYE), (HALL0, -.02, 1.36), 21, .55, (16, 10)), 'back': ((HALL0 + .35, -.18, EYE), (HALL1, .06, 1.34), 21, .55, (16, 10)), 'window': ((MID + 1.9, .55, 1.60), (MID - .9, -1.0, 1.36), 21, .45, (16, 10)),
    'room': ((POD + 1.62, .12, EYE), (POD - 1.8, -.06, 1.18), 16, .55, (16, 10)), 'gear': ((POD + .35, 1.25, EYE), (POD - .1, -1.7, 1.25), 19, .55, (16, 10)), 'wall': ((POD - .25, -1.20, EYE), (POD + .1, 1.7, 1.25), 19, .55, (16, 10)),
    'landing': ((16.25, -.85, EYE), (CX + FX, .10, 1.42), 21, .5, (16, 10)), 'cab': ((CX + .82, .30, EYE), (CX - 1.0, -.02, 1.30), 17, .65, (16, 10)), 'cab view': ((CX - .75, -.35, EYE), (CX + 1.0, .12, 1.28), 17, .65, (16, 10)),
}
def shoot(view, wide=1600, samples=64):
    global s
    s = s_; os.makedirs(ROOT + PICTURES, exist_ok=True); eye, at, lens_, bright, (a, b) = VIEWS[view]; s_.camera = camera(view, eye, at, lens_); s_.camera.data.clip_end = 100000; c_.samples = samples; s_.render.resolution_x, s_.render.resolution_y = wide, wide * b // a; s_.render.resolution_percentage = 100
    bpy.data.collections[KIND + 'people'].hide_render = view not in WITH_PEOPLE; s_.view_settings.exposure = bright; s_.render.filepath = ROOT + PICTURES + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view)
