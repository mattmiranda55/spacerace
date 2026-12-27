"""Inside the cab. The driver sits on the right, as in the trucks this one takes after."""
piece('inside'); DRIVER, MATE = -.345, .345
flat_ = lambda name, x0, x1, y0, y1, z0, z1, m, r=.0: block(name, (x1 - x0, y1 - y0, z1 - z0), m, at=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), r=r)
flat_('Floor', .30, .615, -.68, .68, .395, .415, mat_); flat_('Seat box front', .285, .305, -.69, .69, .40, .655, mat_); flat_('Seat box top', -.525, .305, -.69, .69, .635, .655, mat_); flat_('Seat box back', -.530, -.518, -.69, .69, .40, 1.17, card); flat_('Tunnel', -.40, .44, -.095, .095, .40, .705, mat_, .03)
for k in range(9): flat_('Mat rib', .34, .60, -.60 + .05 * k, -.585 + .05 * k, .415, .421, rubber); flat_('Mat rib', .34, .60, .20 + .05 * k, .215 + .05 * k, .415, .421, rubber)

def cushion(name, sections, m, place):
    """A padded shape: rounded outlines stacked along a line, and the ends closed softly. Each is (middle, across, wide, thick)."""
    v, f = [], []; n = 28
    for (c, up_, w, t) in sections:
        out_ = round_rect(w, t, min(t * .46, .055), 6); n = len(out_); v += [V(c) + V((0, a, 0)) + V(up_).normalized() * b for a, b in out_]
    c = len(sections); f = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(c - 1) for k in range(n)] + [tuple(reversed(range(n))), tuple((c - 1) * n + k for k in range(n))]; o = facing(thing(name, v, f, m, place=place, smooth=70)); return o
def soft(pts, ups, wide, thick, ends=.035):
    """Sections along a path, drawn in at both ends."""
    p = curve(pts, 6); u = curve(ups, 6); out_ = []; c = len(p)
    for i in range(c):
        t = i / (c - 1); e = min(1, min(t, 1 - t) / .10); e = math.sqrt(max(1 - (1 - e) ** 2, .02)); out_.append((p[i], u[i], wide - ends * 2 * (1 - e), max(thick * (.35 + .65 * e), .02)))
    return out_
for y in (DRIVER, MATE):
    q = T((0, y, 0)); w = .47
    cushion('Seat', soft([(.225, 0, .705), (.05, 0, .728), (-.18, 0, .712), (-.355, 0, .700)], [(.15, 0, 1), (.05, 0, 1), (0, 0, 1), (0, 0, 1)], w, .125), vinyl, q); cushion('Seat middle', soft([(.200, 0, .737), (.05, 0, .757), (-.18, 0, .741), (-.33, 0, .731)], [(.15, 0, 1), (.05, 0, 1), (0, 0, 1), (0, 0, 1)], w * .66, .085), cloth, q)
    cushion('Seat back', soft([(-.330, 0, .715), (-.385, 0, .92), (-.425, 0, 1.12), (-.455, 0, 1.285)], [(1, 0, .2), (1, 0, .22), (1, 0, .2), (1, 0, .2)], w * .97, .115), vinyl, q); cushion('Back middle', soft([(-.300, 0, .780), (-.350, 0, .94), (-.390, 0, 1.11), (-.418, 0, 1.235)], [(1, 0, .2), (1, 0, .22), (1, 0, .2), (1, 0, .2)], w * .62, .080), cloth, q)
    cushion('Headrest', soft([(-.452, 0, 1.335), (-.462, 0, 1.40), (-.470, 0, 1.485)], [(1, 0, .12)] * 3, .255, .085, .02), vinyl, q); [rod('Headrest post', (-.455, y + e, 1.27), (-.460, y + e, 1.36), .007, metal, 12) for e in (-.06, .06)]
    s = 1 if y > 0 else -1; belt_ = [V((-.500, s * .640, 1.44)), V((-.490, s * .630, 1.10)), V((-.47, s * .615, .74))]; sweep('Seat belt', belt_, round_rect(.045, .003, .001), dark, up=(1, 0, 0)); block('Belt guide', (.022, .06, .035), dark, at=(-.505, s * .642, 1.45), r=.006); block('Belt buckle', (.035, .025, .075), dark, at=(-.26, y - s * .265, .755), r=.006)

# The dash: one shape across the cab, deeper in front of the driver.
def dash_shape(y):
    d = max(0, 1 - abs(y - DRIVER) / .30) ** .6 * .022; return [(.60, .93), (.605, 1.095), (.545, 1.118), (.44 - d, 1.118 + d), (.375 - d, 1.100 + d), (.352 - d, 1.060), (.365, .985), (.405, .930), (.43, .875), (.52, .86)]
ys = [-.700 + 1.40 * k / 56 for k in range(57)]; rows = [[(min(x, front_x(y, z) - .042), y, z) for x, z in [tuple(p) for p in rounded(dash_shape(y), .022, 4)]] for y in ys]; c = len(rows[0]); facing(thing('Dash', [p for r in rows for p in r], [(j * c + k, j * c + (k + 1) % c, (j + 1) * c + (k + 1) % c, (j + 1) * c + k) for j in range(len(rows) - 1) for k in range(c)] + [tuple(range(c)), tuple((len(rows) - 1) * c + k for k in range(c))], dash, smooth=40))
def on_dash(y, z=1.022, x=.350): return T((x, y, z)) @ turned('Z', 90) @ turned('X', -8)  # y points at the seats, x to the right side.
hood = [V((x, DRIVER + y, z)) for x, y, z in ((.30, -.200, 1.080), (.30, -.190, 1.198), (.30, -.08, 1.212), (.30, .08, 1.212), (.30, .190, 1.198), (.30, .200, 1.080))]; hood = rounded(hood, .035, 6, closed=False); n = len(hood); thing('Dial hood', hood + [p + V((.19, 0, -.085)) for p in hood], [(k, k + 1, n + k + 1, n + k) for k in range(n - 1)], dash, smooth=60).modifiers.new('Thick', 'SOLIDIFY').thickness = .010
FACE = T((.334, DRIVER, 1.131)) @ turned('Z', 90) @ turned('X', 14); prism('Dial panel', round_rect(.335, .102, .02), -.012, 0, dial, place=FACE)
def dial_at(x, r, marks, value):
    lathe('Dial ring', [(r, 0), (r, .005), (r - .004, .005), (r - .004, 0)], metal, 48, place=FACE @ T((x, 0, 0)) @ turned('X', -90))
    for k in range(marks): a = math.radians(225 - 270 * k / (marks - 1)); d = V((-math.cos(a), 0, math.sin(a))); long = .010 if k % 2 == 0 else .006; sweep('Dial mark', [FACE @ (V((x, .0015, 0)) + d * (r - .007 - long)), FACE @ (V((x, .0015, 0)) + d * (r - .007))], round_rect(.0016, .0008, .0002, 2), dial_white, up=tuple(FACE.col[1].xyz))
    a = math.radians(225 - 270 * value); d = V((-math.cos(a), 0, math.sin(a))); sweep('Dial hand', [FACE @ (V((x, .004, 0)) - d * .008), FACE @ (V((x, .004, 0)) + d * (r - .014))], round_rect(.003, .0012, .0004, 2), red, up=tuple(FACE.col[1].xyz)); lathe('Dial cap', [(.006, 0), (.006, .007), (.0005, .008)], dark, 20, place=FACE @ T((x, 0, 0)) @ turned('X', -90))
dial_at(0, .047, 13, 0.); dial_at(-.108, .034, 9, .62); dial_at(.108, .034, 9, .35)

PIVOT = V((.265, DRIVER, 1.035)); LEAN = turned('Y', -42)  # The steering wheel lies fairly flat, the way it does in a truck this short.
piece('steering wheel'); q = T(PIVOT) @ LEAN; ring_ = [q @ V((.182 * math.cos(2 * math.pi * k / 64), .182 * math.sin(2 * math.pi * k / 64), 0)) for k in range(64)]; sweep('Steering rim', ring_, circle(.0135, 14), dark, up=tuple(q.col[2].xyz), closed=True)
for a in (0, 130, 230): b = turned('Z', a); sweep('Steering spoke', [q @ b @ V((-.03, 0, -.018)), q @ b @ V((-.10, 0, -.012)), q @ b @ V((-.176, 0, -.001))], round_rect(.036, .012, .005), dark, up=tuple(q.col[2].xyz))
lathe('Horn', [(.0005, .008), (.040, .005), (.052, -.006), (.054, -.030), (.0005, -.034)], dark, 48, place=q); INTO_WHEEL = q
planet(lambda u, v, lift: q @ V((-v, u, .0075 + lift)), .060, white, dark)
INTO = bpy.data.collections[KIND + 'inside']; rod('Steering column', q @ V((0, 0, -.03)), q @ V((0, 0, -.32)), .030, dash, 24)
for s, tip in ((-1, .16), (1, .16)): a, b = q @ V((.0, s * .03, -.065)), q @ V((-.02, s * tip, -.045)); rod('Stalk', a, b, .0055, dark, 12); block('Stalk end', (.018, .035, .014), dark, place=T(b), r=.005)

# The middle of the dash: vents, radio, heater sliders and a big red switch for the beacon.
for y in (-.095, .015, .60, -.625):
    q = on_dash(y + (.0 if abs(y) > .3 else .04), 1.050, .352); prism('Vent', round_rect(.092, .048, .008), -.010, .004, dark, place=q); [block('Vent slat', (.080, .012, .0035), dash, place=q @ T((0, .003, z)) @ turned('X', 24)) for z in (-.013, 0, .013)]
q = on_dash(0, .985, .362); prism('Radio', round_rect(.180, .052, .005), -.02, .006, dark, place=q); block('Radio window', (.085, .003, .018), dial, place=q, at=(0, .007, .006)); [lathe('Knob', [(.011, 0), (.010, .014), (.0005, .015)], dash, 24, place=q @ T((x, .006, 0)) @ turned('X', -90)) for x in (-.072, .072)]; [block('Radio key', (.013, .006, .008), dash, place=q, at=(-.036 + .018 * k, .008, -.014), r=.002) for k in range(5)]
letters('88  94  100  108', .009, dial_white, lambda u, v, q=q: q @ V((-u, .0090, v + .006)), 1.0)
q = on_dash(0, .930, .385); prism('Heater', round_rect(.180, .040, .005), -.02, .004, dark, place=q); [(block('Slot', (.130, .002, .0025), metal, place=q, at=(0, .005, z)), block('Slider', (.010, .014, .009), red if z > 0 else dash, place=q, at=(x, .010, z), r=.002)) for z, x in ((.009, .03), (-.009, -.045))]
q = on_dash(DRIVER + .235, 1.045, .345); block('Switch base', (.036, .008, .036), dark, place=q, r=.004); block('Beacon switch', (.022, .012, .024), amber, place=q, at=(0, .007, 0), r=.004)
prism('Glove box', round_rect(.36, .105, .015), -.006, .003, dash, place=on_dash(.395, .985, .366)); prism('Glove latch', round_rect(.05, .016, .005), .002, .008, dark, place=on_dash(.395, 1.018, .361))
sweep('Grab bar', rounded([on_dash(.30, 1.072, .352) @ V((0, 0, 0)), on_dash(.30, 1.072, .352) @ V((0, .035, 0)), on_dash(.49, 1.072, .352) @ V((0, .035, 0)), on_dash(.49, 1.072, .352) @ V((0, 0, 0))], .02, 5, closed=False), circle(.008, 12), dark)

lathe('Shift boot', [(.055, .0), (.050, .015), (.036, .035), (.020, .055), (.012, .070)], rubber, 32, place=T((.235, 0, .700))); sweep('Shift lever', curve([(.235, 0, .75), (.215, -.004, .86), (.180, -.010, .955)], 8), circle(.0065, 12), metal); lathe('Shift knob', [(.0005, .052), (.014, .049), (.021, .036), (.022, .022), (.014, .004), (.009, 0)], dark, 28, place=T((.178, -.010, .95)))
sweep('Hand brake', rounded([V((-.06, .015, .705)), V((.03, .015, .765)), V((.13, .015, .800))], .04, 5, closed=False), circle(.012, 14), dark); lathe('Brake button', [(.007, 0), (.007, .012), (.0005, .013)], metal, 14, place=T((.13, .015, .800)) @ turned('Y', 70))
for y, w, m_ in ((-.445, .045, 'go'), (-.340, .062, 'stop'), (-.245, .062, 'clutch')): q = T((.505, y, .515)) @ turned('Y', -35); block('Pedal', (.016, w, .085 if m_ != 'go' else .13), rubber, place=q, r=.004); rod('Pedal arm', (.515, y, .54), (.55, y, .80), .008, metal, 10); [block('Pedal rib', (.005, w * .8, .004), dark, place=q, at=(-.010, 0, -.03 + .02 * k)) for k in range(4)]
block('Mirror stem', (.05, .015, .05), dark, at=(.035, 0, 1.745), r=.005); q = T((.035, 0, 1.675)) @ turned('Y', 8) @ turned('Z', -6); block('Inside mirror', (.024, .215, .062), dark, place=q, r=.010); block('Inside mirror glass', (.002, .195, .046), mirror, place=q, at=(-.0125, 0, 0))
for y in (DRIVER, MATE): q = T((-.045, y, 1.752)) @ turned('Y', 6); block('Sun visor', (.150, .40, .016), roof_lining, place=q, r=.007)
block('Roof lamp', (.07, .11, .020), dash, at=(-.20, 0, 1.788), r=.006); block('Roof lamp glass', (.05, .08, .012), roof_lining, at=(-.20, 0, 1.776), r=.005)

CARD = [tuple(p) for p in rounded([(.335, .735), (.335, 1.02), (.300, 1.085), (-.43, 1.085), (-.445, .735)], .035, 5)]
for s, side in ((1, 'left'), (-1, 'right')):
    INTO = bpy.data.collections[KIND + 'door ' + side]; y = s * (side_y(.9) - WALL); prism('Door card', CARD, y - s * .014, y + s * .002, card); prism('Card cloth', [tuple(p) for p in rounded([(.22, .93), (.22, 1.05), (-.40, 1.05), (-.40, .93)], .02, 5)], y - s * .020, y - s * .012, cloth)
    block('Arm rest', (.26, .055, .035), dash, at=(-.15, y - s * .040, .890), r=.013); lathe('Winder', [(.022, 0), (.020, .014), (.0005, .016)], dash, 24, place=T((.10, y - s * .014, .850)) @ (ALONG_Y if s < 0 else turned('X', 90))); rod('Winder arm', (.10, y - s * .032, .850), (.16, y - s * .040, .795), .007, metal, 12); lathe('Winder knob', [(.011, 0), (.012, .018), (.0005, .022)], dash, 18, place=T((.16, y - s * .040, .795)) @ (ALONG_Y if s < 0 else turned('X', 90)))
    block('Door pull', (.075, .012, .022), metal, at=(.185, y - s * .024, .975), r=.005); lathe('Speaker', [(.0005, .004), (.062, .004), (.066, 0)], dark, 40, place=T((.235, y - s * .014, .800)) @ (ALONG_Y if s < 0 else turned('X', 90)))
