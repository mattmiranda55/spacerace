"""Slab satellites packed round a column, two rings high. One has let go and opened its wing."""
def slab(name, fold):
    """x is across the slab, y is up it, z is the side with the antennas. The wing packs behind it."""
    c = library(name); w, h, t = .86, 1.50, .17
    block('Slab', (w - .012, h - .012, t - .02), hull, r=.010, at=(0, 0, t / 2))
    for i in (-1, 1): block('Slab rail', (.024, h, t), alu, r=.004, at=(i * (w / 2 - .012), 0, t / 2)); block('Slab rail', (w, .024, t), alu, r=.004, at=(0, i * (h / 2 - .012), t / 2))
    for y in (-.485, 0, .485): tile(.78, .455, .020, tiles_gray, T((0, y, t)), gray)
    for i in (-1, 1):
        edge = frame((i * w / 2, 0, t / 2), (i, 0, 0)) @ turned('X', -90)  # Its y points along the slab's z.
        for x, size, m in ((-.50, .26, silver), (-.12, .30, gray), (.26, .22, gold), (.54, .18, white)): unit(size, .10, .014, m, edge @ T((x, 0, 0)), False); heads(edge_spots(size - .02, .085, .09), edge @ T((x, 0, .014)), .0035)
        for j in (-1, 1): block('Clamp foot', (.05, .10, .06), alu, r=.005, at=(i * (w / 2 - .06), j * (h / 2 - .16), -.150)); rod('Clamp pin', (i * (w / 2 - .06), j * (h / 2 - .16), 0), (i * (w / 2 - .06), j * (h / 2 - .16), -.15), .012, alu, 12)
    end = frame((0, h / 2, t / 2), (0, 1, 0)) @ turned('X', -90); laser(end @ T((-.26, 0, 0)), .046, 60, 90); tracker(end @ T((.02, 0, 0)), .024); unit(.20, .10, .030, gold, end @ T((.27, 0, 0)))
    ion_drive(frame((0, -h / 2, t / 2), (0, -1, 0)) @ turned('X', -90), .052)
    for k, (x, z, a) in enumerate(folded([.80] * 6, -90, .018, fold)): q = T((w / 2 - .03, 0, -.024 + z)) @ T((x, 0, 0)) @ Matrix.Rotation(-a, 4, 'Y'); truss(.80, .50, 1.34, q, .0075) if k == 0 else panel(.80, 1.40, q, .012)
    return c
packed, let_go = slab('slab packed', 0.), slab('slab open', FOLD)
piece('ring')
COUNT, BASE, AWAY = 10, .52, 1.33
lathe('Cone', [(1.18, 0), (1.22, 0), (1.22, .03), (1.17, .04), (.80, .40), (.80, .46), (.74, .46)], gold, 128); lathe('Cone edge', [(1.225, 0), (1.225, .034), (1.16, .046), (1.15, .0)], alu, 128); lathe('Cone top', [(.86, .44), (.86, .47), (.0005, .47)], alu, 96)
lathe('Column', [(.70, .47), (.70, BASE + 3.14), (.66, BASE + 3.17), (.0005, BASE + 3.17)], hull, 128)
for level in range(2):
    for y in (.16, 1.34):
        z = BASE + 1.56 * level + y; lathe('Column ring', [(.70, z - .045), (.755, z - .038), (.755, z + .038), (.70, z + .045)], alu, 128)
    for k in range(COUNT):
        a = 360 / COUNT * (k + .5 * level); arm = turned('Z', a)
        for y in (.16, 1.34):
            z = BASE + 1.56 * level + y
            for j in (-1, 1): block('Arm', (.40, .045, .050), alu, place=arm, r=.005, at=(.93, j * .27, z))
            block('Arm plate', (.030, .70, .075), alu, place=arm, r=.006, at=(1.135, 0, z))
        spot = arm @ frame((AWAY, 0, BASE + 1.56 * level + .76), (1, 0, 0)) @ turned('X', -90)
        if (level, k) == (1, 7): continue
        copy(packed, spot)
piece('ring slab')
copy(let_go, frame((2.75, .55, 2.75), (.12, -.95, .26)) @ turned('X', -90) @ turned('Z', 172))
