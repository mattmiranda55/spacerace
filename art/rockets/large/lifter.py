"""The heavy lifter: a tapered booster with eight engines, and a ship with a rounded body and a red nose."""
FINS = (28, 118, 208, 298)  # Where the fins, and the catch pins above them, sit round the body.
line = [(7.15, 0)] + smooth_line([(7.10, 1.5), (6.50, 13), (5.60, 30), (5.00, 45), (4.80, 54)]) + [(4.80, 58)]; f = wide_at(line); skin_ = wall_of(line); R = 5.4; LIFT_TOP = 58.
lift_fin = steer_fin('lifter fin', f, 12.2, 23.5, 11.0, 4.2); lift_leaf = leaf('lifter brake', f, 24, 44.6, 50.2)
def lifter_booster(name, open_):
    c = library(name); painted('Lifter', line, [(3.4, plain_steel), (36, cream), (38.6, poppy), (52.2, cream), (57.99, bare)])
    lathe('Lifter lip', [(7.17, .30), (7.17, 0), (6.95, 0), (6.95, .9), (.0005, .9)], [heat_gray], 160); fire(7, 4.7, .9, 2.2); fire(1, 0, .9, 2.2); heads([(q * math.cos(2 * math.pi * k / 90), q * math.sin(2 * math.pi * k / 90)) for q in (2.35, 6.7) for k in range(90)], T((0, 0, .9)) @ turned('X', 180), .035)
    for k in range(90): a = 4 * k; block('Skirt rib', (.16, .10, 2.7), plain_steel, place=skin_(a, 1.75), at=(0, .03, 0))
    for z in (3.4, 9.2, 15., 20.8, 26.6, 32.4, 42.0): joint(skin_, f, z, 132)
    for a in FINS: copy(lift_fin, turned('Z', a))
    brakes(lift_leaf, f, 24, 44.6, 50.2, [turned('Z', a + 45) for a in FINS], open_)
    hoop(f, 52.4, .5, .16, plain_steel); hoop(f, 54.2, .5, .16, plain_steel)
    for k in range(60): block('Collar rib', (.12, .16, 1.4), plain_steel, place=skin_(6 * k, 53.55), at=(0, .05, 0))
    for a in FINS: catch_pin(turned('Z', a) @ T((f(53.5) + .3, 0, 53.5)))
    channel(-112, 4.2, 43, skin_); channel(68, 4.2, 43, skin_)
    for a, z, w, h in ((-60, 6.4, 1.3, 1.7), (-70, 40.6, 1.0, 1.0), (-128, 40.6, 1.0, 1.0), (150, 6.4, 1.3, 1.7), (-52, 29.4, .9, .9)): hatch(a, z, w, h, skin_)
    for a in (-74, -94, 90, 110): port(a, 55.9, .22, skin_)
    plates('Top wall', [(4.64, 53.6), (4.64, 57.95)], bay_wall); ribs('Top ribs', 72, 53.8, 57.6, .10, -.10, dark_steel, 4.64); lathe('Top edge', [(4.81, 57.85), (4.81, 58), (4.58, 58), (4.58, 57.85)], plain_steel, 160); lathe('Top dome', [(4.64, 53.7), (3.9, 54.4), (2.4, 55.0), (.0005, 55.3)], dark_steel, 128)
    stacked('SPACE RACE', -87, 31.6, 2.2, 2.6, lifted(skin_), letter); flag(-60, 34.0, 1.3, lifted(skin_)); words('01', -87, 40.4, 1.5, letter, lifted(skin_), cut=.2)
    return c
lift_down, lift_brake = lifter_booster('lifter booster', 0), lifter_booster('lifter booster braking', 52)

DOOR = (-127.5, -52.5, 6.4, 15.4)
line = [(4.80, 0), (4.80, 2.2)] + smooth_line([(4.82, 3.2), (5.20, 11), (5.10, 20), (4.45, 29), (3.10, 37), (1.60, 43), (.28, 46.5)]); line = lined(line, *DOOR[2:]); f = wide_at(line); skin_ = wall_of(line); R = 5.2
lift_ship = library('lifter ship')
def ship_skin(cuts, door):
    """The ship's paint, in stretches, with the door left out."""
    low = line[0][1]
    for high, m in cuts: part = [(f(low), low)] + [p for p in line if low < p[1] < high] + [(f(high), high)]; plates('Ship', part, m, gap=door); low = high
ship_skin([(1.6, plain_steel), (4.2, poppy), (37.4, cream), (46.45, poppy)], DOOR); tail(4.8, 3.5, 4, 2.45, .95)
lathe('Nose collar', [(.40, 45.9), (.46, 46.2), (.30, 46.75), (.14, 46.9), (.10, 47.3), (.0005, 47.3)], plain_steel, 40); rod('Nose probe', (0, 0, 47.2), (0, 0, 50.2), .075, plain_steel); rod('Nose probe tip', (0, 0, 50.1), (0, 0, 50.7), .035, poppy)
for z in (4.2, 17.3, 28.6, 37.4): joint(skin_, f, z, 120)
for z, off in ((24.0, 0), (20.6, 7.5)): portholes(skin_, z, [15 * k + off for k in range(24)], .46)
thrusters(skin_, 31.2, (-145, -35, 35, 145)); thrusters(skin_, 3.0, (-145, -35, 35, 145)); channel(-34, 5.0, 17.0, skin_, .45, .2); channel(-146, 5.0, 17.0, skin_, .45, .2)
for a, z, w, h in ((-20, 10, .9, 1.3), (-160, 10, .9, 1.3), (-90, 34.4, .8, .8)): hatch(a, z, w, h, skin_)
lift_door, place_lift_door = cargo_door('lifter door', line, *DOOR, 118); emblem(-90, 10.9, 3.2, letter, cream, lifted(skin_))
lift_bay = cargo_bay('lifter bay', line, *DOOR, 16.8, [(i * 1.40, j * .98) for i in (-1, 1) for j in (-1, 1)])
def lifter_ship_at(at, open_=0.):
    copy(lift_ship, at); place_lift_door(at, open_)
    if open_: copy(lift_bay, at)
