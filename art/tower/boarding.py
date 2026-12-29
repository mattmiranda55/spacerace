"""The rocket at the end of the crew's walkway, with the tower and the people, and shoot(). walkway.py runs this."""
piece('rocket'); copy(rocket_, turned('Z', -90))
SHUT = ('hull cut side', 'hull cut low', 'hull cut high', 'way in shut')
piece('cabin')
for c in bpy.data.scenes['Ship cabin'].collection.children:
    if c.name.startswith('Ship ') and c.name[5:] not in SHUT: copy(c, turned('Z', -90) @ T((0, 0, CREW)))
bpy.data.collections['Ship way in open'].hide_render = False
piece('tower'); copy(tower_, UP); copy(pad, UP); copy(stays, T((0, 0, CREW)))
piece('ground'); copy(land, Matrix.Diagonal((1.8, 1.8, 1., 1.))); copy(far_, UP)
piece('arm here'); copy(arm_, UP)
piece('arm away'); copy(arm_, swung(AWAY))
piece('people'); saved = ROOT + 'out/crew-tower/people.blend'; walker = people_
if os.path.exists(saved):
    with bpy.data.libraries.load(saved) as (has, wants): wants.collections = [n for n in has.collections if n == 'Person walk']
    walker = wants.collections[0]
copy(people_, T(MIDDLE + V((.62, -.86, 0))) @ turned('Z', 160)); copy(walker, ARM @ T((HALL0 + 5.2, .12, 0)) @ turned('Z', -90)); copy(walker, T((20.6, SIDE_Y + .1, CREW)) @ turned('Z', -90))

s_ = scene(); c_ = s_.cycles; c_.max_bounces = 10; c_.transparent_max_bounces = 24
sky = bpy.data.worlds.new('Boarding day'); sky.use_nodes = True; t = sky.node_tree; t.nodes.clear(); air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(28); air.sun_rotation = math.radians(218)
light_ = t.nodes.new('ShaderNodeBackground'); light_.inputs['Strength'].default_value = .11; t.links.new(air.outputs[0], light_.inputs[0]); t.links.new(light_.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0]); s_.world = sky
o = bpy.data.objects['Cabin sun']; o.hide_render = False; o.data.energy = 4.2; o.rotation_euler = V((-.50, -.74, .45)).to_track_quat('Z', 'Y').to_euler()
if o.name not in s_.objects: s_.collection.objects.link(o)
way = V((math.cos(math.radians(DOOR_TURN)), math.sin(math.radians(DOOR_TURN)), 0)); across_ = V((-way.y, way.x, 0)); EYE = CREW + 1.64
def beside(out_, side, z): p = way * out_ + across_ * side; return (p.x, p.y, CREW + z)
VIEWS = {  # Where the eye is, what it looks at, the lens, the exposure, the picture's shape, and whether the walkway is swung away.
    'whole': ((-66, -150, 8), (7, 0, 42), 45, .3, (4, 5), 0), 'arm': ((-15, -33, 86), (7, -5, 80.6), 32, .3, (16, 10), 0), 'from above': ((-13, -20, 96), (4.5, -4.5, 79.5), 27, .3, (16, 10), 0), 'away': ((-22, -50, 93), (9, -10, 79), 34, .3, (16, 10), 1),
    'ground': ((33.5, -15.5, GROUND + 1.8), (23.2, -2.0, LOW_STOP + .9), 24, .4, (16, 10), 0), 'low stop': ((25.6, -3.9, LOW_STOP + 1.64), (22.3, -1.4, LOW_STOP + 1.3), 17, .6, (16, 10), 0),
    'landing': ((24.2, SIDE_Y + .55, EYE), (18.5, SIDE_Y - .15, CREW + 1.35), 19, .5, (16, 10), 0), 'lift': ((19.6, SIDE_Y - .9, EYE), (22.9, -1.6, CREW + 1.35), 18, .5, (16, 10), 0), 'hall': (tuple(ARM @ V((HALL1 + .1, .10, 1.64))), tuple(ARM @ V((HALL0, -.02, 1.36))), 21, .5, (16, 10), 0),
    'room': (tuple(MIDDLE + V((-1.22, -.86, 1.64))), tuple(MIDDLE + V((1.30, .95, 1.20))), 14, 1.0, (16, 10), 0), 'door': (beside(8.35, -.25, 1.62), beside(0, .15, 1.45), 19, 1.0, (16, 10), 0), 'inside': (beside(1.15, 1.05, 1.62), beside(5.2, -.45, 1.20), 15, 1.2, (16, 10), 0),
}
WIDE = asked_
def shoot(view, wide=1400, samples=48):
    global s
    s = s_; os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_, bright, (a, b), away_ = VIEWS[view]; o = s_.camera = camera(view, eye, to, lens_); o.data.clip_start, o.data.clip_end = .03, 100000
    for n, off in (('arm here', away_), ('arm away', not away_), ('people', away_)): bpy.data.collections[KIND + n].hide_render = bool(off)
    c_.samples = samples; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * b // a, 100; s_.view_settings.exposure = bright; s_.render.filepath = ROOT + 'out/ship-cabin/way ' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
