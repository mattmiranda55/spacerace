"""The carriage that climbs the tower, its two catch arms, and the fuel arm for the ship. The arms' rails are at z = 0 here."""
PINS = 53.04  # The underside of the catch pins, above the booster's base.
LONG, PIVOT, APART = 21.0, 16.0, 6.0  # How long an arm is, how far out it hinges, and how far each stands from the middle.
arm = library('arm'); n = 7; under = [-(5.6 - 4.1 * k / n) for k in range(n + 1)]; along = [-LONG * k / n for k in range(n + 1)]
for y in (-.42, .42): beam((.2, y, -1.05), (-LONG, y, -1.05), .42, cream)
beam((.2, 0, under[0]), (-LONG, 0, under[-1]), .52, cream)
for k in range(n + 1):
    beam((along[k], -.42, -1.05), (along[k], .42, -1.05), .24, cream)
    for y in (-.42, .42):
        beam((along[k], y, -1.05), (along[k], 0, under[k]), .24, cream)
        if k < n: beam((along[k], y, -1.05), (along[k + 1], 0, under[k + 1]), .20, cream)
    block('Arm joint', (.9, .60, .7), cream, at=(along[k], 0, under[k]), r=.05)
RAIL = (-7.5, -LONG)
block('Catch rail', (RAIL[0] - RAIL[1], .92, .26), plain_steel, at=(sum(RAIL) / 2, 0, -.21), r=.03); block('Rail pad', (RAIL[0] - RAIL[1] - .3, .70, .08), rubber, at=(sum(RAIL) / 2, 0, -.04), r=.02)
for k in range(12):  # Springs that take the weight as the pins come down.
    x = RAIL[0] - .6 - (RAIL[0] - RAIL[1] - 1.2) * k / 11
    for y in (-.24, .24): lathe('Spring', [(.13, -.86), (.13, -.62), (.20, -.62), (.20, -.34), (.0005, -.34)], mount_gray, 20, place=T((x, y, 0))); [ring_pipe(-.80 + .07 * j, .15, .025, poppy, T((x, y, 0))) for j in range(3)]
for x in (RAIL[0], RAIL[1]): block('Rail stop', (.34, 1.3, 1.0), poppy, at=(x, 0, .12), r=.05)
block('Arm tip', (.9, 1.7, 1.5), poppy, at=(-LONG - .2, 0, -1.2), r=.12); block('Tip lamp', (.05, .8, .4), lamp_white, at=(-LONG - .66, 0, -1.0))
for x in (-2.0, -4.6): block('Arm band', (.5, 1.32, .46), poppy, at=(x, 0, -1.05), r=.03)
for z in (-1.05, -5.4): lathe('Hinge barrel', [(.0005, .5), (.78, .5), (.78, -.5), (.0005, -.5)], mount_gray, 40, place=T((0, 0, z)))
boxes('Arm walk', [(-LONG / 2 + 2.6, 0, -.80, LONG * .34, .60, .05)], grate, T((6.0, 0, 0)))

frame_ = library('carriage'); xs = 17.7
for s in (-1, 1):
    beam((xs, s * 6.3, 3.4), (xs, s * 6.3, -9.6), .95, mount_gray)
    for z in (2.6, -8.8):
        block('Shoe', (1.9, 1.5, 1.5), mount_gray, at=(xs + .6, s * 5.3, z), r=.10)
        for e in (-.5, .5): lathe('Roller', [(.0005, .3), (.42, .3), (.46, .24), (.46, -.24), (.42, -.3), (.0005, -.3)], plain_steel, 32, place=T((xs + .25, s * 4.5, z + e)) @ turned('X', 90))
    for z in (-1.05, -5.4): prism('Hinge lug', [(xs + .3, s * 6.8), (xs + .3, s * 5.0), (PIVOT - .7, s * (APART - .75)), (PIVOT - .7, s * (APART + .75))], -.22, .22, mount_gray, place=T((0, 0, z + .75)) @ turned('X', -90) @ Matrix.Diagonal((1, 1, -1, 1))); prism('Hinge lug', [(xs + .3, s * 6.8), (xs + .3, s * 5.0), (PIVOT - .7, s * (APART - .75)), (PIVOT - .7, s * (APART + .75))], -.22, .22, mount_gray, place=T((0, 0, z - .75)) @ turned('X', -90) @ Matrix.Diagonal((1, 1, -1, 1)))
    rod('Hinge pin', (PIVOT, s * APART, 0), (PIVOT, s * APART, -6.5), .34, plain_steel, 28); block('Ram seat', (1.0, 1.0, 1.2), mount_gray, at=(xs - .5, s * 1.3, -3.2), r=.06)
for z in (2.9, -3.2, -9.1): beam((xs, -6.3, z), (xs, 6.3, z), .75, mount_gray)
for a, b in ((2.9, -3.2), (-3.2, -9.1)): beam((xs, -5.9, a), (xs, 5.9, b), .32, mount_gray); beam((xs, 5.9, a), (xs, -5.9, b), .32, mount_gray)
boxes('Carriage walk', [(xs - .95, 0, 3.35, 1.3, 11.0, .08)], grate); railing((xs - 1.55, -5.5, 3.4), (xs - 1.55, 5.5, 3.4), mount_gray)
for y in (-2.6, -2.2, 2.2, 2.6): block('Cable clamp', (.4, .3, .7), plain_steel, at=(xs, y, 3.5), r=.03)

fuel_arm = library('fuel arm')  # A covered boom with hoses, hinged at its tower end. It points along -x.
REACH = 18.6
for y in (-.8, .8):
    for z in (-1.1, 1.1): beam((0, y, z), (-REACH + 1.5, y, z), .20, poppy)
for k in range(9):
    x, w = -2.1 * k, -2.1 * (k + 1)
    for y in (-.8, .8): beam((x, y, -1.1), (x, y, 1.1), .14, poppy); beam((x, y, -1.1 if k % 2 else 1.1), (max(w, -REACH + 1.5), y, 1.1 if k % 2 else -1.1), .12, poppy)
    beam((x, -.8, -1.1), (x, .8, -1.1), .14, poppy)
for y, z, r in ((-.4, -.75, .20), (.1, -.75, .20), (.5, -.80, .13), (-.1, -.30, .14)): rod('Hose', (0, y, z), (-REACH + 1.5, y, z), r, plain_steel if y != .5 else pipe_blue, 20)
block('Hood', (1.9, 2.1, 2.7), cream, at=(-REACH + .95, 0, 0), r=.16); block('Hood band', (1.94, 2.14, .3), poppy, at=(-REACH + .95, 0, .8), r=.05); block('Hood seal', (.3, 1.6, 2.1), rubber, at=(-REACH - .05, 0, 0), r=.08); rod('Boom hinge', (0, 0, -1.6), (0, 0, 1.6), .34, mount_gray, 28)
def work_the_tower(name, held, open_, away):
    """The tower with its carriage set to hold a booster that high off the pad. open_ is how far the arms swing out, and away how far the fuel arm has swung back, both in degrees."""
    c = library(name); copy(tower, UP); z = PINS + held; copy(frame_, T((0, 0, z)))
    for s in (-1, 1):
        q = T((PIVOT, s * APART, z)) @ turned('Z', -s * open_); copy(arm, q); a, b = V((xs - .8, s * 1.3, z - 3.2)), q @ V((-4.5, -s * .1, -3.2)); m = a.lerp(b, .55); rod('Swing ram', a, m, .24, plain_steel, 24); rod('Swing ram', m, b, .14, alu, 20); block('Ram eye', (.6, .6, .6), mount_gray, at=tuple(b), r=.08)
    for y in (-2.6, -2.2, 2.2, 2.6): rod('Lift cable', (xs, y, z + 3.6), (xs, y, TOP - 1.0), .055, wire, 8)
    root = V((X - 1.5, -7.2, 60.6)); aim = V((3.75, -3.95, 60.6)) - root; copy(fuel_arm, T(root) @ turned('Z', math.degrees(math.atan2(-aim.y, -aim.x)) + away))  # It swings to the side where it misses the ship's wings.
    for e in (-1.4, 1.4): prism('Boom bracket', [(X - 2.4, -HALF), (X - .6, -HALF), (X - 1.0, -7.6), (X - 2.0, -7.6)], -.16, .16, poppy, place=T((0, 0, 60.6 + e)) @ turned('X', -90) @ Matrix.Diagonal((1, 1, -1, 1)))
    return c
