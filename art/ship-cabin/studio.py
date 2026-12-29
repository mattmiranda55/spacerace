"""The seat by itself, empty and with someone in it. SET="PARTS = ['people', 'room', 'seat', 'studio']; SHOW = 'seat near'" art/on-mini.sh art/ship-cabin/build.py art/shoot.py."""
import os
AWAY, TILT = 60, 27; piece('studio'); spots = [T((AWAY + x, 0, 0)) for x in (-.65, .65)]; own = [f @ T((0, 0, .76)) @ turned('X', TILT) for f in spots]; seated(own[0], spots[0], 1); ship_seat(own[1], spots[1], 1)
thing('Studio', [(AWAY - 30, -30, 0), (AWAY + 30, -30, 0), (AWAY + 30, 6, 0), (AWAY - 30, 6, 0), (AWAY - 30, 12, 14), (AWAY + 30, 12, 14)], [(0, 1, 2, 3), (3, 2, 5, 4)], paint('studio', '#8f9698', .8, edge=0), smooth=0)
def lamp(at_, to, size, power): L = bpy.data.lights.new('Studio lamp', 'AREA'); L.energy = power; L.size = size; o = bpy.data.objects.new('Studio lamp', L); INTO.objects.link(o); o.location = at_; o.rotation_euler = (V(to) - V(at_)).to_track_quat('-Z', 'Y').to_euler()
lamp((AWAY - 4, -4.5, 4.5), (AWAY, 0, .8), 2.5, 420); lamp((AWAY + 5, -2, 3), (AWAY, 0, .8), 3, 160); lamp((AWAY + 1, 4, 5), (AWAY, 0, .8), 3, 420)
s_ = scene(); c_ = s_.cycles; w_ = s_.world = bpy.data.worlds.new('Ship studio'); w_.use_nodes = True; b_ = next(n for n in w_.node_tree.nodes if n.type == 'BACKGROUND'); b_.inputs[0].default_value = linear('#b9c3ca'); b_.inputs[1].default_value = .35; bpy.data.objects['Cabin sun'].hide_render = True
VIEWS = {'seat near': ((AWAY - .55, -3.3, 1.75), (AWAY + .02, -.10, .80), 36)}
def shoot(view, wide=1400, samples=40):
    global s
    s = s_; os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_ = VIEWS[view]; s_.camera = camera(view, eye, to, lens_); c_.samples = samples; s_.view_settings.exposure = .55; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * 10 // 16, 100; s_.render.filepath = ROOT + 'out/ship-cabin/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
