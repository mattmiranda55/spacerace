"""The ship from outside with each choice of windows, side by side. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/ship-cabin/outside.py."""
import bpy, os
SCENE, KIND = 'Large rocket', 'Large '
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND = 5.0, -13.0
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter'):
    exec(compile(open(step + '.py').read().replace('((-90, 22.9), (-90, 27.7))', '((-90, 22.9),)'), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
CHOICES = (('two', (-117, -63), 3.25, 1.42, .34), ('row', [-90 + 17 * k for k in range(-3, 4)], .96, 1.22, .20), ('three', (-130, -90, -50), 2.30, 1.42, .30)); Z = 20.8 + .5 + 2.70 + 1.60  # The same as in room.py.
rim = paint('window rim', '#24272b', .45); pane_ = paint('window pane', '#0c151b', .06, coat=1., edge=0)
def patch(place, a, w, h, r, lift, m):
    """A rounded plate wrapped round the hull. w is measured on the inside wall."""
    v, f, n = [], [], 48
    for i in range(n + 1):
        x = w * (i / n - .5); e = max(0, abs(x) - (w / 2 - r)); top = h / 2 - r + math.sqrt(max(0, r * r - e * e)); q = math.radians(a) + x / 4.42; v += [V(((4.8 + lift) * math.cos(q), (4.8 + lift) * math.sin(q), Z + k * top)) for k in (-1, 1)]
    o = thing('Ship window', v, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n)], m, place=place, smooth=60); return o
piece('choices')
for k, (name, turns_, w, h, r) in enumerate(CHOICES):
    p = T((16.5 * (k - 1), 0, 0)); lifter_ship_at(p)
    for a in turns_: patch(p, a, w + .24, h + .24, r + .10, .030, rim); patch(p, a, w, h, r, .040, pane_)
s = scene(); s.world = bpy.data.worlds.new('Choices sky'); s.world.use_nodes = True; b = next(n for n in s.world.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = linear('#a9c4d8'); b.inputs[1].default_value = .55
sun = bpy.data.objects['Cabin sun']; sun.data.energy = 4.; sun.rotation_euler = V((-.55, -.75, .45)).to_track_quat('Z', 'Y').to_euler()
def shoot(view, wide=1600, samples=48):
    os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); o = s.camera = camera('choices', (0, -120, 27), (0, 0, 29.6), 86); o.data.clip_end = 5000; s.cycles.samples = samples; s.view_settings.exposure = .2
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * 9 // 16, 100; s.render.filepath = ROOT + 'out/ship-cabin/outside.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered outside', flush=True)
