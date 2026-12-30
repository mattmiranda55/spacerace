"""Three shapes for our own station, with the small capsule docked. SET="SHOW = 'one,cross,truss'" art/on-mini.sh art/station/outside.py art/shoot.py."""
exec(compile(open(ROOT + 'art/station/parts.py').read(), 'parts.py', 'exec'), globals())
UP_ = 270  # Straight up on a room that lies along y. 90 is down, 0 is +x.

# 1. One big room, with the dome under it and two wings at the tail.
piece('one'); port(along()); q = along(0, 3); room(q, 10, seed=1, windows=((3.0, 0), (3.0, 180), (5.4, 0), (5.4, 180), (5.4, 322)), rails=(35, 145, 215, 305)); join(q); dome(T((0, 8.6, -2.0)) @ turned('X', 180), 1.25, 1.05)
t = along(0, 13); join(t); lathe('Tail', [(.95, 0), (1.55, .35), (1.62, .45), (1.62, 2.1), (1.45, 2.3), (.0005, 2.35)], gold, 128, place=t); ring('Tail hoop', 1.60, .42, .10, .05, steel, t); ring('Tail hoop', 1.60, 2.02, .10, .05, steel, t)
for k in range(4): lathe('Tank', [(.0005, 0), (.30, .06), (.42, .22), (.42, .95), (.30, 1.11), (.0005, 1.17)], silver, 48, place=t @ turned('Z', 90 * k + 45) @ T((1.75, 0, .62))); jets(on(t, 90 * k, 1.6, 1.6))
nozzle(t @ T((0, 0, 2.5)), .30)
for w in (-1, 1): truss(out_x(w * 1.5, 14.2, 0, w), 2.1, .7, .7, False); wing(out_x(w * 4.1, 14.2, 0, w) @ turned('Z', -90 * w), 10.5, 2.2)
for w in (-1, 1): radiator(T((w * 1.0, 8.2, 1.9)) @ turned('Y', w * 58) @ turned('Z', 90), 3, 3.4, .95)
pointed(T((0, 5.2, 2.05)), .62, 35, 200, .7); [rod('Whip', (x, 12.0, 1.8), (x * 1.6, 12.6, 4.4), .012, steel, 8) for x in (-.5, .5)]; tracker(T((.8, 4.6, 1.95)), .10); visitor()

# 2. A node with a long lab behind it, a small room on one side and a big blown-up one on the other.
piece('cross'); port(along()); n_ = along(0, 3); room(n_, 4.4, 2.1, 2, windows=(), rails=(45, 135, 225, 315), band=False, cones=(.7, .7)); q = along(0, 7.4); join(q); room(q, 9, seed=3, windows=((3.2, 0), (3.2, 180), (5.6, 0), (5.6, 180))); cap(along(0, 16.4))
dome(T((0, 5.2, -2.0)) @ turned('X', 180), 1.25, 1.05); cap(T((0, 5.2, 2.05)))
left, right = out_x(-2.0, 5.2, 0, -1), out_x(2.0, 5.2, 0, 1); join(left); join(right); soft_room(right, 6.2, 3.0); cap(right @ T((0, 0, 6.2))); room(left, 6.0, 1.75, 5, (.6, .6), 10, windows=((2.6, 90), (2.6, 270))); cap(left @ T((0, 0, 6.0)))
mast = T((0, 13.4, 2.0)); truss(mast, 3.0, 1.0, 1.0)
for w in (-1, 1): truss(out_x(0, 13.4, 5.5, w), 3.6, 1.0, 1.2, True, 3 + w); wing(out_x(w * 4.2, 13.4, 5.5, w) @ turned('Z', -66 * w), 13.5, 2.3)
radiator(T((0, 13.4, 6.1)) @ turned('Z', 0), 5, 2.6); jets(on(q, 65, 2.05, 7.6)); jets(on(q, 115, 2.05, 7.6)); pointed(T((0, 9.6, 2.05)), .75, 40, 160, .8)
arm([(0, 7.0, 2.25), (-.6, 6.4, 5.0), (-4.6, 3.6, 5.9), (-5.6, 2.6, 3.4)]); block('Arm foot', (.6, .6, .3), gray, at=(0, 7.0, 2.2), r=.04); visitor()

# 3. The big one: a truss across the top with eight wings, and rooms hanging under it.
piece('truss'); port(along()); n_ = along(0, 3); room(n_, 4.4, 2.1, 7, rails=(45, 135, 225, 315), band=False, cones=(.7, .7)); q = along(0, 7.4); join(q); room(q, 9.4, seed=8, windows=((3.2, 0), (3.2, 180), (5.8, 0))); tail = along(0, 16.8); join(tail); room(tail, 5.0, 1.75, 9, (.6, .6), 10, band=False); cap(along(0, 21.8))
dome(T((0, 5.2, -2.0)) @ turned('X', 180), 1.25, 1.05); left, right = out_x(-2.0, 5.2, 0, -1), out_x(2.0, 5.2, 0, 1); join(left); join(right); room(right, 7.0, 2.1, 12, windows=((3.4, 90), (3.4, 270))); cap(right @ T((0, 0, 7.0))); soft_room(left, 5.4, 2.7); cap(left @ T((0, 0, 5.4)))
Y, Z = 11.6, 4.3
for x in (-.55, .55): [rod('Truss leg', (x, Y + e * .8, 2.0), (x * 1.1, Y + e * .55, Z - .6), .07, alu, 14) for e in (-1, 1)]; rod('Truss leg', (x, Y - .8, 2.0), (-x, Y + .5, Z - .6), .035, alu, 10)
for w in (-1, 1):
    truss(out_x(0, Y, Z, w), 19.5, 1.25, 1.5, True, 5 + w)
    for x in (12.4, 18.4):
        for e in (-1, 1): wing(T((w * x, Y + e * 1.25, Z)) @ turned('X', -90 * e) @ turned('Z', 90 - 90 * e), 10.5, 2.0)
    for x in (4.2, 7.4): radiator(T((w * x, Y + .9, Z)) @ turned('X', -90 - 14), 6, 2.6)
    jets(T((w * 9.4, Y, Z + .62)))
track = Z + .70; [rod('Track', (-9, Y + e, track), (9, Y + e, track), .035, steel, 10) for e in (-.45, .45)]; block('Cart', (1.5, 1.25, .28), white, at=(-3.4, Y, track + .20), r=.04); arm([(-3.4, Y, track + .55), (-4.0, Y - 1.2, track + 3.6), (-6.4, Y - 7.4, track + 3.2), (-6.7, Y - 8.4, track + 1.2)], .16)
pointed(T((1.9, Y, Z + .65)), .85, 38, 215, .9); pointed(T((0, 9.2, 2.05)), .45, 30, 100, .5); visitor()

SHAPES = ('one', 'cross', 'truss')
VIEWS = {  # Eye, target, lens, shape of the picture, the sun, and which one shows.
    'one': ((-22, -13.5, 13.0), (.2, 6.6, -.2), 30, (16, 10), (-.62, -.50, .62), 'one'), 'cross': ((-27, -17, 14.5), (.4, 7.4, 2.2), 30, (16, 10), (-.62, -.50, .62), 'cross'), 'truss': ((-30, -26, 21.5), (.2, 8.6, .8), 31, (16, 10), (-.55, -.50, .68), 'truss'),
    'one under': ((-10.5, 1.0, -7.2), (0, 7.0, -.6), 30, (16, 10), (-.70, -.35, -.25), 'one'), 'cross under': ((-13.0, -6.5, -7.0), (.4, 6.4, -.2), 30, (16, 10), (-.72, -.50, -.10), 'cross'), 'truss under': ((-16.0, -14.0, -7.5), (.5, 7.5, 1.0), 30, (16, 10), (-.68, -.55, -.05), 'truss'),
    'port': ((-4.4, -4.6, 2.6), (0, 1.2, -.2), 30, (16, 10), (-.6, -.5, .62), 'cross')}
fill = bpy.data.objects.new('Station fill', bpy.data.lights.new('Station fill', 'SUN')); s.collection.objects.link(fill); fill.data.energy = .55; fill.data.angle = math.radians(120); fill.data.color = linear('#bcd6f5')[:3]; fill.rotation_euler = V((0, 0, -1)).to_track_quat('Z', 'Y').to_euler()  # Light that comes back up from Earth.
def shoot(view, wide=1200, samples=48):
    import os
    os.makedirs(ROOT + 'out/station', exist_ok=True); eye, to, lens_, (a, b), sun, which = VIEWS[view]; s.camera = camera(view, eye, to, lens_); sky(sun)
    for n in SHAPES: bpy.data.collections[KIND + n].hide_render = n != which
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/station/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
