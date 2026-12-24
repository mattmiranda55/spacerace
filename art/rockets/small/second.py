"""The second stage, and the little kick stage that puts satellites exactly where they belong."""
second = library('second stage')
LOW_BAND, HIGH_BAND = .78, SECOND - .82
lathe('Skin', [(R - .034, -.002), (R - .006, -.002), (R, .006), (R, LOW_BAND)], white_paint, 192); lathe('Skin', [(R, LOW_BAND), (R, HIGH_BAND)], skin_black, 192); lathe('Skin', [(R, HIGH_BAND), (R, SECOND - .008), (R - .006, SECOND), (R - .030, SECOND), (R - .032, SECOND - .01), (R - .032, SECOND - .44)], white_paint, 192)
lathe('Lower dome', [(R - .034, .06), (.64, .0), (.40, -.02), (.0005, -.03)], silver, 96); lathe('Upper dome', [(R - .033, SECOND - .42), (.62, SECOND - .30), (.35, SECOND - .22), (.0005, SECOND - .19)], silver, 96); copy(vacuum_engine, UP)
for k in range(3): a = math.radians(120 * k + 70); block('Battery', (.24, .20, .30), white_paint, place=turned('Z', 120 * k + 70), r=.012, at=(.52, 0, -.14)); lathe('Gas bottle', [(.0005, -.32), (.07, -.30), (.105, -.24), (.112, -.16), (.112, .0)], copv, 32, place=T((.56 * math.cos(a + 1), .56 * math.sin(a + 1), -.01)))
for z in (LOW_BAND, HIGH_BAND): lathe('Joint', [(R + .0005, z - .010), (R + .0025, z), (R + .0005, z + .010)], dark_seam, 160)
for z in (.30, SECOND - .40): lathe('Red line', [(R + .0008, z - .008), (R + .0014, z), (R + .0008, z + .008)], line_red, 160)
words('SPACE RACE', -90, .43, .10, letter, body, spread=1.3, cut=.03); words('SPACE RACE', -90, SECOND - .27, .10, letter, body, spread=1.3, cut=.03)
studs([body(6 * k, z) for z in (.05, LOW_BAND - .05, HIGH_BAND + .05, SECOND - .05) for k in range(60)], .0075)
for a in (-60, 60, 180): latch(a, .07); latch(a, SECOND - .02)
PAINT = .002
def emblem(turn, z, size, on=body):
    """Our own mark: a planet with a ring round it, and a ship ahead on the ring."""
    def spot(x, y, lift): return on(turn + math.degrees(x / R), z + y) @ V((0, lift, 0))
    def disc(x, y, r, lift, m): thing('Emblem', [spot(x + r * q * math.cos(2 * math.pi * k / 48), y + r * q * math.sin(2 * math.pi * k / 48), lift) for q in (1, .75, .5, .25) for k in range(48)] + [spot(x, y, lift)], [(j * 48 + k, j * 48 + (k + 1) % 48, (j + 1) * 48 + (k + 1) % 48, (j + 1) * 48 + k) for j in range(3) for k in range(48)] + [(144 + k, 144 + (k + 1) % 48, 192) for k in range(48)], m).visible_shadow = False
    def arc(wide, lift, m):
        way = [math.radians(128 + 284 * k / 90) for k in range(91)]; v = []  # The ring passes behind the planet at the top, so it's left open there.
        for e in way:
            for r in (1 - wide, 1 + wide): x, y = size * .60 * r * math.cos(e), size * .19 * r * math.sin(e); v.append(spot(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), lift))
        thing('Emblem', v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(90)], m).visible_shadow = False
    disc(0, 0, size * .32, PAINT, chalk); arc(.17, PAINT * 1.4, skin_black); arc(.075, PAINT * 1.8, chalk); x, y = size * .60 * math.cos(-.75), size * .19 * math.sin(-.75); disc(x * math.cos(.42) - y * math.sin(.42), x * math.sin(.42) + y * math.cos(.42), size * .062, PAINT * 2.2, chalk)
emblem(-90, (LOW_BAND + HIGH_BAND) / 2, 1.05)

KICK, PLATE = .52, .50
kick = library('kick stage')
lathe('Kick body', [(.70, .0), (.735, .0), (.735, .05), (.70, .07), (.565, .40), (.565, KICK - .03), (.545, KICK - .03), (.545, .40), (.68, .06)], white_paint, 160, closed=True); lathe('Kick floor', [(.66, .12), (.0005, .12)], alu, 64)
lathe('Payload plate', [(PLATE, KICK - .035), (PLATE + .03, KICK - .025), (PLATE + .03, KICK - .004), (PLATE + .026, KICK), (.0005, KICK)], alu, 96); heads([(.09 * i, .09 * j) for i in range(-5, 6) for j in range(-5, 6) if math.hypot(i, j) * .09 < PLATE - .03], T((0, 0, KICK)), .008, dark_seam)
cone = lambda turn, z: frame(((.735 - (z - .05) * .43) * math.cos(math.radians(turn)), (.735 - (z - .05) * .43) * math.sin(math.radians(turn)), z), (math.cos(math.radians(turn)), math.sin(math.radians(turn)), .43))
for k in range(9):
    a = 40 * k + 10; q = cone(a, .22)
    if k % 3 == 0:
        block('Thruster block', (.10, .05, .10), titanium, place=q, r=.012, at=(0, .02, 0))
        for d in ((-1, .3, 0), (1, .3, 0), (0, 1, 0)): m = V(d).to_track_quat('Z', 'Y').to_matrix().to_4x4(); m.translation = V((d[0] * .05, .045, 0)); lathe('Thruster', [(.010, .0), (.012, .012), (.020, .034), (.017, .034), (.008, .012), (.0005, .012)], steel_bell, 20, place=q @ m)
    elif k % 3 == 1: sheet('Cells', .30, .24, cells, q @ turned('X', -90) @ T((0, 0, .004)))
    else:
        for i in (-1, 0, 1):
            for j in (-1, 0, 1): lathe('Hole', [(.014, .0035), (.0005, .0035)], dark_seam, 16, place=q @ T((i * .065, 0, j * .075)) @ LAID)
nozzle(T((0, 0, .04)) @ turned('X', 180), .075)
for k in range(4): a = math.radians(90 * k + 45); lathe('Kick tank', [(.15 * math.cos(math.pi * (j / 16 - .5)) + .0004, .15 * math.sin(math.pi * (j / 16 - .5))) for j in range(17)], gold if k % 2 else copv, 40, place=T((.34 * math.cos(a), .34 * math.sin(a), .10)))

pair = library('satellite pair')
for a in (0, 180): copy(bpy.data.collections['Satellite slab packed'], turned('Z', a) @ frame((0, -.17, .84), (0, -1, 0)) @ turned('X', -90))
for x in (-.31, .31): block('Holder', (.09, .52, .07), alu, r=.008, at=(x, 0, .045)); rod('Holder post', (x, 0, .0), (x, 0, 1.45), .022, titanium, 16)
