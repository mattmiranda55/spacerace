"""Four large rockets, each standing with the ground at z = 0."""
def fire(count, r, z, scale, turn=0):
    for k in range(count): copy(engine, turned('Z', 360 / count * k + turn) @ T((r, 0, z)) @ Matrix.Scale(scale, 4))
def mount(r, top):
    """A plain ring on legs for a rocket that can't stand by itself."""
    lathe('Mount', [(r + .1, top - 1.6), (r + .1, top), (r + 1.9, top), (r + 1.9, top - 1.6)], dark_steel, 128, closed=True, smooth=30)
    for k in range(8): rod('Mount leg', (r + 1.0, 0, 0), (r + 1.0, 0, top - 1.5), .55, dark_steel, 32, place=turned('Z', 45 * k + 22.5))
lifter = library('lifter')  # Tapered body, four swept fins it stands on, and a rounded ship on top.
line = [(7.2, 6.5)] + smooth_line([(7.1, 9), (6.3, 22), (5.3, 40), (4.8, 54), (4.7, 62)]) + [(4.7, 66)] + smooth_line([(4.7, 68), (5.1, 76), (4.9, 86), (3.7, 96), (1.9, 103), (.25, 107)]); skin_ = wall_of(line)
painted('Lifter', line, [(9.5, plain_steel), (44, cream), (46.6, poppy), (60, cream), (66, bare), (69, poppy), (97, cream), (106.9, poppy)]); rod('Spike', (0, 0, 106.5), (0, 0, 111), .12, plain_steel)
lathe('Lifter base', [(7.1, 6.6), (.0005, 7.4)], belly, 128); fire(7, 4.6, 7.4, 2.3); fire(1, 0, 7.4, 2.3)
for k in range(4):
    q = turned('Z', 90 * k + 28); bevel(prism('Fin', [(5.4, 35), (6.6, 33), (12.6, 15), (13.2, 3.2), (11.8, 3.0), (6.8, 9)], -.38, .38, poppy, place=q))
    lathe('Fin pod', [(.0005, .25), (.95, .25), (1.0, .8), (.62, 1.2), (.62, 2.2), (.85, 3), (.95, 9), (.75, 14), (.30, 18), (.0005, 19)], cream, 48, place=q @ T((13.0, 0, 0)))
portholes(skin_, 88, [-150 + 15 * k for k in range(9)]); portholes(skin_, 84.6, [-142.5 + 15 * k for k in range(8)]); R = 5.2; stacked('SPACE RACE', -84, 41, 2.1, 2.5, lifted(skin_), letter); emblem(-84, 76, 3.4, letter, cream, lifted(skin_))

winged = library('winged')  # A plain booster with a winged ship on its nose.
line = [(4.8, 8), (4.8, 62), (3.6, 67)]; skin_ = wall_of(line); painted('Booster', line, [(12, plain_steel), (50, cream), (53, poppy), (62, cream), (67, belly)]); lathe('Booster base', [(4.7, 8.1), (.0005, 8.6)], belly, 128); fire(8, 3.4, 8.6, 1.6); fire(1, 0, 8.6, 1.6); mount(4.8, 8.6)
for k in range(4): bevel(prism('Booster fin', [(4.6, 24), (8.6, 14), (8.6, 10.5), (4.6, 10.5)], -.22, .22, poppy, place=turned('Z', 90 * k + 45)))
line = [(3.5, 66)] + smooth_line([(3.6, 68), (3.8, 80), (3.6, 92), (2.7, 101), (1.3, 107), (.15, 109.5)]); flat = Matrix.Diagonal((1., .86, 1., 1.))
def on_plane(turn, z): q = flat @ wall_of(line)(turn, z); return frame(q.translation, (math.cos(math.radians(turn)), math.sin(math.radians(turn)) / .86, .0 if z < 88 else .25))
lathe('Plane', line, cream, 160, place=flat, solid=False); lathe('Plane belly', line, belly, 160, place=T((0, .28, -.1)) @ flat, solid=False); lathe('Plane tail', [(3.5, 66), (.0005, 66)], belly, 96, place=flat)
wing = [(2.6, 98), (4.3, 90), (6.4, 84), (15.6, 71.5), (15.6, 68), (2.6, 67)]
for k in (1, -1):
    pts = [(k * x, z) for x, z in wing]; bevel(prism('Wing', pts, .62, 1.10, cream)); bevel(prism('Wing belly', pts, 1.08, 1.34, belly)); sweep('Wing edge', [V((k * x, .98, z)) for x, z in wing[:5]], circle(.36, 16), belly, up=(0, 1, 0)); bevel(prism('Wing stripe', [(k * 9.2, 80.2), (k * 10.9, 77.9), (k * 10.9, 67.8), (k * 9.2, 67.7)], .56, .70, poppy))
    q = T((k * 15.4, .9, 0)) @ turned('Z', -90 + k * 14); bevel(prism('Tail fin', [(0, 76), (5.6, 69.6), (5.6, 66.2), (0, 67.2)], -.20, .20, poppy, place=q))
for a in (-108, -96, -84, -72): slab_on(a, 101.2, .46, .75, .05, glass, on_plane, .03)
R = 4.8; stacked('SPACE RACE', -84, 47, 2.0, 2.45, lifted(wall_of([(4.8, 8), (4.8, 62)])), letter); emblem(-90, 88, 2.6, letter, cream, lifted(on_plane))

cone = library('cone')  # One wide piece that goes up and comes back whole, with its engines round the rim.
line = [(12.2, 6.2)] + smooth_line([(12.4, 7.4), (11.6, 12), (9.4, 24), (7.0, 36), (5.0, 45.5), (3.6, 50), (1.9, 52.6), (.1, 53.6)]); skin_ = wall_of(line)
painted('Cone', line, [(8.6, plain_steel), (21, bare), (23, poppy), (42, cream), (43.6, poppy), (53.5, cream)]); lathe('Cone shield', [(12.1, 6.3), (9.6, 5.2), (8.8, 4.0), (6, 2.9), (.0005, 2.5)], belly, 160); fire(30, 10.9, 5.9, 1.15)
for k in range(6):
    q = turned('Z', 60 * k + 12); rod('Leg', (11.6, 0, 9.5), (15.2, 0, .9), .42, plain_steel, 28, place=q); rod('Leg brace', (10.9, 1.6, 6.8), (15.0, 0, 1.3), .20, dark_steel, 20, place=q); rod('Leg brace', (10.9, -1.6, 6.8), (15.0, 0, 1.3), .20, dark_steel, 20, place=q); lathe('Foot', [(1.5, 0), (1.5, .25), (.7, .8), (.0005, .9)], dark_steel, 40, place=q @ T((15.2, 0, 0)))
    trace([(60 * k + 12, 9 + k_ * .5) for k_ in range(68)], 'Rib', round_rect(.5, .3, .08), plain_steel, skin_)
portholes(skin_, 46.3, [-170 + 20 * k for k in range(9)], .40); R = 8.2; emblem(-76, 32.0, 5.2, letter, cream, lifted(skin_))

bundle = library('bundle')  # Six tanks round a seventh, under a ship wider than any of them.
tube = [(2.95, 8), (2.95, 52)] + smooth_line([(2.95, 53), (2.6, 57), (1.5, 61), (.1, 63)], 8)
for k in range(6):
    q = turned('Z', 60 * k) @ T((6.05, 0, 0)); on_tube = lambda turn, z, q=q: q @ wall_of(tube)(turn, z)
    for low, high, m in ((8, 13, plain_steel), (13, 46, cream if k % 2 else bare), (46, 48.5, poppy), (48.5, 62.9, cream)): f = wide_at(tube); lathe('Tube', [(f(low), low)] + [p for p in tube if low < p[1] < high] + [(f(high), high)], m, 96, place=q, solid=False)
    lathe('Tube base', [(2.9, 8.1), (.0005, 8.5)], belly, 64, place=q)
    for j in range(3): copy(engine, q @ turned('Z', 120 * j) @ T((1.45, 0, 8.5)) @ Matrix.Scale(1.5, 4))
    if k in (4, 5): R = 2.95; stacked('SPACE' if k == 4 else 'RACE', -90 - 60 * k, 41, 1.9, 2.5, lifted(on_tube), letter)
for z in (15, 30, 44): sweep('Strap', rounded([(9.25 * math.cos(math.radians(60 * k)), 9.25 * math.sin(math.radians(60 * k)), z) for k in range(6)], 3.0, 10), round_rect(.35, .9, .08), dark_steel, closed=True)
lathe('Core', [(3.1, 8), (3.1, 60), (6.2, 66)], belly, 128, solid=False); mount(9.1, 8.6)
for k in range(12): a, b = math.radians(30 * k), math.radians(30 * k + 15); rod('Ship strut', (3.4 * math.cos(b), 3.4 * math.sin(b), 58), (6.0 * math.cos(a), 6.0 * math.sin(a), 66.4), .16, alu); rod('Ship strut', (3.4 * math.cos(b), 3.4 * math.sin(b), 58), (6.0 * math.cos(a + .52), 6.0 * math.sin(a + .52), 66.4), .16, alu)
line = [(6.3, 66), (6.3, 86)] + smooth_line([(6.3, 87), (6.0, 92), (4.7, 97.5), (2.6, 100.8), (.1, 102)]); skin_ = wall_of(line); painted('Ship', line, [(69, plain_steel), (80, cream), (82, poppy), (101.9, cream)]); portholes(skin_, 88.6, [-165 + 15 * k for k in range(11)], .5); R = 6.3; emblem(-84, 74.6, 3.4, letter, cream, lifted(skin_))
R = 4.60
