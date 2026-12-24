"""The trunk: an open barrel behind the heat shield. One half is solar cells, the other sheds heat, and four fins keep it straight in an escape."""
piece('trunk')
TOP, FOOT, WIDE_AT = -.50, -4.55, 2.12
def barrel(turn, z): a = math.radians(turn); return frame((WIDE_AT * math.cos(a), WIDE_AT * math.sin(a), z), (math.cos(a), math.sin(a), 0))
cell = paint('solar cell', '#05070e', .09, .0, coat=1., edge=0); cell_line = paint('cell line', '#4a505c', .35, .8, edge=0); inside_trunk = paint('trunk inside', '#a7a9ab', .5, grain=.1, wear=.4)
lathe('Barrel', [(WIDE_AT - .01, TOP), (WIDE_AT, TOP - .012), (WIDE_AT, FOOT + .012), (WIDE_AT - .012, FOOT), (WIDE_AT - .045, FOOT), (WIDE_AT - .055, FOOT + .02), (WIDE_AT - .055, TOP)], [shell_white], 256)
lathe('Trunk inside', [(WIDE_AT - .058, FOOT + .03), (WIDE_AT - .058, TOP - .10), (.0005, TOP - .10)], inside_trunk, 160); lathe('Trunk joint', [(2.20, -.37), (2.02, -.42), (2.02, -.52)], black, 192)
for z in (-1.5, -2.5, -3.5, FOOT + .10): lathe('Trunk hoop', [(WIDE_AT - .060, z - .04), (WIDE_AT - .13, z - .035), (WIDE_AT - .13, z + .035), (WIDE_AT - .060, z + .04)], inside_trunk, 160)
for k in range(24): a = math.radians(15 * k + 7.5); rod('Trunk rib', ((WIDE_AT - .08) * math.cos(a), (WIDE_AT - .08) * math.sin(a), FOOT + .05), ((WIDE_AT - .08) * math.cos(a), (WIDE_AT - .08) * math.sin(a), TOP - .12), .022, inside_trunk, 8)
# The solar half, on the far side from the hatch.
LOW, HIGH = FOOT + .07, TOP - .16
for a0, a1 in ((2.6, 87.4), (92.6, 177.4)):
    patch('Solar panel', a0, a1, LOW, HIGH, cell, .010, barrel, True)
    for k in range(20): a = a0 + (a1 - a0) * k / 19; trace([(a, LOW), (a, HIGH)], 'Cell line', [(-.0022 if k % 4 else -.005, .0), (.0022 if k % 4 else .005, .0), (.0022 if k % 4 else .005, .0015), (-.0022 if k % 4 else -.005, .0015)], cell_line, barrel, .0102)
    for k in range(25): z = LOW + (HIGH - LOW) * k / 24; w = .0022 if k % 6 else .005; trace([(a0 + (a1 - a0) * j / 34, z) for j in range(35)], 'Cell line', [(-w, 0), (w, 0), (w, .0015), (-w, .0015)], cell_line, barrel, .0102)
# The white half: upright panels with gaps between them.
for a0, a1 in ((-177.4, -92.6), (-87.4, -2.6)):
    n = 11
    for k in range(n): a = a0 + (a1 - a0) * k / n; patch('Radiator', a + .22, a + (a1 - a0) / n - .22, LOW, HIGH, shell_white, .014, barrel, True)
for k in (-1, 1): trace([(-90 + k * 2.0, LOW), (-90 + k * 2.0, HIGH)], 'Red line', [(-.007, 0), (.007, 0), (.007, .002), (-.007, .002)], red, barrel, .002)
q = barrel(-63, -2.45); prism('Port plate', round_rect(.34, .52, .10), .012, .030, gray, place=q); prism('Port', round_rect(.24, .42, .10), .020, .0315, black, place=q); lathe('Port cap', [(.075, .0), (.075, .012), (.0005, .016)], metal, 40, place=q @ Matrix.Translation((0, .031, .06)) @ FLAT)
for k in range(12): a = 30 * k + 15; prism('Notch', round_rect(.13, .07, .008), .004, .018, black, place=barrel(a, TOP - .075))
# Fins.
for a in (-90, 0, 90, 180):
    m = barrel(a, 0) @ Matrix.Rotation(math.pi / 2, 4, 'Z'); outer = [(0, -1.45), (.66, -2.62), (.70, -2.75), (.70, -4.36), (.64, -4.44), (0, -4.44)]
    for flat, half, mat_ in ((outer, .026, shell_white if a == -90 else black if a == 90 else gray),): o = prism('Fin', [(-.03 + x if x == 0 else x, z) for x, z in flat], -half, half, mat_, place=m); b = o.modifiers.new('Edge', 'BEVEL'); b.width = .018; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(50)
    sweep('Fin root', [barrel(a, z) @ V((0, .012, 0)) for z in (-.95, -1.10, -1.45, -2.5, -4.44)], round_rect(.15, .060, .024), shell_white if a == -90 else black if a == 90 else gray, up=barrel(a, 0).col[1].xyz)
# The arm that carries power and air between the trunk and the capsule.
a = -62; pts = [barrel(a, -1.35) @ V((0, .05, 0)), barrel(a, -.75) @ V((0, .09, 0)), barrel(a, -.45) @ V((0, .22, 0)), out(a, -.05) @ V((0, .10, 0)), out(a, .22) @ V((0, .015, 0))]
sweep('Umbilical', curve(pts, 10), round_rect(.24, .13, .05), shell_white, up=barrel(a, 0).col[1].xyz)
