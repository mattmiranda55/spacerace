"""The half-moon deck: its floor, rail, ladder, seats and screens."""
EDGE, A0, A1 = 1.50, -178, -2; LADDER_X = -2.75
piece('deck')
sector('Deck', EDGE, IN + .02, A0, A1, DECK - THICK, DECK, floor_dark, .01); bar('Deck lip', arc(A0, A1, EDGE - .012, DECK - THICK / 2, 60), .03, THICK, warm_white)
for a in (A0, A1): bar('Deck lip', [at(a, EDGE, DECK - THICK / 2), at(a, IN, DECK - THICK / 2)], .03, THICK, warm_white)
piece('deck rail')
railing([at(A0 + 2, abs(LADDER_X) - .36, DECK), at(A0 + 2, EDGE + .06, DECK)] + arc(A0 + 3, A1 - 3, EDGE + .06, DECK, 60) + [at(A1 - 2, r, DECK) for r in (EDGE + .06, IN - .10)], 1.05, [at(a, EDGE + .06, DECK) for a in (-176, -150, -120, -90, -60, -30, -4)] + [at(A0 + 2, abs(LADDER_X) - .36, DECK)] + [at(A1 - 2, r, DECK) for r in (2.5, 3.4, IN - .10)])
railing([at(A0 + 2, r, DECK) for r in (abs(LADDER_X) + .36, IN - .10)], 1.05, [at(A0 + 2, r, DECK) for r in (abs(LADDER_X) + .36, IN - .10)])
piece('ladder'); Y0 = RUN_ - .06; slope = lambda z: Y0 - z * RUN_ / RISE
for k in (-1, 1): bar('Ladder side', [V((LADDER_X + k * .30, slope(0), 0)), V((LADDER_X + k * .30, slope(DECK), DECK))], .03, .10, metal); sweep('Ladder rail', curve([V((LADDER_X + k * .30, slope(z) + .09, z)) for z in (.75, 1.6, 2.5, 3.3)] + [V((LADDER_X + k * .30, -.20, DECK + 1.02))], 6), circle(.018, 12), poppy, up=(1, 0, 0))
for k in range(1, 10): block('Ladder step', (.58, .13, .03), dark_metal, at=(LADDER_X, slope(k * STEP) + .02, k * STEP - .015), r=.006)
TILT, HIPS_AT, HIPS_Z = 27, 2.86, DECK + .76  # The seats lean back for launch. Here they're tipped forward, for the flight and the landing.
piece('seats'); SPOTS = [T(at(a, HIPS_AT, HIPS_Z)) @ turned('Z', a + 90) @ turned('X', TILT) for a in (-131, -98.5, -81.5, -49)]
for c_, q in zip(CREWED, SPOTS): copy(c_, q)
def seat_base(q, down):
    """What holds a seat. q is the seat's own place, and down is the floor under it, turned the same way."""
    low = lambda x, y, z: down @ V((x, y, z))
    for k in (-1, 1):
        block('Seat rail', (.07, 1.30, .05), dark_metal, place=down, at=(k * .19, .08, .026), r=.008); [lathe('Rail bolt', [(.014, 0), (.014, .008), (.0005, .009)], metal, 10, place=down @ T((k * .19, y, .051))) for y in (-.48, -.2, .1, .38, .64)]
        prism('Seat side', rounded([(-.30, .05), (.42, .05), (.30, .22), (.10, .60), (-.12, .60), (-.20, .30)], [.02, .02, .08, .05, .05, .08], 5), -.02, .02, warm_white, place=down @ T((k * .19, 0, 0)) @ turned('Z', 90))
        e, t_ = low(k * .19, .62, .09), q @ V((k * .13, .36, .19)); rod('Damper', e, t_, .020, metal); rod('Damper body', e, e.lerp(t_, .55), .034, dark_metal)  # Takes the shock of a landing.
    block('Seat box', (.36, .34, .40), dark_metal, place=down, at=(0, -.02, .30), r=.02); rod('Seat joint', low(-.23, -.01, .555), low(.23, -.01, .555), .035, metal)
piece('seat base')
for a, q in zip((-131, -98.5, -81.5, -49), SPOTS): seat_base(q, T(at(a, HIPS_AT, DECK)) @ turned('Z', a + 90))
piece('screens'); copy(bpy.data.collections['Cabin screens'], T((0, -3.44, DECK + 1.27)) @ turned('X', 52) @ T(-PANEL_AT))  # The small capsule's flight panel, lower and farther off, so the windows stay clear.
for k in (-1, 1): rod('Panel arm', V((k * .5, -3.52, DECK + 1.22)), V((k * .5, -4.36, DECK + .60)), .024, dark_metal); rod('Panel arm', V((k * .5, -3.52, DECK + 1.14)), V((k * .5, -3.98, DECK + .01)), .020, dark_metal)
