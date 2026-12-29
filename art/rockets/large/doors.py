"""Pictures of the ship's cargo door, shut, halfway and open, and of the bay inside. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/rockets/large/doors.py art/shoot.py."""
import bpy, os
SCENE, KIND = 'Large rocket', 'Large '
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND = 5.0, -13.0
SUIT = {'ROOT': ROOT, '__name__': 'spacewalk'}; exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), SUIT); SUIT['drift']().show(); FLOATING = SUIT['frozen'](); print('astronaut built', flush=True)
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter', HERE + 'bay'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
person = library('floating person')
for n_, m_ in FLOATING: INTO.objects.link(bpy.data.objects.new(n_, m_))
def ship_with(name, open_, out_=0., free=False, inside=None):
    piece(name); copy(lift_ship, UP); copy(ship_door, UP); copy(bay, UP); load(out_); slide_door(open_)
    if free:  # One satellite on its way, with its wings half open.
        q = T((-10.2, -8.6, 15.6)) @ turned('Z', 24) @ turned('X', 8); copy(SURVEY[0], q); copy(SURVEY[2], q)
    if open_: copy(person, inside or T((-3.3, -6.3, 7.2)) @ turned('Z', 145) @ turned('X', -8))
ship_with('shut', 0.); ship_with('half', .55); ship_with('open', 1., 3.1, True); ship_with('inside', 1., inside=T((-2.3, 1.5, 10.7)) @ turned('Z', 120))
SHOWN = ('shut', 'half', 'open', 'inside'); EYE, LOOK, SUN_ = (-14.5, -30, 19.0), (.2, -3.2, 11.3), (12, (-.42, .40, .82))
VIEWS = {n_: (n_, EYE, LOOK, 33, SUN_, 1.15) for n_ in SHOWN[:3]}
VIEWS['inside'] = ('inside', (3.35, 2.35, 12.9), (-1.7, -3.0, 11.0), 14, (4, (.35, .55, -.75)), 1.35)
VIEWS['rail'] = ('half', (-5.6, -9.4, 19.4), (-2.3, -4.3, 16.6), 38, (12, (-.30, .45, .84)), 1.15)
VIEWS['front'] = ('shut', (0, -27, 11.5), (0, 0, 11.5), 38, (12, (-.42, .40, .82)), 1.15)
s = scene(); fill = bpy.data.objects.new('Bay fill', bpy.data.lights.new('Bay fill', 'SUN')); s.collection.objects.link(fill); fill.data.angle = math.radians(120); fill.data.color = linear('#cfe0f5')[:3]; fill.data.energy = .45
def shoot(view, wide=1600, samples=48):
    shown, eye, to, lens_, orbit, bright = VIEWS[view]; os.makedirs(ROOT + 'out/bay', exist_ok=True); cam = s.camera = camera(view, eye, to, lens_)
    for x in SHOWN: bpy.data.collections[KIND + x].hide_render = x != shown
    attitude(cam, *orbit); fill.rotation_euler = (cam.rotation_euler.to_matrix() @ V((-.5, .1, .85))).to_track_quat('Z', 'Y').to_euler(); s.view_settings.exposure = bright; s.cycles.samples = samples
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * 10 // 16, 100; s.render.filepath = ROOT + 'out/bay/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
