"""The astronaut on the jet pack, for pictures: SET="SHOW = 'shell back,slim earth'" art/on-mini.sh art/astronaut/spacewalk/jet_look.py art/shoot.py."""
exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), globals())
class Still:
    def __init__(self, seconds, how): self.how = how
exec(compile(open(HERE + 'float.py').read(), 'float.py', 'exec'), globals()); exec(compile(open(OUT + 'jetpack.py').read(), 'jetpack.py', 'exec'), globals()); print('jet pack built', flush=True)
studio_ = s.world, s.view_settings.look, s.view_settings.exposure
exec(compile(open(CABIN + 'space.py').read(), 'space.py', 'exec'), globals()); space_ = s.world; sun_ = bpy.data.objects['Cabin sun']
VIEWS = {  # Eye, target, lens, move, how far they turn, tall or wide, and the horizon for pictures in space.
    'back': ((-2.6, -4.6, 2.15), (0, .05, 1.42), 78, 'Fly', 205, (4, 5), None), 'front': ((-2.4, -4.8, 1.75), (0, 0, 1.40), 78, 'Fly', 0, (4, 5), None), 'side': ((0, -5.4, 1.45), (0, 0, 1.36), 82, 'Fly', 90, (4, 5), None),
    'alone': ((-1.5, -2.9, 1.95), (0, .08, 1.36), 82, None, 28, (5, 4), None), 'alone back': ((-1.5, -2.9, 1.95), (0, .08, 1.36), 82, None, 215, (5, 4), None), 'hands': ((-1.0, -1.9, 1.95), (0, -.25, 1.42), 60, 'Fly', 0, (5, 4), None),
    'earth': ((-1.9, -4.0, 2.05), (.25, .1, 1.40), 50, 'Fly forward', 24, (16, 10), (6, (.55, .45, .70)))}
def shoot(view, wide=1000, samples=40):
    import os
    style, view_ = view.split(' ', 1); eye, to, lens_, move, spin_, (a, b), sky_ = VIEWS[view_]; os.makedirs(ROOT + 'out/astronaut', exist_ok=True)
    (FLOATS[move].how(.1) if move else Pose()).show(); RIG.rotation_euler = (0, 0, math.radians(spin_)); RIG.location = (0, 0, .28 if move else 0)
    for o in RIG.children: o.hide_render = o in JET and o not in JETS_[style] or not move and o not in JET
    s.world, s.view_settings.look, s.view_settings.exposure = (space_, 'AgX - High Contrast', .9) if sky_ else studio_
    bpy.data.collections[KIND + 'studio'].hide_render = bool(sky_); sun_.hide_render = not sky_; s.camera = camera(view, eye, to, lens_)
    if sky_: attitude(s.camera, *sky_)
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; c.samples = samples; s.render.filepath = ROOT + 'out/astronaut/jet ' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
if globals().get('CHECK', True):
    for n in ('Fly', 'Fly forward', 'Fly back'): FLOATS[n].how(.1).show(); [print('TOUCHES', style, n, touching(style)) for style in STYLES]
