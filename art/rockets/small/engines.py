"""The small engines, hanging from a plate at z = 0 and firing down: one for the first stage, and one with a long nozzle for the second."""
skin_black = paint('rocket black', '#161719', .42, edge=0, grain=.05, grain_size=260, coat=.06); steel_bell = paint('steel bell', '#968d85', .30, .85, edge=0, grain=.04, grain_size=40, wear=.15); steel_inside = paint('steel inside', '#4d4844', .42, .7, edge=0)
copper = paint('copper', '#b3683a', .35, .9, edge=0); white_paint = paint('rocket white paint', '#e3e3e0', .42, edge=0, grain=.05, grain_size=200, wear=.12); carbon_bell = paint('carbon bell', '#1a1b1d', .5, edge=0, grain=.12, grain_size=300)
line_red = paint('red line', '#c23a1c', .45, edge=0)

engine = library('engine')
contour = curve([(.052, -.085), (.066, -.120), (.098, -.180), (.136, -.275), (.166, -.385), (.188, -.505)], 6)
bell_of('Bell', [(p.x, p.y) for p in contour], .005, m=steel_bell); ring_pipe(-.500, .189, .0055, steel_bell); ring_pipe(-.165, .096, .013, steel_bell)
lathe('Chamber', [(.074, .01), (.074, -.045), (.052, -.085), (.056, -.105)], steel_bell, 40)
v, n = [], 72  # A cloth heat shield round the engine, with a wavy edge.
for ring_, (r, z) in enumerate(((.168, .004), (.166, -.012), (.130, -.030), (.074, -.052))): v += [((r + (.006 * math.cos(9 * 2 * math.pi * k / n) if ring_ < 2 else 0)) * math.cos(2 * math.pi * k / n), (r + (.006 * math.cos(9 * 2 * math.pi * k / n) if ring_ < 2 else 0)) * math.sin(2 * math.pi * k / n), z + (.004 * math.cos(9 * 2 * math.pi * k / n) if ring_ == 2 else 0)) for k in range(n)]
facing(thing('Heat cloth', v, [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(3) for k in range(n)], paint('heat cloth', '#a9a7a1', .85, edge=0, grain=.5, grain_size=90)))
heads([(.152 * math.cos(2 * math.pi * k / 9), .152 * math.sin(2 * math.pi * k / 9)) for k in range(9)], T((0, 0, -.018)) @ turned('X', 180), .006)
sweep('Feed pipe', curve([(.096, .02, -.165), (.128, .03, -.150), (.134, .035, -.095), (.115, .04, -.030), (.110, .04, .01)], 8), circle(.012, 14), steel_bell, up=(.2, .9, .1)); sweep('Igniter line', curve([(-.05, .03, -.09), (-.10, .05, -.075), (-.115, .055, .0)], 8), circle(.006, 10), copper, up=(.2, .9, .1))
for a in (120, 240): rod('Steering arm', (.115, 0, .01), (.070, 0, -.10), .009, alu, 12, place=turned('Z', a))

vacuum_engine = library('vacuum engine')
bell_of('Carbon nozzle', [(p.x, p.y) for p in curve([(.158, -.78), (.225, -.98), (.315, -1.30), (.385, -1.62), (.425, -1.88)], 8)], .006, m=carbon_bell); ring_pipe(-.785, .163, .016, alu)
bell_of('Short bell', [(p.x, p.y) for p in curve([(.052, -.44), (.066, -.49), (.110, -.60), (.158, -.77)], 8)], .006, m=steel_bell); ring_pipe(-.56, .100, .015, steel_bell)
lathe('Chamber', [(.0005, -.20), (.060, -.20), (.078, -.225), (.078, -.385), (.052, -.44)], steel_bell, 40); rod('Mount', (0, 0, .02), (0, 0, -.20), .035, titanium, 20)
for a, w in ((20, 0), (200, 1)):  # Two electric pumps, one for each propellant.
    q = turned('Z', a) @ T((.185, 0, -.19)); lathe('Pump motor', [(.0005, .16), (.062, .16), (.070, .15), (.070, -.03), (.058, -.045), (.058, -.075), (.080, -.085), (.080, -.135), (.05, -.15), (.0005, -.15)], [alu], 40, place=q)
    for k in range(9): ring = [(.0705 * math.cos(2 * math.pi * i / 40), .0705 * math.sin(2 * math.pi * i / 40), -.015 + .018 * k) for i in range(40)]; sweep('Pump fin', ring, circle(.0035, 6), titanium, closed=True, place=q)
    sweep('Pump pipe', curve([(.02, 0, -.15), (.0, .01, -.24), (-.05, .01, -.33), (-.095, .0, -.37)], 8), circle(.016, 14), steel_bell, up=(.1, .9, .1), place=q); sweep('Feed pipe', curve([(.0, 0, .16), (.01, .02, .22), (.05, .05, .24)], 8), circle(.020, 14), steel_bell, up=(.1, .9, .1), place=q)
    for k in range(3): cable([(.05, .03 * (k - 1), .15), (.10, .05 * (k - 1), .20), (.16, .07 * (k - 1), .22)], .005, tape, q)
for a in (110, 290): q = turned('Z', a); rod('Steering arm', (.34, 0, .02), (.082, 0, -.35), .014, alu, 14, place=q); rod('Steering sleeve', (.29, 0, -.05), (.17, 0, -.22), .022, titanium, 16, place=q)
