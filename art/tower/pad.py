"""The raised pad: eight sloped sides, a round hole under the rocket, and a tunnel through the middle that lets the fire out along y."""
LIP, DECK_Z, HOLE = GROUND + 1.2, -.7, 8.2; FLAT = math.cos(math.radians(22.5)); LOW, HIGH = 25.0 * FLAT, 13.0 * FLAT  # LOW and HIGH are how far out the middle of a side is, at its foot and its top.
def out_at(z): return LOW + (HIGH - LOW) * (max(z, LIP) - LIP) / (DECK_Z - LIP)
def on_side(k, z0):
    """Places on side k, for paint and fittings. Side 0 faces the tower."""
    far_ = out_at(z0); turn_ = turned('Z', 45 * k)
    def on(turn, z): u = math.radians(turn - 45 * k) * far_; q = turn_ @ frame((out_at(z), 0, z), (DECK_Z - LIP, 0, LOW - HIGH)); q.translation = turn_ @ V((out_at(z), u, z)); return q
    return on
pad = library('pad'); o = facing(lathe('Pad', [(HOLE / FLAT + .1, GROUND), (25.0, GROUND), (25.0, LIP), (13.0, DECK_Z), (HOLE / FLAT + .1, DECK_Z)], pale, 8, place=turned('Z', 22.5), closed=True, smooth=20))
WIDE, ROOF = 6.7, GROUND + 10.3; carve(o, [facing(thing('Tunnel', [(x, y, z) for z in (GROUND - 1, ROOF) for x, y in ((-WIDE, -60), (WIDE, -60), (WIDE, 60), (-WIDE, 60))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], scorch, smooth=0))])
lathe('Hole wall', [(HOLE + 1.2, DECK_Z + .05), (HOLE - .02, DECK_Z + .05), (HOLE - .02, ROOF)], plain_steel, 96, solid=False); prism('Fire wedge', [(-9.5, GROUND + .02), (9.5, GROUND + .02), (1.2, GROUND + 6.6), (-1.2, GROUND + 6.6)], -WIDE + .02, WIDE - .02, plain_steel, place=turned('Z', 90))
for s in (-1, 1):
    way_ = [(-WIDE, GROUND), (-WIDE, LIP), (-WIDE, ROOF), (WIDE, ROOF), (WIDE, LIP), (WIDE, GROUND)]; sweep('Tunnel frame', [(x, s * (out_at(z) + .05), z) for x, z in way_], round_rect(.7, .7, .08), mount_gray, up=(0, s * (DECK_Z - LIP), LOW - HIGH))
    for x in (-WIDE - .6, WIDE + .6): prism('Tunnel wing', [(s * (LOW - .5), GROUND), (s * (LOW + 11), GROUND), (s * (LOW + 11), GROUND + .8), (s * (LOW - .5), GROUND + 3.4)], x - .5, x + .5, pale, place=turned('Z', 90) @ Matrix.Diagonal((1, -1, 1, 1)))
for k in range(8):  # Lines between the concrete panels.
    on = on_side(k, -8.0)
    for z in (-11.4, -7.8, -4.2):
        half = out_at(z) * math.tan(math.radians(22.5)); gaps = [(-half, half)] if k not in (2, 6) or z > ROOF else [(-half, -WIDE - .4), (WIDE + .4, half)]
        for a, b in gaps: q = turned('Z', 45 * k); beam(q @ V((out_at(z) + .004, a, z)), q @ V((out_at(z) + .004, b, z)), .07, dark_seam, .03)
    for e in (-.5, 0, .5):
        foot_, top_ = out_at(LIP) * math.tan(math.radians(22.5)) * e, HIGH * math.tan(math.radians(22.5)) * e; q = turned('Z', 45 * k); z = LIP if k not in (2, 6) else ROOF + .5; t = (z - LIP) / (DECK_Z - LIP); beam(q @ V((out_at(z) + .004, foot_ + (top_ - foot_) * t, z)), q @ V((HIGH + .004, top_, DECK_Z)), .07, dark_seam, .03)
lathe('Deck', [(HOLE + .3, DECK_Z + .02), (HOLE + .3, DECK_Z + .10), (12.6, DECK_Z + .10), (12.6, DECK_Z + .02)], grate, 8, place=turned('Z', 22.5), closed=True, smooth=20)
for k in range(8):
    q = turned('Z', 45 * k); w = 12.45 * FLAT; h = w * math.tan(math.radians(22.5))
    if k != 4: railing((w, -h, DECK_Z + .1), (w, h, DECK_Z + .1), mount_gray, q)
    else: railing((w, -h, DECK_Z + .1), (w, -1.4, DECK_Z + .1), mount_gray, q); railing((w, 1.4, DECK_Z + .1), (w, h, DECK_Z + .1), mount_gray, q)
    q = turned('Z', 45 * k + 22.5); block('Clamp base', (2.6, 1.7, .5), mount_gray, place=q, r=.06, at=(9.9, 0, DECK_Z + .3)); bevel(prism('Clamp', [(7.22, .15), (7.9, .15), (8.5, -.5), (10.4, -.5), (10.4, .3), (8.4, 2.4), (7.22, 2.4)], -.42, .42, poppy, place=q), .06); rod('Clamp pin', q @ V((9.7, -.8, .0)), q @ V((9.7, .8, .0)), .24, plain_steel, 24)
    for y in (-.62, .62): rod('Clamp ram', q @ V((10.9, y, -.3)), q @ V((9.0, y, 1.4)), .12, plain_steel, 16)
ring_pipe(DECK_Z + .62, 11.0, .24, pipe_blue)  # The water ring. Its nozzles point in under the engines.
for k in range(32): a = turned('Z', 11.25 * k + 5.6); rod('Water nozzle', a @ V((11.0, 0, DECK_Z + .62)), a @ V((10.2, 0, DECK_Z + .82)), .10, plain_steel, 14); lathe('Water nozzle lip', [(.10, 0), (.17, .22), (.13, .22), (.0005, .02)], plain_steel, 16, place=a @ T((10.25, 0, DECK_Z + .81)) @ turned('Y', -76))
for k, e in ((1, -1.5), (1, 1.5)):  # Two pipes bring the water up one side.
    q = turned('Z', 45 * k); path = rounded([V((52, e, GROUND + .9)), V((LOW + 1.6, e, GROUND + .9)), V((HIGH + .9, e, DECK_Z + .9)), V((10.9, e * .6, DECK_Z + .9))], [.1, 1.6, 1.2, .1], 8, closed=False); sweep('Water main', path, circle(.55, 28), pipe_blue, up=(0, 1, 0), place=q)
    for x in (30, 38, 46): lathe('Pipe flange', [(.55, -.16), (.76, -.16), (.76, .16), (.55, .16)], plain_steel, 32, place=q @ T((x, e, GROUND + .9)) @ turned('Y', 90)); block('Pipe foot', (.6, 1.5, .5), pale, place=q, at=(x, e, GROUND + .2))
    for t in (.2, .5, .8): z = LIP + (DECK_Z - LIP) * t; block('Pipe saddle', (1.5, .4, .9), mount_gray, place=q @ frame((out_at(z), e, z), (DECK_Z - LIP, 0, LOW - HIGH)), at=(0, .3, 0), r=.05)
q = turned('Z', 180); n = 44  # Stairs up the side that faces away from the tower.
boxes('Stairs', [(LOW + .5 - (LOW - HIGH + .5) * (k + .5) / n, 0, GROUND + 1 + (DECK_Z - GROUND - 1) * (k + .5) / n, .62, 2.5, .34) for k in range(n)], pale, q)
for s in (-1, 1):
    a, b = V((LOW + .5, s * 1.35, GROUND + 1.0)), V((HIGH, s * 1.35, DECK_Z)); beam(q @ a, q @ b, .22, mount_gray, .5)
    for k in range(13): p = a.lerp(b, k / 12); rod('Stair post', q @ p, q @ (p + V((0, 0, 1.2))), .035, mount_gray, 8)
    for e in (.65, 1.2): rod('Stair bar', q @ (a + V((0, 0, e))), q @ (b + V((0, 0, e))), .035, mount_gray, 8)
R = out_at(-6.2); emblem(135, -6.2, 5.0, letter, pale, on_side(3, -6.2)); words('SPACE RACE', 135, -11.9, 1.9, letter, lifted(on_side(3, -11.9)), 1.15); R = 5.0
