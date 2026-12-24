"""The Earth observation satellite: a foil body with cameras on one side, a big dish on top, and a wing on each side."""
body = library('survey body')
B, LOW, MID, HIGH = 1.10, .14, 1.52, 2.10
def face(turn, z, x=0.): return turned('Z', turn) @ frame((x, -B / 2, z), (0, -1, 0)) @ turned('X', -90)  # x is across the face, y is up it, z points out. 0 is the cameras' side.
lathe('Launch ring', [(.47, 0), (.52, 0), (.52, .022), (.485, .030), (.47, .12), (.50, .14)], alu, 96); lathe('Foot', [(.47, .10), (.0005, .10)], hull, 64); heads([(.503 * math.cos(math.radians(15 * k)), .503 * math.sin(math.radians(15 * k))) for k in range(24)], T((0, 0, .022)), .007)
nozzle(T((0, 0, .06)) @ turned('X', 180), .070)
for z0, z1, m in ((LOW, MID - .012, gold), (MID + .012, HIGH, silver)):
    block('Foil body', (B - .03, B - .03, z1 - z0), m, r=.012, at=(0, 0, (z0 + z1) / 2))
    for i in (-1, 1):
        for j in (-1, 1): block('Corner', (.040, .040, z1 - z0 + .006), alu, r=.004, at=(i * (B / 2 - .018), j * (B / 2 - .018), (z0 + z1) / 2))
        for z in (z0 + .012, z1 - .012): block('Edge', (B - .04, .030, .026), alu, r=.004, at=(0, i * (B / 2 - .013), z)); block('Edge', (.030, B - .04, .026), alu, r=.004, at=(i * (B / 2 - .013), 0, z))
for turn in (0, 90, 180, 270):
    heads([(k * .13, y) for k in range(-3, 4) for y in (-.678, .678)], face(turn, (LOW + MID) / 2) @ T((0, 0, .002)), .0055)
    for y in (-.23, .23): block('Tape', (B - .08, .030, .002), tape, place=face(turn, (LOW + MID) / 2), at=(0, y, -.013))
# The cameras: a wide telescope with its lid open, and a narrow one.
def telescope(place, r, long):
    lathe('Telescope', [(r * 1.16, 0), (r * 1.16, .020), (r * 1.02, .030), (r * 1.02, long), (r * .95, long), (r * .93, long - .010)], white, 96, place=place); lathe('Telescope inside', [(r * .93, long - .008), (r * .90, .008), (.0005, .008)], black, 80, place=place)
    for k in range(1, 4): z = .030 + (long - .03) * k / 4; lathe('Baffle', [(r * .92, z), (r * .80, z + .003), (r * .92, z + .006)], black, 80, place=place)
    lathe('Mirror', [(r * .86, .030), (r * .5, .016), (r * .24, .012)], lens, 80, place=place); lathe('Small mirror', [(.0005, long * .55), (r * .22, long * .55), (r * .22, long * .7), (.0005, long * .7)], black, 40, place=place)
    for k in range(4): a = math.radians(90 * k + 45); block('Vane', (r * .92, .005, .030), black, place=place @ T((r * .55 * math.cos(a), r * .55 * math.sin(a), long * .62)) @ Matrix.Rotation(a, 4, 'Z'))
    heads([(r * 1.09 * math.cos(math.radians(30 * k)), r * 1.09 * math.sin(math.radians(30 * k))) for k in range(12)], place @ T((0, 0, .020)), .006)
deck = (MID + HIGH) / 2
telescope(face(0, deck, -.195), .215, .27); lid = face(0, deck, -.195) @ T((-.225, 0, .27)) @ turned('Y', -112) @ T((.225, 0, 0)); lathe('Lid', [(.0005, .014), (.205, .014), (.224, .004), (.224, -.006), (.0005, -.006)], white, 80, place=lid); rod('Lid hinge', (-.226, -.05, 0), (-.226, .05, 0), .013, alu, 16, place=lid)
telescope(face(0, deck, .255), .125, .20); tracker(face(0, deck + .205, .455) @ turned('X', -35), .030)
# Around the body: radiators, boxes, patches of cells, trackers and aerials.
def louvers(w, h, place):
    block('Radiator', (w, h, .016), white, place=place, r=.003, at=(0, 0, .008)); n = max(3, round(h / .045))
    for k in range(n): block('Louver', (w - .05, .034, .003), alu, place=place @ T((0, -h / 2 + h * (k + .5) / n, .024)) @ turned('X', 24))
def patch_of_cells(w, h, place): block('Patch', (w, h, .010), alu, place=place, r=.002, at=(0, 0, .005)); sheet('Patch cells', w - .02, h - .02, cells, place @ T((0, 0, .0112)))
low = (LOW + MID) / 2
patch_of_cells(.33, .82, face(0, low + .16, .30)); unit(.30, .26, .10, white, face(0, low + .42, -.27)); unit(.24, .20, .13, gray, face(0, low + .10, -.30)); unit(.42, .16, .07, alu, face(0, low - .47, -.02)); lathe('Horn', [(.022, 0), (.024, .05), (.055, .13), (.050, .13), (.018, .05), (.0005, .05)], alu, 32, place=face(0, low - .20, -.12))
cable([(-.27, .29, .03), (-.27, .24, .055), (-.29, .21, .05)], .009, place=face(0, low)); cable([(-.18, .05, .03), (-.02, .03, .02), (.02, -.16, .02), (.03, -.38, .03)], .008, place=face(0, low)); cable([(.14, -.30, .012), (.08, -.40, .02), (.06, -.44, .05)], .007, place=face(0, low))
louvers(.62, .80, face(180, low + .14, -.12)); patch_of_cells(.22, .34, face(180, low + .36, .36)); unit(.22, .22, .11, gold, face(180, low - .04, .36)); unit(.50, .18, .08, gray, face(180, low - .48, .10)); louvers(.70, .40, face(180, deck)); tracker(face(180, deck + .10, .46) @ turned('X', -30), .034)
for turn in (90, 270): louvers(.40, .36, face(turn, deck, -.22)); patch_of_cells(.36, .30, face(turn, deck, .28))
for i in (-1, 1):
    for j in (-1, 1): nozzle(T((i * .47, j * .47, .135)) @ turned('X', 180), .024)
# On top: the dish, a tall aerial, and a ball under a white cover.
block('Top deck', (B - .02, B - .02, .020), alu, r=.004, at=(0, 0, HIGH + .010)); heads(edge_spots(B - .08, B - .08, .17), T((0, 0, HIGH + .020)), .006)
lathe('Dish mount', [(.24, HIGH + .02), (.24, HIGH + .045), (.15, HIGH + .07), (.13, HIGH + .15), (.17, HIGH + .17), (.0005, HIGH + .17)], gray, 64)
for k in range(3): a = math.radians(120 * k + 30); rod('Dish leg', (.40 * math.cos(a), .40 * math.sin(a), HIGH + .02), (.20 * math.cos(a), .20 * math.sin(a), HIGH + .23), .013, alu, 14)
dish(.76, .26, T((0, 0, HIGH + .27)), 16, 4); rod('Aerial', (.48, .48, HIGH + .02), (.53, .53, HIGH + 1.02), .007, alu, 12); lathe('Aerial foot', [(.030, 0), (.030, .03), (.014, .09), (.0005, .09)], black, 24, place=T((.48, .48, HIGH + .02))); lathe('White cover', [(.075, 0), (.075, .05), (.066, .088), (.040, .115), (.0005, .125)], white, 40, place=T((-.44, .44, HIGH + .02))); unit(.16, .13, .07, gold, T((-.43, -.43, HIGH + .02)))
# The wings: a flat framed root, then the panels.
TALL, LONG = 1.26, .98
def framed_root(L, W0, W1, place):
    """A plate with a big rounded hole, narrow at the hinge."""
    outer = rounded([(0, -W0 / 2), (L * .42, -W1 / 2), (L, -W1 / 2), (L, W1 / 2), (L * .42, W1 / 2), (0, W0 / 2)], [.03, .10, .012, .012, .10, .03], 7); inner = rounded([(L * .24, -W0 * .30), (L * .50, -W1 * .36), (L * .80, -W1 * .36), (L * .80, W1 * .36), (L * .50, W1 * .36), (L * .24, W0 * .30)], [.03, .07, .05, .05, .07, .03], 7); c = len(outer)
    v = [(p.x, p.y, z) for z in (-.007, .007) for loop in (outer, inner) for p in loop]; f = [q for k in range(c) for n in [(k + 1) % c] for q in ((k, n, c + n, c + k), (2 * c + k, 3 * c + k, 3 * c + n, 2 * c + n), (k, 2 * c + k, 2 * c + n, n), (c + k, c + n, 3 * c + n, 3 * c + k))]
    facing(thing('Wing root', v, f, white, place=place, smooth=30)); rod('Drive', (0, -W0 * .55, 0), (0, W0 * .55, 0), .020, black, 24, place=place); cable([(.0, .02, .008), (L * .15, .05, .012), (L * .2, W0 * .42, .011), (L * .5, W1 * .43, .011), (L * .95, W1 * .42, .011)], .005, tape, place)
def survey_wings(name, fold):
    c = library(name)
    for side_, cells_out in ((0, 90), (180, -90)):
        root = turned('Z', side_) @ T((B / 2 + .022, 0, low))
        for k, (x, y, a) in enumerate(folded([LONG / 2] + [LONG] * 4, 0, .020, fold)): q = root @ T((x, y, 0)) @ Matrix.Rotation(a, 4, 'Z') @ turned('X', cells_out); framed_root(LONG / 2, .34, TALL, q) if k == 0 else panel(LONG, TALL, q)
    return c
STAGES = [survey_wings(f'survey wings {k + 1}', fold) for k, fold in enumerate((0., .40))]; wings = survey_wings('survey wings', FOLD)
piece('survey'); copy(body, UP); copy(wings, UP)
piece('survey folding')
for x, stage in zip((-3.6, 1.5), STAGES): copy(body, T((x, 0, 0))); copy(stage, T((x, 0, 0)))
