"""Pictures of the ship's crew section from outside. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/ship-cabin/outside.py art/shoot.py."""
import bpy, os
SCENE, KIND = 'Large rocket', 'Large '
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND = 5.0, -13.0
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
piece('ship'); lifter_ship_at(UP)
s = scene(); s.world = bpy.data.worlds.new('Outside sky'); s.world.use_nodes = True; b = next(n for n in s.world.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = linear('#a9c4d8'); b.inputs[1].default_value = .55
sun = bpy.data.objects['Cabin sun']; sun.data.energy = 4.; sun.rotation_euler = V((-.55, -.75, .45)).to_track_quat('Z', 'Y').to_euler()
VIEWS = {'outside': ((-34, -62, 34), (0, 0, 26.5), 46), 'outside near': ((-7, -17, 28.2), (0, 0, 25.2), 42)}
def shoot(view, wide=1600, samples=48):
    os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_ = VIEWS[view]; o = s.camera = camera(view, eye, to, lens_); o.data.clip_end = 5000; s.cycles.samples = samples; s.view_settings.exposure = .2
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * 10 // 16, 100; s.render.filepath = ROOT + 'out/ship-cabin/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
