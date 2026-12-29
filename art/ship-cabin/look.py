"""Cameras, and shoot(), which renders one of VIEWS to out/ship-cabin/."""
import os
s_ = scene(); c_ = s_.cycles; c_.max_bounces = 10; space_ = bpy.data.worlds['Cabin space']; sun_ = bpy.data.objects['Cabin sun']
next(n for n in space_.node_tree.nodes if n.type == 'VECTOR_ROTATE').inputs['Rotation'].default_value = (0, 0, math.radians(225)); sun_.rotation_euler = V((-.50, -.80, .34)).to_track_quat('Z', 'Y').to_euler()  # Earth lies under the windows.
plain_ = bpy.data.worlds.new('Ship plain'); plain_.use_nodes = True; b_ = next(n for n in plain_.node_tree.nodes if n.type == 'BACKGROUND'); b_.inputs[0].default_value = linear('#c9d3da'); b_.inputs[1].default_value = .8
SHELLS = ('hull', 'hull cut side', 'hull cut low', 'hull cut high')
VIEWS = {
    'windows': ((0, -1.30, DECK + 1.80), (0, -4.4, DECK + 1.48), 13, 1.1, (16, 9), 'hull', .02, 0),  # Eye, target, lens, exposure, shape, which hull. Cuts have the distance where the picture starts, and the width for views straight from above.
    'cut': ((20.9, 0, 3.45), (0, 0, 3.45), 68, 1.0, (16, 12), 'hull cut side', 19.99, 0), 'main floor': ((0, 0, 20), (0, 0, 0), 50, 1.0, (1, 1), 'hull cut low', 17.64, 9.9), 'upper deck': ((0, 0, 20), (0, 0, 0), 50, .8, (1, 1), 'hull cut high', 14.84, 9.9),
    'from the dome': ((.5, 1.9, 6.75), (-.1, -1.0, 1.6), 15, 1.25, (16, 10), 'hull', .02, 0), 'seats': ((2.0, .35, 4.75), (-.75, -3.5, 3.75), 19, 1.25, (16, 10), 'hull', .02, 0), 'main': ((1.7, 3.35, 1.68), (-1.0, -1.2, 2.25), 14, 1.25, (16, 10), 'hull', .02, 0),
    'rack': ((1.2, .95, 1.66), (4.0, 1.25, 1.35), 17, 1.25, (16, 10), 'hull', .02, 0),
    'ceiling': ((-1.2, 2.9, 1.66), (.7, -.9, 6.2), 14, 1.1, (16, 10), 'hull', .02, 0), 'under the dome': ((-2.2, -1.1, DECK + 1.66), (1.9, 1.6, 6.0), 14, 1.1, (16, 10), 'hull', .02, 0),
    'door': ((1.35, -.10, 1.62), (4.30, -1.85, 1.10), 16, 1.25, (16, 10), 'hull', .02, 0),
    'crew': ((1.35, -3.62, DECK + 1.62), (-.35, -2.62, DECK + .92), 20, 1.45, (16, 10), 'hull', .02, 0), 'seat': ((.05, -1.05, DECK + 1.72), (1.75, -2.25, DECK + .85), 20, 1.1, (16, 10), 'hull', .02, 0),
    'table': ((1.55, -.75, 1.68), (-.5, 3.5, 1.15), 17, 1.25, (16, 10), 'hull', .02, 0), 'beds': ((-1.9, -1.35, 1.66), (-3.6, -2.7, 1.1), 14,1.0, (16, 10), 'hull', .02, 0), 'pilot': ((0, -2.05, DECK + 1.66), (0, -4.4, DECK + 1.36), 17, 1.25, (16, 10), 'hull', .02, 0),
}
bpy.data.collections[KIND + 'way in open'].hide_render = True
def shoot(view, wide=1200, samples=48):
    global s
    s = s_  # What camera() works in.
    os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_, bright, (a, b), shell_, near, across = VIEWS[view]; o = s_.camera = camera(view, eye, to, lens_); o.data.clip_start = near; o.data.type = 'ORTHO' if across else 'PERSP'
    if across: o.data.ortho_scale = across; o.rotation_euler = (0, 0, 0)
    for n in SHELLS: bpy.data.collections[KIND + n].hide_render = n != shell_
    cut = shell_ != 'hull'; s_.world = plain_ if cut else space_; sun_.hide_render = cut; 0
    for n in ('lights',): bpy.data.collections[KIND + n].hide_render = False
    c_.samples = samples; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * b // a, 100; s_.view_settings.exposure = bright; s_.render.filepath = ROOT + 'out/ship-cabin/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
