"""Flat satellites stacked like plates and held down by four rods. The top one has let go."""
def plate(name, fold):
    """One flat satellite. Its single wing packs under half of it, and a battery box fills the other half."""
    c = library(name); w, d, h = 2.70, 1.80, .095
    block('Plate', (w - .02, d - .02, h - .016), hull, r=.008, at=(0, 0, h / 2))
    for k in (-1, 1): block('Plate rail', (w, .024, h), alu, r=.004, at=(0, k * (d / 2 - .012), h / 2)); block('Plate rail', (.024, d, h), alu, r=.004, at=(k * (w / 2 - .012), 0, h / 2))
    for i in (-.985, -.33, .33, .985): tile(.63, .80, .012, tiles_white if abs(i) < .5 else tiles_gray, T((i, .44, h))); tile(.63, .80, .012, tiles_gray if abs(i) < .5 else tiles_white, T((i, -.44, h)))
    for j in (-1, 1):
        side_ = frame((0, j * d / 2, h / 2), (0, j, 0)) @ turned('X', -90)
        for x, size, m in ((-1.02, .22, silver), (-.42, .26, gray), (.0, .30, gold), (.44, .24, silver), (1.04, .20, white)): unit(size, .060, .012, m, side_ @ T((x, 0, 0)), False)
        for i in (-1, 1): block('Stand', (.09, .034, h + .125), alu, r=.005, at=(i * .74, j * (d / 2 + .010), h / 2 - .055))
    block('Battery', (1.18, 1.62, .096), hull, r=.010, at=(-.68, 0, -.052)); block('Battery cover', (1.05, 1.48, .004), silver, at=(-.68, 0, -.101)); ion_drive(frame((-w / 2, -.45, h / 2), (-1, 0, 0)) @ turned('X', -90), .036)
    for k, (x, z, a) in enumerate(folded([1.24] * 7, -90, .0135, fold)): q = T((w / 2 - .02 + x, 0, -.010 + z)) @ Matrix.Rotation(-a, 4, 'Y'); truss(1.24, 1.0, 1.62, q, .0055) if k == 0 else panel(1.24, 1.66, q, .010)
    return c
packed, let_go = plate('plate packed', 0.), plate('plate open', FOLD)
piece('stack')
STEP, STACK, BASE = .222, 10, .56
lathe('Cone', [(1.18, 0), (1.22, 0), (1.22, .03), (1.17, .04), (.92, .30), (.92, .36), (.86, .36)], gold, 128); lathe('Cone edge', [(1.225, 0), (1.225, .034), (1.16, .046), (1.15, .0)], alu, 128); lathe('Cone top', [(.95, .34), (.95, .37), (.0005, .37)], alu, 96)
block('Pallet', (2.55, 1.70, .055), alu, r=.010, at=(0, 0, .40))
for j in (-1, 1): block('Pallet beam', (2.62, .10, .09), hull, r=.008, at=(0, j * .72, .40))
for k in range(STACK): copy(packed, T((0, 0, BASE + STEP * k)))
top_of = BASE + STEP * STACK - .06
for i in (-1, 1):
    for j in (-1, 1):
        x, y = i * .56, j * .955; rod('Tension rod', (x, y, .38), (x, y, top_of), .017, red, 20); block('Rod foot', (.09, .15, .10), alu, r=.008, at=(x, j * .90, .40)); lathe('Rod nut', [(.030, 0), (.030, .035), (.018, .045), (.0005, .045)], alu, 6, place=T((x, y, top_of - .01))); block('Rod clamp', (.075, .13, .022), alu, r=.005, at=(x, j * .905, top_of - .035))
piece('stack plate')
copy(let_go, T((.55, -.10, BASE + STEP * STACK + 1.15)) @ turned('Z', 12) @ turned('X', 10) @ turned('Y', -6))
