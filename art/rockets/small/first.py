"""The first stage: a section with nine engines and the batteries that drive their pumps, then the tanks and the open interstage. Each is drawn from its own joint so they can be pulled apart."""
RING, LETTERS = .555, 9.9  # How far out the eight outer engines sit, and where the name starts.
def latch(turn, z, on=body):
    """One of the small white fittings that hold two sections together."""
    q = on(turn, z); block('Latch', (.055, .030, .115), white_paint, place=q, r=.010, at=(0, .010, -.05)); rod('Latch pin', (0, .012, -.10), (0, .012, .035), .012, alu, 12, place=q)

pack = library('power pack')
copy(engine, turned('Z', 22.5))
for k in range(8): copy(engine, turned('Z', 45 * k) @ T((RING, 0, 0)))
lathe('Base', [(.0005, .0), (R - .035, .0), (R - .012, .008), (R, .03), (R, PACK - .012), (R - .008, PACK), (R - .035, PACK), (R - .035, .30), (.0005, .30)], skin_black, 192)
lathe('Base ring', [(R + .0015, .055), (R + .0025, .062), (R + .0015, .069)], dark_seam, 160); lathe('Pack ring', [(R + .002, PACK - .034), (R + .005, PACK - .028), (R + .005, PACK - .006), (R - .002, PACK + .001), (R - .034, PACK + .001)], paint('brass', '#a08a55', .4, .8, edge=0), 192)
studs([body(5 * k, z) for z in (.10, .52, 1.62) for k in range(72)], .0075); studs([body(45 * k + 9, .16 + .068 * j) for k in range(8) for j in range(21)], .0075)
for a in (-45, 45, 135, 225): slab_on(a, 1.07, .30, .40, .006, skin_black); studs([body(a, 1.07) @ T((x, .006, y)) for x in (-.13, .13) for y in (-.17, -.06, .06, .17)], .007)
for a in (-125, 55): slab_on(a, .82, .15, .20, .012, alu, r=.03); lathe('Fill port', [(.036, .010), (.036, .024), (.022, .026), (.020, .014), (.0005, .014)], dark_seam, 24, place=body(a, .85) @ LAID)
flag(-88, 1.17, .30, body)
for k in range(9):  # What shows from above: batteries, copper leads and the propellant pipes.
    q = turned('Z', 40 * k + 8); block('Battery', (.17, .30, .62), alu if k % 3 else white_paint, place=q, r=.015, at=(.655, 0, 1.52)); block('Battery lid', (.12, .24, .03), dark_seam, place=q, r=.006, at=(.655, 0, 1.845))
    sweep('Lead', curve([(.62, .05, 1.85), (.55, .08, 1.98), (.40, .04, 1.90), (.30, .02, 1.60), (.34, .0, 1.1)], 8), circle(.014, 10), copper, up=(.1, .9, .1), place=q)
lathe('Pack floor', [(R - .036, 1.16), (.0005, 1.16)], hull, 96); rod('Main pipe', (0, 0, 1.1), (0, 0, 2.06), .085, titanium, 32); lathe('Manifold', [(.0005, 1.50), (.17, 1.48), (.20, 1.40), (.20, 1.30), (.17, 1.22), (.0005, 1.20)], titanium, 48)

TANK_TOP, WHITE = FIRST - 2.35, .62
first = library('first stage')
lathe('Skin', [(R - .03, .004), (R - .006, .004), (R, .010), (R, WHITE)], white_paint, 192); lathe('Skin', [(R, WHITE), (R, FIRST - .008), (R - .006, FIRST), (R - .034, FIRST), (R - .036, FIRST - .01), (R - .036, TANK_TOP)], skin_black, 192); lathe('Tank dome', [(R - .036, TANK_TOP + .02), (.66, TANK_TOP + .14), (.42, TANK_TOP + .26), (.18, TANK_TOP + .31), (.0005, TANK_TOP + .32)], silver, 96)
lathe('Red line', [(R + .0008, .30), (R + .0014, .308), (R + .0008, .316)], line_red, 160); words('SPACE RACE', -90, .43, .10, letter, body, spread=1.3, cut=.03)
for z in (WHITE, 6.6, TANK_TOP - .1): lathe('Joint', [(R + .0005, z - .010), (R + .0025, z), (R + .0005, z + .010)], dark_seam if z == WHITE else hull, 160)
studs([body(6 * k, z) for z in (.05, WHITE - .05, TANK_TOP, FIRST - .06) for k in range(60)], .0075)
for k in range(10): prism('Slot', round_rect(.16, .022, .010), -.01, .0022, dark_seam, place=body(-52 + 180 * (k // 5) + 10 * (k % 5), FIRST - 1.85))
for a in (-150, 30): sweep('Raceway', [body(a, z).translation for z in (WHITE + .10, TANK_TOP - .25)], [(-.045, -.01), (-.045, .014), (-.030, .024), (.030, .024), (.045, .014), (.045, -.01)], skin_black, up=body(a, 0).col[1].xyz)
for a in (-150, 30):
    for z in (WHITE + .10, TANK_TOP - .25): lathe('Raceway end', [(.0005, .030), (.04, .024), (.056, -.01)], skin_black, 24, place=body(a, z) @ LAID @ Matrix.Diagonal((1, 1.7, 1, 1)))
for a in (-60, 60, 180): latch(a, FIRST - .02); latch(a, .06)
stacked('SPACE RACE', -90, LETTERS, .62, .74, body, chalk)
for a, z in ((-35, 2.2), (-35, 11.6), (140, 6.0)): lathe('Vent', [(.030, -.004), (.030, .010), (.024, .012), (.020, .006), (.0005, .006)], alu, 24, place=body(a, z) @ LAID)
