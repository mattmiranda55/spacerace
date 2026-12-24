"""The big internet satellite: a flat body with antennas on top, and two long wings that pack under it."""
body = library('flat body')
W, D, H, LEAF, LEAVES, PITCH = 2.90, 2.10, .20, .92, 7, .020
top = T((0, 0, H))
block('Body', (W - .03, D - .03, H - .02), hull, r=.012, at=(0, 0, H / 2))
for z in (.012, H - .012):
    for k in (-1, 1): block('Rail', (W, .030, .024), alu, r=.004, at=(0, k * (D / 2 - .015), z)); block('Rail', (.030, D, .024), alu, r=.004, at=(k * (W / 2 - .015), 0, z))
for i in (-1, 1):
    for j in (-1, 1): block('Post', (.075, .050, H + .235), alu, r=.006, at=(i * W * .425, j * (D / 2 + .012), H / 2 - .090)); lathe('Post pin', [(.020, 0), (.020, .018), (.012, .028), (.0005, .028)], alu, 20, place=T((i * W * .425, j * (D / 2 + .012), H + .0275)))
# Equipment along both long sides.
for j in (-1, 1):
    side_ = frame((0, j * (D / 2 - .012), H / 2), (0, j, 0)) @ turned('X', -90)
    for k, (w, m, deep) in enumerate(((.30, silver, .020), (.26, gray, .034), (.34, gold, .016), (.24, white, .030), (.32, silver, .022))): x = (-.92, -.52, -.02, .47, .90)[k]; unit(w, .125, deep, m, side_ @ T((x, 0, 0)), m not in (gold, silver)); heads(edge_spots(w - .02, .110, .11), side_ @ T((x, 0, deep)), .004)
    cable([(-1.10, -.066, .012), (-.7, -.071, .018), (-.2, -.066, .012), (.3, -.071, .018), (1.08, -.066, .012)], .007, place=side_)
ion_drive(frame((.70, -(D / 2 + .01), H / 2), (0, -1, 0)) @ turned('X', -90), .062); ion_drive(frame((.215, -(D / 2 + .01), H / 2), (0, -1, 0)) @ turned('X', -90), .062)
# The deck: four antenna panels, a dish at each corner, a laser at each end.
block('Deck', (W - .06, D - .06, .008), hull, at=(0, 0, H + .002))
for i in (-1, 1):
    for j in (-1, 1):
        tile(.80, .80, .034, tiles_white, top @ T((i * .415, j * .415, .008))); pointed(top @ T((i * 1.145, j * .69, .006)), .255, (24, 34, 18, 30)[(i > 0) * 2 + (j > 0)], (200, 140, 330, 40)[(i > 0) * 2 + (j > 0)], .125)
        cable([(i * .84, j * .30, .012), (i * .93, j * .34, .020), (i * 1.00, j * .56, .014), (i * 1.05, j * .63, .014)], .006, place=top)
    laser(top @ T((i * 1.16, 0, .006)), .082, 58, 0 if i > 0 else 180); unit(.13, .20, .050, gold, top @ T((i * .93, i * .10, .006))); cable([(i * .84, -.12, .012), (i * .95, -.16, .018), (i * 1.07, -.07, .014)], .006, place=top)
for i in (-1, 1): tracker(top @ T((i * .20, i * .93, .006)) @ turned('X', -i * 28), .036)
heads(edge_spots(W - .11, D - .11, .19), top @ T((0, 0, .006)), .0065)
# Below: radiators, seen when the wings are open.
for i in (-1, 1): block('Radiator', (1.28, D * .86, .010), white, r=.002, at=(i * .68, 0, -.004))
lathe('Release ring', [(.30, -.012), (.30, -.040), (.26, -.040), (.25, -.012)], alu, 72)
def truss(L, W0, W1, place, r=.012):
    """The open frame between a body and its first panel."""
    for k in (-1, 1): rod('Spar', (0, k * W0 / 2, 0), (L, k * W1 / 2, 0), r, alu, 14, place=place); rod('Brace', (L * .5, k * (W0 + W1) / 4, 0), (L, k * W1 * .12, 0), r * .6, alu, 10, place=place)
    rod('Cross', (L * .5, -(W0 + W1) / 4, 0), (L * .5, (W0 + W1) / 4, 0), r * .75, alu, 12, place=place); block('End bar', (.028, W1 + .02, .016), alu, place=place, r=.003, at=(L - .010, 0, 0))
    for k in (-1, 1): rod('Root hinge', (0, k * W0 / 2 - .06, 0), (0, k * W0 / 2 + .06, 0), r * 1.35, black, 18, place=place)
    cable([(0, .05, 0), (L * .3, .09, .008), (L * .7, .02, .008), (L, .04, 0)], .006, tape, place)
def flat_wings(name, fold):
    c = library(name)
    for side_ in (0, 180):
        root = turned('Z', side_) @ T((W / 2 - .02, 0, -.030))
        for k, (x, z, a) in enumerate(folded([LEAF] * (LEAVES + 1), -90, PITCH, fold)): q = root @ T((x, 0, z)) @ Matrix.Rotation(-a, 4, 'Y'); truss(LEAF, .80, D * .90, q, .0085) if k == 0 else panel(LEAF, D * .93, q)
    return c
STAGES = [flat_wings(f'flat wings {k + 1}', fold) for k, fold in enumerate((0., .55))]; wings = flat_wings('flat wings', FOLD)
piece('flat'); copy(body, UP); copy(wings, UP)
piece('flat folding')
for x, stage in zip((-5.2, 3.0), STAGES): copy(body, T((x, 0, 1.2))); copy(stage, T((x, 0, 1.2)))
