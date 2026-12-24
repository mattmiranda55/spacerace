"""The tank cluster: six tanks round a seventh, with three engines under each of the six, and a ship wider than any of them."""
tube = [(2.95, 0), (2.95, 44)] + smooth_line([(2.95, 45), (2.6, 49), (1.5, 53), (.1, 55)], 8); tf = wide_at(tube); tube_on = wall_of(tube); OUT = 6.05; R = 2.95
def around(k): return turned('Z', 60 * k) @ T((OUT, 0, 0))
tank_fin = steer_fin('cluster fin', lambda z: OUT + 2.95, 13.6, 18.0, 8.6, 3.4); tank_leaf = leaf('cluster brake', tf, 38, 34.0, 39.4)
def tank(name, m):
    """One of the outer tanks, standing at the origin."""
    c = library(name); low = 0.
    for high, paint_ in ((3.6, plain_steel), (33.0, m), (40.4, cream), (42.6, poppy), (54.9, cream)):
        part = [(tf(low), low)] + [p for p in tube if low < p[1] < high] + [(tf(high), high)]
        if paint_ in (bare, plain_steel): plates('Tank', part, paint_)
        else: lathe('Tank', part, paint_, 128, solid=False)
        low = high
    lathe('Tank lip', [(2.97, .25), (2.97, 0), (2.8, 0), (2.8, .7), (.0005, .7)], [heat_gray], 96); fire(3, 1.42, .7, 1.45)
    for k in range(40): block('Skirt rib', (.15, .09, 2.9), plain_steel, place=tube_on(9 * k, 1.85), at=(0, .03, 0))
    for z in (3.6, 9.5, 15.4, 21.3, 27.2, 33.0, 46.4): joint(tube_on, tf, z, 72)
    lathe('Tank cap', [(.34, 54.2), (.38, 54.5), (.22, 55.0), (.0005, 55.1)], plain_steel, 32); return c
white_tank, steel_tank = tank('white tank', cream), tank('steel tank', bare)
def cluster_booster(name, open_):
    global R
    c = library(name); R = 2.95
    for k in range(6): copy(white_tank if k % 2 else steel_tank, around(k))
    for k in (1, 3, 5): copy(tank_fin, turned('Z', 60 * k))
    brakes(tank_leaf, tf, 38, 34.0, 39.4, [around(k) for k in (0, 2, 4)], open_)
    lathe('Core', [(.0005, .9), (3.0, .9), (3.0, 1.2), (3.1, 1.4), (3.1, 52), (6.0, 58)], belly, 128, solid=False)
    for k in range(6):
        q = turned('Z', 60 * k + 30); rod('Feed pipe', (7.15, 0, 1.6), (7.15, 0, 43.2), .30, plain_steel, 28, place=q); sweep('Feed bend', curve([(7.15, 0, 43.1), (7.0, 0, 44.4), (5.8, 0, 45.6), (3.0, 0, 46.2)], 8), circle(.30, 24), plain_steel, up=(0, 1, 0), place=q); prism('Skirt web', [(3.0, .1), (7.6, .1), (7.6, 3.4), (3.0, 3.4)], -.6, .6, plain_steel, place=q)
        for z in (6.6, 18.4, 30.2): block('Tank clamp', (1.0, 3.6, .9), dark_steel, place=q, r=.12, at=(7.35, 0, z)); heads([(x, y) for x in (-.25, .25) for y in (-1.5, -1.2, 1.2, 1.5)], q @ T((7.85, 0, z)) @ turned('Y', 90), .07)
        for z in (12.5, 24.3, 36.6): lathe('Pipe joint', [(.31, -.22), (.42, -.20), (.42, .20), (.31, .22)], alu, 28, place=q @ T((7.15, 0, z)))
        catch_pin(q @ T((9.45, 0, 44.0))); prism('Collar web', [(6.2, 43.2), (9.1, 43.2), (9.1, 44.8), (6.2, 44.8)], -.5, .5, plain_steel, place=q)
    lathe('Catch collar', [(9.02, 43.0), (9.50, 43.0), (9.50, 43.35), (9.34, 43.45), (9.34, 44.55), (9.50, 44.65), (9.50, 45.0), (9.02, 45.0)], plain_steel, 192, closed=True)
    for k in range(60): block('Collar rib', (.12, .10, 1.1), plain_steel, place=round_wall(9.36)(6 * k + 3, 44.0), at=(0, .03, 0))
    for k in range(12):
        a = math.radians(30 * k)
        for e in (-.26, .26): rod('Ship strut', (3.3 * math.cos(a + .26), 3.3 * math.sin(a + .26), 50.2), (6.05 * math.cos(a + .26 + e), 6.05 * math.sin(a + .26 + e), 57.6), .16, alu, 18)
    lathe('Ship ring', [(6.05, 57.2), (6.32, 57.2), (6.32, 58), (6.05, 58)], plain_steel, 160, closed=True); lathe('Ship ring dome', [(6.1, 57.3), (4.6, 57.7), (2.4, 57.85), (.0005, 57.9)], dark_steel, 128)
    for k, word in ((4, 'SPACE'), (5, 'RACE')): stacked(word, -90 - 60 * k, 30.6, 2.5, 2.9, lifted(lambda turn, z: around(k) @ tube_on(turn, z)), letter)
    flag(-90 - 300, 12.6, .95, lifted(lambda turn, z: around(5) @ tube_on(turn, z))); return c
tank_down, tank_brake = cluster_booster('cluster booster', 0), cluster_booster('cluster booster braking', 52)

DOOR = (-127.5, -52.5, 4.0, 13.0)
line = [(6.3, 0), (6.3, 20)] + smooth_line([(6.3, 21), (6.0, 26), (4.7, 31.5), (2.6, 34.8), (.1, 36)]); line = lined(line, *DOOR[2:]); f = wide_at(line); skin_ = wall_of(line); R = 6.3
wide_ship = library('cluster ship'); ship_skin([(2.6, plain_steel), (14.4, cream), (16.6, poppy), (35.95, cream)], DOOR); tail(6.3, 3.4, 6, 4.1, .92, True)
for z in (2.6, 14.4, 20.0, 27.0): joint(skin_, f, z, 144)
portholes(skin_, 22.8, [15 * k for k in range(24)], .52); portholes(skin_, 18.4, [15 * k + 7.5 for k in range(24)], .52)
thrusters(skin_, 25.2, (-142.5, -37.5, 37.5, 142.5)); thrusters(skin_, 1.4, (-142.5, -37.5, 37.5, 142.5)); channel(-38, 3.4, 13.8, skin_, .5, .22); channel(-142, 3.4, 13.8, skin_, .5, .22)
for a, z, w, h in ((-24, 8, 1.0, 1.4), (-156, 8, 1.0, 1.4), (-90, 29.0, .9, .9)): hatch(a, z, w, h, skin_)
lathe('Nose cap', [(.75, 35.55), (.78, 35.8), (.45, 36.1), (.0005, 36.2)], plain_steel, 40)
wide_door, place_wide_door = cargo_door('cluster door', line, *DOOR, 118); emblem(-90, 8.5, 3.6, letter, cream, lifted(skin_))
wide_bay = cargo_bay('cluster bay', line, *DOOR, 14.2, [(i * 1.40, j * 1.96) for i in (-1, 1) for j in (-1, 0, 1)] + [(-4.2, 0), (4.2, 0)])
def wide_ship_at(at, open_=0.):
    copy(wide_ship, at); place_wide_door(at, open_)
    if open_: copy(wide_bay, at)
