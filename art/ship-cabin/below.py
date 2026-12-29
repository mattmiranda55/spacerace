"""Under the deck: suit lockers, four beds, the washroom, and the way in."""
TOP = DECK - THICK - .01
piece('lockers'); sector('Locker body', 1.60, 2.20, -122, -58, .02, TOP, frame_dark, .01)
for k in range(4): sector('Locker door', 1.575, 1.62, -121 + 15.5 * k, -121 + 15.5 * k + 15, .12, TOP - .10, dark_metal, .012); sector('Locker handle', 1.55, 1.58, -121 + 15.5 * k + 11.5, -121 + 15.5 * k + 13.2, 1.0, 1.24, poppy, .004)
piece('beds')
for a0, a1 in ((-142, -110), (-175, -143.5)):
    sector('Bed end', 3.52, IN - .01, a0, a0 + .8, .02, TOP, warm_white, .01); sector('Bed end', 3.52, IN - .01, a1 - .8, a1, .02, TOP, warm_white, .01)
    for z in (.42, 1.50): sector('Bed', 3.52, IN - .01, a0 + .8, a1 - .8, z - .12, z, warm_white, .01); sector('Mattress', 3.58, IN - .03, a0 + 1.4, a1 - 1.4, z, z + .11, cloth_, .04); sector('Pillow', 3.72, IN - .10, a0 + 2.2, a0 + 7, z + .10, z + .19, shade, .04); bar('Bed light', arc(a0 + 3, a1 - 3, IN - .03, z + .80, 20), .02, .02, glow_soft)
    sector('Bed drawer', 3.54, IN - .02, a0 + 1, a1 - 1, .03, .28, dark_metal, .01)
piece('washroom'); sector('Washroom', 3.10, IN - .01, -69, -42, .0, TOP, warm_white, .02); sector('Washroom door', 3.085, 3.11, -63, -48, .05, 2.05, dark_metal, .02); sector('Washroom handle', 3.06, 3.09, -51, -49.5, 1.0, 1.2, poppy, .004)
piece('way in'); q = on_wall(HATCH[0], HATCH[1]); prism('Hatch frame', round_rect(1.34, 2.02, .36, 8), -.05, .02, frame_dark, place=q); prism('Hatch door', round_rect(*HATCH[2], 8), -.09, -.04, metal, place=q); prism('Hatch window', circle(.15, 32), -.10, -.08, frame_dark, place=q @ T((0, 0, .5))); sweep('Hatch handle', [q @ V((x, -.13, 0)) for x in (-.2, 0, .2)], circle(.018, 12), poppy)
piece('port ring'); lathe('Port ring', [(.50, -.03), (.60, -.03), (.61, .01), (.50, .01)], frame_dark, 64, place=on_wall(*PORT[:2]) @ turned('X', -90), closed=True)
piece('people'); copy(PEOPLE['climb'], T((LADDER_X, slope(3 * STEP) + .13, 3 * STEP))); copy(PEOPLE['stand'], T(at(126, 3.36)) @ turned('Z', 216)); copy(PEOPLE['stand'], T(at(20, 2.95)) @ turned('Z', 110))
piece('locker numbers')
for k in range(4): a = -121 + 15.5 * k + 4.2; mark(str(k + 1), frame(at(a, 1.571, 2.08), at(a, 1)), .13, warm_white)
