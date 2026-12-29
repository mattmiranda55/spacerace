"""The heavy lifter: a tapered booster with sixteen engines, and a round-nosed ship of the same width as the booster's top. The ship has wings, to fall belly first."""
FINS, SIDES = (0, 90, 180, 270), (0, 180)  # Where the booster's fins sit round the body. The catch pins and the ship's wings and nose fins line up with the two at SIDES, and the tower's arms come in there.
line = [(7.15, 0)] + smooth_line([(7.10, 1.5), (6.50, 13), (5.60, 30), (5.00, 45), (4.80, 54)]) + [(4.80, 58)]; f = wide_at(line); skin_ = wall_of(line); R = 5.4; LIFT_TOP = 58.
lift_fin = steer_fin('lifter fin', f, 12.2, 23.5, 11.0, 4.2); lift_leaf = leaf('lifter brake', f, 24, 44.6, 50.2)
def lifter_booster(name, open_):
    c = library(name); painted('Lifter', line, [(3.4, plain_steel), (36, cream), (38.6, poppy), (52.2, cream), (54.72, bare)])
    lathe('Lifter lip', [(7.17, .30), (7.17, 0), (6.95, 0), (6.95, .9), (.0005, .9)], [heat_gray], 160); fire(10, 5.4, .9, 2.0); fire(5, 2.7, .9, 2.0); fire(1, 0, .9, 2.0); heads([(q * math.cos(2 * math.pi * k / 90), q * math.sin(2 * math.pi * k / 90)) for q in (6.84,) for k in range(90)], T((0, 0, .9)) @ turned('X', 180), .035)
    for k in range(90): a = 4 * k; block('Skirt rib', (.16, .10, 2.7), plain_steel, place=skin_(a, 1.75), at=(0, .03, 0))
    for z in (3.4, 9.2, 15., 20.8, 26.6, 32.4, 42.0): joint(skin_, f, z, 132)
    for a in FINS: copy(lift_fin, turned('Z', a))
    brakes(lift_leaf, f, 24, 44.6, 50.2, [turned('Z', a + 45) for a in FINS], open_)
    hoop(f, 52.4, .5, .16, plain_steel); hoop(f, 54.2, .5, .16, plain_steel)
    for k in range(60): block('Collar rib', (.12, .16, 1.4), plain_steel, place=skin_(6 * k, 53.55), at=(0, .05, 0))
    for a in SIDES: catch_pin(turned('Z', a) @ T((f(53.5) + .3, 0, 53.5)))
    channel(-45, 4.2, 43, skin_); channel(135, 4.2, 43, skin_)
    for a, z, w, h in ((-162, 6.4, 1.3, 1.7), (-152, 40.6, 1.0, 1.0), (-94, 40.6, 1.0, 1.0), (-12, 6.4, 1.3, 1.7), (-170, 29.4, .9, .9)): hatch(a, z, w, h, skin_)
    hot_ring(4.8, 54.72, 58)
    stacked('SPACE RACE', -135, 31.6, 2.2, 2.6, lifted(skin_), letter); flag(-162, 34.0, 1.3, lifted(skin_)); words('01', -135, 40.4, 1.5, letter, lifted(skin_), cut=.2)
    return c
lift_down, lift_brake = lifter_booster('lifter booster', 0), lifter_booster('lifter booster braking', 52)

WINDOWS, BIG = ((-90, 22.9),), [(a, 25.6) for a in (-129.375, -90, -50.625)]  # A round one on the main floor, and three big ones at the seats on the deck above it. art/ship-cabin/room.py has the same.
CREW_DOOR = (-24.375, 22.32, 1.10, 1.96, .30, 4.42)  # The crew's way in, on the main floor: its angle, its height, how wide, tall and round it is, and the radius its width is measured at. room.py has the same.
JETS = [(a, 32.2) for a in (-146.25, -33.75, 33.75, 146.25)] + [(a, 4.9) for a in (-110.625, -69.375, 48.75, 131.25)]  # Where the steering jets sit. Angles fall on the skin's own lines.
DOOR = (-127.5, -52.5, 6.0, 17.0); SLOTS = [(-166.875, -13.125, 5.82, 6.0), (-166.875, -13.125, 17.0, 17.18)]  # The door's two halves slide in a slot along its lower and upper edge. bay.py builds them.
line = [(4.8, 0), (4.8, 28)] + smooth_line([(4.8, 28.8), (4.57, 32.5), (3.58, 36.6), (1.98, 39.1), (.1, 40)]); line = lined(line, *DOOR[2:], 5.82, 17.18, *[z + e for z in (32.2, 4.9) for e in (-.5, .5)], *window_gap(0, 25.6, 1.42)[2:], *door_gap(0, CREW_DOOR[1], CREW_DOOR[3])[2:]); f = wide_at(line); skin_ = wall_of(line); R = 4.8
ship_wing, ship_nose_fin = steer_fin('ship wing', f, 11.4, 17.5, 5.4, .5, 1.9), steer_fin('ship nose fin', f, 7.4, 35.4, 32.6, 29.4, 1.0)  # The door is at -90, on the ship's back, and its belly is at 90.
lift_ship = library('lifter ship'); ship_skin([(2.6, plain_steel), (18.6, cream), (20.8, poppy), (39.95, cream)], [DOOR] + SLOTS + [jet_gap(*j) for j in JETS] + [window_gap(a, z, 1.42) for a, z in BIG] + [door_gap(*CREW_DOOR[:2], CREW_DOOR[3])]); tail(4.8, 3.5, 4, 2.45, .95)
for z in (2.6, 18.6, 24.25, 30.6): joint(skin_, f, z, 120)
for a in SIDES: copy(ship_wing, turned('Z', a)); copy(ship_nose_fin, turned('Z', a))
for a, z in WINDOWS: portholes(skin_, z, [a], .62)
for a, z in BIG: crew_window(f, a, z, 2.30, 1.42, .30, 4.42)
crew_window(f, *CREW_DOOR, door=True)
thrusters(f, skin_, JETS); channel(-9.6, 4.4, 17.8, skin_, .36, .2); channel(-170.4, 4.4, 17.8, skin_, .36, .2)
for a, z, w, h in ((20, 10, .9, 1.3), (160, 10, .9, 1.3), (-90, 34.6, .8, .8)): hatch(a, z, w, h, skin_)
lathe('Nose cap', [(.62, 39.6), (.65, 39.85), (.38, 40.1), (.0005, 40.2)], plain_steel, 40)
lift_door, place_lift_door = cargo_door('lifter door', line, *DOOR, 118); emblem(-90, 11.5, 3.1, letter, cream, lifted(skin_))
lift_bay = cargo_bay('lifter bay', line, *DOOR, 18.4, [(i * 1.40, j * .98) for i in (-1, 1) for j in (-1, 1)])
ship_door = crew_door('lifter crew door', f, *CREW_DOOR)
def lifter_ship_at(at, open_=0., boarding=False):
    copy(lift_ship, at); boarding or copy(ship_door, at); place_lift_door(at, open_)
    if open_: copy(lift_bay, at)
