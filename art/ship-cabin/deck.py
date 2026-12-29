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
piece('seats')
for i, a in enumerate((-131, -98.5, -81.5, -49)): seated(T(at(a, HIPS_AT, HIPS_Z)) @ turned('Z', a + 90) @ turned('X', TILT), T(at(a, HIPS_AT, DECK)) @ turned('Z', a + 90), i)
panel_ = library('flight panel'); [panel_.objects.link(o) for o in bpy.data.collections['Cabin screens'].objects if not o.name.startswith('Post')]  # Its posts hung from the small capsule's ceiling.
piece('screens'); copy(panel_, T((0, -3.44, DECK + 1.27)) @ turned('X', 52) @ T(-PANEL_AT))  # The small capsule's flight panel, lower and farther off, so the windows stay clear.
for k in (-1, 1): rod('Panel arm', V((k * .5, -3.52, DECK + 1.22)), V((k * .5, -4.36, DECK + .60)), .024, dark_metal); rod('Panel arm', V((k * .5, -3.52, DECK + 1.14)), V((k * .5, -3.98, DECK + .01)), .020, dark_metal)
