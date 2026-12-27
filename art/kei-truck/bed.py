"""The bed: a ribbed floor, three sides that fold down, and the guard behind the cab. The sides are pieces of their own that turn at their lower edge."""
X0, X1, FLOOR, RAIL = -.665, -2.90, .725, 1.030  # Front end, back end, and the heights of the floor and of the top of the sides.
bed = piece('bed'); n = 15; line = []
for k in range(n):  # The floor's ribs run front to back.
    a, b = -.705 + 1.41 * k / n, -.705 + 1.41 * (k + 1) / n; m_ = a + (b - a) * .30; line += [(a, FLOOR), (m_, FLOOR), (m_ + .008, FLOOR - .009), (b - .008, FLOOR - .009)]
line += [(.705, FLOOR), (.705, FLOOR - .03), (-.705, FLOOR - .03)]
FLIP = Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))  # Pushes an outline in (y, z) along x.
prism('Bed floor', line, X1 + .02, X0 + .015, bed_white, place=FLIP, smooth=20)
for s in (-1, 1):
    prism('Bed sill', [(s * .690, .640), (s * .690, FLOOR), (s * .738, FLOOR), (s * .744, .715), (s * .744, .655), (s * .735, .640)], X1, X0 + .03, bed_white, place=FLIP)
prism('Bed end', [(X1 - .004, .640), (X1 - .004, FLOOR), (X1 + .05, FLOOR), (X1 + .05, .640)], -.744, .744, bed_white)
PRESSED = [(0, 0), (.006, .006), (.006, .022), (.016, .031), (.016, .192), (.006, .204), (.006, .262), (.014, .270), (.014, .292), (-.022, .292), (-.022, .270), (-.012, .262), (-.012, .006), (-.008, 0)]  # A side's shape from its end: how far out and how high.
def gate(name, long, place, latch):
    """One side of the bed, long along x, with its outside toward -y and its hinge line at z = 0."""
    piece(name); prism('Gate', [(-a, b) for a, b in PRESSED], -long / 2, long / 2, bed_white, place=place @ FLIP, smooth=25)
    for e in (-1, 1): block('Gate end', (.016, .034, .286), bed_white, place=place, at=(e * (long / 2 - .008), .003, .146), r=.002)
    prism('Gate rubber', [(-.020, .286), (-.021, .306), (-.013, .313), (.022, .313), (.028, .306), (.028, .286)], -long / 2 - .002, long / 2 + .002, rubber, place=place @ FLIP); hooks = max(2, round(long / .55))
    for k in range(hooks): x = -long / 2 + long * (k + .5) / hooks; sweep('Rope hook', [place @ V((x, y, z)) for y, z in rounded([V((-.010, .255)), V((-.030, .246)), V((-.030, .222)), V((-.022, .216))], .008, 4, closed=False)], circle(.0045, 10), bed_white, up=tuple(place.col[0].xyz))
    for k in range(3 if long > 1.6 else 2):
        x = -long / 2 + long * (k + .5) / (3 if long > 1.6 else 2); rod('Hinge', place @ V((x - .055, -.010, -.004)), place @ V((x + .055, -.010, -.004)), .0095, frame_gray, 14)
        for e in (-.03, .03): block('Hinge leaf', (.045, .006, .044), bed_white, place=place, at=(x + e, -.011, .020 if e > 0 else -.026), r=.002)
    for e in latch:  # A latch at each end holds the corner shut.
        x = e * (long / 2 - .075); block('Latch plate', (.110, .008, .040), frame_gray, place=place, at=(x, -.017, .232), r=.003); rod('Latch bar', place @ V((x - e * .055, -.026, .232)), place @ V((x + e * .072, -.026, .232)), .0075, metal, 14); block('Latch lever', (.060, .010, .016), metal, place=place, at=(x - e * .022, -.031, .222), r=.003)
MIDDLE, LONG = (X0 + X1) / 2, X0 - X1
gate('gate right', LONG, T((MIDDLE, -.728, FLOOR + .004)), (-1, 1)); gate('gate left', LONG, T((MIDDLE, .728, FLOOR + .004)) @ turned('Z', 180), (-1, 1)); gate('gate back', 1.43, T((X1 + .012, 0, FLOOR + .004)) @ turned('Z', -90), (-1, 1))
for s, side in ((1, 'left'), (-1, 'right')):  # The cab's stripe carries on over the sides.
    INTO = bpy.data.collections[KIND + 'gate ' + side]; y = s * (.728 + .0172); thing('Stripe', [(X1 + .03, y, STRIPE[0]), (X0 - .02, y, STRIPE[0]), (X0 - .02, y, STRIPE[1]), (X1 + .03, y, STRIPE[1])], [(0, 1, 2, 3)], red, smooth=0)
INTO = bpy.data.collections[KIND + 'gate back']; letters('SPACE RACE', .098, navy, lambda u, v: V((X1 + .012 - .0175, -u, FLOOR + .137 + v)), 1.35)

piece('guard'); GX = -.628
for s in (-1, 1):
    way = rounded([V((GX, s * .700, FLOOR - .05)), V((GX, s * .700, 1.20)), V((GX, s * .625, 1.835)), V((GX, s * .560, 1.905))], [.1, .5, .10, .1], 10, closed=False); sweep('Guard post', way, circle(.019, 18), bed_white, up=(1, 0, 0)); rod('Guard bar', (GX, s * .225, 1.20), (GX, s * .215, 1.862), .013, bed_white, 16); block('Guard foot', (.05, .07, .10), bed_white, at=(GX, s * .700, FLOOR - .03), r=.006)
rod('Guard top', (GX, -.612, 1.862), (GX, .612, 1.862), .017, bed_white, 18); rod('Guard middle', (GX, -.698, 1.205), (GX, .698, 1.205), .015, bed_white, 18)
ribs = []  # A pressed panel keeps loads off the cab.
for k in range(12): a = -.685 + 1.37 * k / 12; w = 1.37 / 12; ribs += [(a, GX + .010), (a + w * .40, GX + .010), (a + w * .52, GX - .006), (a + w * .88, GX - .006)]
back_ = [(y, x + .003) for y, x in ribs + [(.685, GX + .010)]][::-1]; o = facing(thing('Guard panel', [(x, y, z) for z in (FLOOR, 1.205) for y, x in ribs + [(.685, GX + .010)] + back_], (lambda c: [tuple(range(c))[::-1], tuple(range(c, 2 * c))] + [(k, (k + 1) % c, (k + 1) % c + c, k + c) for k in range(c)])(2 * len(back_)), bed_white, smooth=25))
