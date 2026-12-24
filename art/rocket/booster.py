"""The booster: nine engines, tanks, and the black interstage that the upper stage's engine hangs in."""
RING = 1.58  # How far out the eight outer engines sit.
booster = library('booster body')
copy(engine, turned('Z', 22.5))
for k in range(8): copy(engine, turned('Z', 45 * k) @ T((RING, 0, 0)))
lathe('Base plate', [(.0005, .0), (2.06, .0), (2.16, .05), (2.28, .24), (R, .34), (R, .40)], heat_gray, 192)
v, f = [], []
for k in range(8):  # Plates between the engines, with a gap around each.
    a0, a1 = 45 * k + 1.6, 45 * k + 43.4; n = len(v); steps = [math.radians(a0 + (a1 - a0) * j / 10) for j in range(11)]
    v += [(r * math.cos(a), r * math.sin(a), z) for z in (-.022, .01) for r in (.62, 2.04) for a in steps]; f += [(n + j, n + j + 1, n + 12 + j, n + 11 + j) for j in range(10)] + [(n + j, n + j + 1, n + 23 + j, n + 22 + j) for j in range(10)] + [(n + 11 + j, n + 12 + j, n + 34 + j, n + 33 + j) for j in range(10)] + [(n, n + 11, n + 33, n + 22), (n + 10, n + 21, n + 43, n + 32)]
facing(thing('Base plates', v, f, heat_gray, smooth=0))
for k in range(8): block('Base beam', (1.36, .075, .10), titanium, place=turned('Z', 45 * k + 22.5), r=.012, at=(1.36, 0, -.045)); heads([(.75 + .14 * j, i * .13) for j in range(10) for i in (-1, 1)], turned('Z', 45 * k + 22.5) @ T((0, 0, -.022)) @ turned('X', 180), .014)
lathe('Engine section', [(R, .40), (R + .006, .41), (R + .006, 2.72), (R, 2.74)], composite, 192); band(.42, .13, titanium, .03); band(2.60, .16, composite, .035)
for k in range(8):
    a = 45 * k + 22.5; trace([(a - 11, .72), (a + 11, .72), (a + 11, 2.40), (a - 11, 2.40)], 'Door seam', [(-.010, -.002), (.010, -.002), (.010, .004), (-.010, .004)], dark_seam, body, .007, True)
    studs([body(a + i * 9.6, .84 + .145 * j) @ T((0, .007, 0)) for i in (-1, 1) for j in range(11)], .016)
for k in range(4):  # Where the pad holds the rocket down.
    q = body(45 + 90 * k, .62); block('Hold-down', (.50, .20, .42), titanium, place=q, r=.04, at=(0, .06, 0)); lathe('Hold-down socket', [(.13, .165), (.12, .175), (.09, .175), (.085, .10), (.0005, .10)], dark_seam, 32, place=q @ LAID)

lathe('Tanks', [(R, 2.74), (R, TANKS)], paint_white, 256); band(2.76, .34, shade_white, .010)
for k in range(1, 12): weld(2.74 + 2.95 * k)
band(14.20, .42, shade_white, .016); band(TANKS - .42, .42, shade_white, .016)
studs([body(5 * k, z) @ T((0, .016, 0)) for z in (14.28, 14.54, TANKS - .34, TANKS - .08) for k in range(72)], .018)
for k in range(60): prism('Slot', round_rect(.045, .20, .02), -.01, .0035, dark_seam, place=body(6 * k + 3, 13.78))
for a in (-146, 34): raceway(a, 3.6, TANKS - .7, bumps=(12.4, 24.0))
for a, z in ((-58, 11.2), (-125, 16.8), (62, 15.9), (150, 20.2), (-40, 34.6)):
    lathe('Hatch', [(.30, -.01), (.30, .012), (.285, .016), (.0005, .016)], shade_white, 48, place=body(a, z) @ LAID); studs([body(a, z) @ V_ for V_ in [T((.25 * math.cos(math.pi * j / 8), .016, .25 * math.sin(math.pi * j / 8))) for j in range(16)]], .013)
for a in (-60, 120):  # Cold gas thrusters that turn the booster round.
    q = body(a, TANKS - 1.05); block('Thruster pod', (.62, .22, .74), composite, place=q, r=.06, at=(0, .07, 0))
    for x, z, d in ((-.31, .16, (-1, .35, 0)), (.31, .16, (1, .35, 0)), (-.31, -.16, (-1, .35, 0)), (.31, -.16, (1, .35, 0)), (0, -.02, (0, 1, 0))): m = V(d).to_track_quat('Z', 'Y').to_matrix().to_4x4(); m.translation = V((x * .92, .10 if x else .17, z)); lathe('Cold nozzle', [(.035, -.02), (.045, .04), (.075, .12), (.066, .12), (.03, .03), (.0005, .03)], alu, 24, place=q @ m)
stacked('SPACE RACE', -90, 33.6, 1.75, 1.95)
for a in (-22, 158): flag(a, 34.9, 1.05, body)
words('01', -90, 13.05, .95, letter, body, cut=.08)

lathe('Interstage', [(R, TANKS), (R, BOOSTER - .02), (R - .015, BOOSTER), (R - .085, BOOSTER), (R - .10, BOOSTER - .02), (R - .10, TANKS + .05)], composite, 256); lathe('Tank dome', [(R - .10, TANKS + .10), (1.9, TANKS + .55), (1.2, TANKS + .86), (.5, TANKS + .98), (.0005, TANKS + 1.0)], silver, 128)
band(TANKS + .01, .16, composite, .022); band(BOOSTER - .24, .20, composite, .018)
studs([body(4 * k, z) @ T((0, .020, 0)) for z in (TANKS + .09, BOOSTER - .14) for k in range(90)], .017)
for a in (-45, 45, 135, 225): trace([(a, TANKS + .2), (a, BOOSTER - .26)], 'Interstage seam', [(-.02, -.004), (.02, -.004), (.02, .008), (-.02, .008)], composite, body); studs([body(a + i * .9, TANKS + .4 + .30 * j) for i in (-1, 1) for j in range(18)], .013)
for k in range(4): rod('Pusher', ((R - .34) * math.cos(math.pi * k / 2 + .8), (R - .34) * math.sin(math.pi * k / 2 + .8), TANKS + .3), ((R - .34) * math.cos(math.pi * k / 2 + .8), (R - .34) * math.sin(math.pi * k / 2 + .8), BOOSTER - .5), .07, alu, 20)

def stand_booster(at, landing=False):
    copy(booster, at)
    for a in CLOCK: copy(leg_down if landing else leg_up, at @ turned('Z', a)); copy(fin_out if landing else fin_up, at @ turned('Z', a))
