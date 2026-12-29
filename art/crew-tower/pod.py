"""The round room at the end of the walkway, where the crew gets ready, and the folding hood that closes against the capsule."""
def on_pod(turn, z, r): a = math.radians(turn); return frame((POD + r * math.cos(a), r * math.sin(a), z), (math.cos(a), math.sin(a), 0))  # y points out of the room.
PORTS_AT, PORT_Z, PORT_R = ROOM['ports'], 1.52, .30
TO_DOOR = T((POD, 0, 0)) @ turned('Z', DOOR_AT - 180) @ T((-POD, 0, 0))  # What belongs to the way to the capsule is drawn as if that were straight across from the hall.
def at_door(o): o.matrix_world = TO_DOOR @ o.matrix_world; return o
piece('pod')
FAR = [(.0005, -.62), (1.10, -.60), (1.72, -.46), (1.98, -.22), (POD_R, -.02), (POD_R, 2.22), (1.99, 2.42), (1.80, 2.62), (1.46, 2.80)]; NEAR = [(1.46, 2.60), (ROOM_R, 2.42), (ROOM_R, -.10), (.0005, -.10)]
shell_ = lathe('Pod shell', FAR + NEAR, cream, 192, place=T((POD, 0, 0)))
door_tool = shifted(oval(1.42, 2.20, .30), 0, 1.0); HATCH_WAY = shifted(oval(1.34, 2.08, .34), 0, .94)
carve(shell_, [across('Tool', door_tool, POD + 1.2, POD + 2.4, frame_black), at_door(across('Tool', HATCH_WAY, POD - 2.4, POD - 1.2, frame_black))] + [lathe('Tool', [(PORT_R + .03, -.30), (PORT_R + .03, .60)], frame_black, 96, place=on_pod(a, PORT_Z, ROOM_R) @ LAID, caps=True) for a in PORTS_AT])
for a in PORTS_AT:
    q = on_pod(a, PORT_Z, ROOM_R) @ LAID; lathe('Port frame', [(PORT_R + .12, .10), (PORT_R + .12, -.062), (PORT_R + .105, -.078), (PORT_R + .060, -.084), (PORT_R + .015, -.070), (PORT_R, -.040), (PORT_R, .12), (PORT_R + .03, .12)], frame_black, 128, place=q); lathe('Port ring', [(PORT_R + .050, -.080), (PORT_R + .048, -.094), (PORT_R + .028, -.094), (PORT_R + .018, -.068)], brass, 128, place=q)
    lathe('Port pane', [(PORT_R + .02, .150), (.0005, .150)], pane, 96, place=q); [lathe('Port stud', [(.011, 0), (.010, .006), (.0005, .009)], brass, 16, place=q @ T(((PORT_R + .082) * math.cos(math.pi * (k + .5) / 4), (PORT_R + .082) * math.sin(math.pi * (k + .5) / 4), -.079)) @ turned('X', 180)) for k in range(8)]
    q = on_pod(a, PORT_Z, POD_R) @ LAID; lathe('Port rim', [(PORT_R - .01, -.02), (PORT_R - .01, .022), (PORT_R + .02, .036), (PORT_R + .055, .030), (PORT_R + .07, -.02)], brass, 96, place=q); [lathe('Port bolt', [(.009, 0), (.008, .006), (.0005, .007)], chrome, 8, place=q @ T(((PORT_R + .037) * math.cos(math.pi * k / 6), (PORT_R + .037) * math.sin(math.pi * k / 6), .031))) for k in range(12)]
# Its orange saucer roof, like the one on the tower.
at_pod = T((POD, 0, 0)); lathe('Pod roof', [(1.40, 2.78), (2.10, 2.60), (2.18, 2.66), (2.12, 2.74), (1.10, 3.04), (.36, 3.16), (.24, 3.26)], poppy, 160, place=at_pod); lathe('Pod knob', [(.0005, 3.52), (.09, 3.50), (.14, 3.42), (.14, 3.36), (.09, 3.28), (.0005, 3.26)], brass, 48, place=at_pod)
for a0, a1 in ROOM['stripes']: arc('Pod stripe', [(POD_R - .01, .62), (POD_R + .004, .62), (POD_R + .004, .80), (POD_R - .01, .80)], a0, a1, poppy, POD); arc('Pod stripe', [(POD_R - .01, .55), (POD_R + .004, .55), (POD_R + .004, .585), (POD_R - .01, .585)], a0, a1, navy, POD)
lathe('Pod belt', [(POD_R, -.05), (POD_R + .03, -.03), (POD_R + .03, .03), (POD_R, .05)], brass, 192, place=at_pod)
for turn_ in ROOM['marks']: mark_on(lambda x, y, lift, e=turn_: on_pod(e + math.degrees(x / POD_R), 1.52 + y, POD_R + lift) @ V((0, 0, 0)), .82, navy, cream)
run('Way through', shifted(oval(1.425, 2.205, .30), 0, 1.0), [POD + 1.88, HALL0 - .02], frame_black, closed=True); run('Way floor', [(-.72, .0), (.72, .0)], [POD + 1.5, HALL0], mat_black)

piece('pod inside')
floor_r = ROOM_R - .10; lathe('Room floor', [(floor_r, 0), (.0005, 0)], mat_black, 128, place=at_pod); [lathe('Floor ring', [(r - .008, .0), (r - .006, .004), (r + .006, .004), (r + .008, .0)], mat_black, 96, place=at_pod) for r in [.62 + .055 * k for k in range(17)]]
lathe('Floor inlay', [(.565, .001), (.565, .004), (.577, .004), (.577, .001)], brass, 128, place=at_pod); mark_on(at_pod @ T((0, 0, .003)) @ turned('Z', 90) @ turned('X', 90) @ Matrix.Diagonal((1, 1, 1, 1)), .98, dial_white, mat_black)
GAPS = ROOM['gaps']  # The room's sides, between its doorways.
for a0, a1 in GAPS:
    arc('Room floor light', [(ROOM_R - .10, .02), (ROOM_R - .035, .11), (ROOM_R - .03, .11), (ROOM_R - .09, .015)], a0, a1, glow_white, POD, ends=False); arc('Room kick', [(ROOM_R - .11, 0), (ROOM_R - .115, .022), (ROOM_R - .10, .024), (ROOM_R - .09, 0)], a0, a1, frame_black, POD)
# The ceiling: a ring of light in a cove, and one large round lamp.
lathe('Ceiling dish', [(ROOM_R, 2.36), (1.60, 2.37), (1.56, 2.45), (1.42, 2.50), (1.36, 2.42), (1.30, 2.40), (.70, 2.44), (.66, 2.42)], panel_white, 160, place=at_pod); lathe('Ring light', [(1.545, 2.452), (1.43, 2.492), (1.37, 2.43)], glow_white, 160, place=at_pod); lathe('Lamp rim', [(.68, 2.43), (.67, 2.395), (.645, 2.385), (.62, 2.395), (.62, 2.44)], brass, 128, place=at_pod); lathe('Lamp', [(.63, 2.415), (.40, 2.385), (.0005, 2.37)], glow_soft, 96, place=at_pod)
lathe('Ceiling bead', [(1.355, 2.415), (1.345, 2.405), (1.335, 2.413)], brass, 160, place=at_pod)
for k in range(8): lathe('Ceiling vent', [(.055, 0), (.050, -.010), (.036, -.012), (.032, -.003), (.018, -.004), (.0005, -.014)], panel_white, 32, place=at_pod @ turned('Z', 45 * k + 22.5) @ T((1.0, 0, 2.421)))
def bench(a0, a1):
    arc('Bench', [(ROOM_R, .12), (ROOM_R - .36, .12), (ROOM_R - .40, .16), (ROOM_R - .40, .40), (ROOM_R, .40)], a0, a1, panel_white, POD, 30); arc('Cushion', [(ROOM_R, .40), (ROOM_R - .40, .40), (ROOM_R - .425, .415), (ROOM_R - .425, .455), (ROOM_R - .39, .475), (ROOM_R, .475)], a0 + .3, a1 - .3, cushion, POD, 30)
    q = [V((POD + (ROOM_R - .41) * math.cos(math.radians(a)), (ROOM_R - .41) * math.sin(math.radians(a)), .474)) for a in [a0 + (a1 - a0) * k / 40 for k in range(41)]]; sweep('Piping', q, circle(.006, 8), orange)
    m = round((a1 - a0) / 16); [arc('Bench seam', [(ROOM_R - .402, .16), (ROOM_R - .4015, .16), (ROOM_R - .4015, .40), (ROOM_R - .402, .40)], a0 + (a1 - a0) * k / m - .12, a0 + (a1 - a0) * k / m + .12, joint, POD) for k in range(1, m)]
for a0, a1 in ROOM['benches']: bench(a0, a1)
BOARD, GEAR = ROOM['board'], ROOM['gear']
def on_wall_(turn, z): return on_pod(turn, z, ROOM_R) @ turned('Z', 180)  # On the room's wall, with y toward the middle of the room.
# One wall is left clean with our planet on it, for crews to sign.
mark_on(lambda x, y, lift: on_pod(BOARD - math.degrees(x / ROOM_R), 1.90 + y, ROOM_R - .014 - lift) @ V((0, 0, 0)), .42, navy, dial_white)
arc('Signing board', [(ROOM_R, .86), (ROOM_R - .014, .87), (ROOM_R - .014, 2.13), (ROOM_R, 2.14)], BOARD - 17, BOARD + 17, dial_white, POD); arc('Pen shelf', [(ROOM_R, .80), (ROOM_R - .055, .80), (ROOM_R - .060, .83), (ROOM_R - .050, .83), (ROOM_R - .046, .812), (ROOM_R, .812)], BOARD - 10, BOARD + 10, brass, POD)
for k, m in enumerate((navy, orange, frame_black)): a = BOARD - 4 + 3.4 * k; q = on_wall_(a, .824); rod('Pen', (-.045, .030, 0), (.045, .030, 0), .0055, m, 12, place=q)
# The other holds what's needed in a hurry: two extinguishers, masks and a telephone.
arc('Gear board', [(ROOM_R, .56), (ROOM_R - .016, .57), (ROOM_R - .016, 2.13), (ROOM_R, 2.14)], GEAR - 17, GEAR + 17, frame_black, POD)
for a in (-10, -3.5):
    q = on_wall_(GEAR + a, .66) @ T((0, .095, 0)); lathe('Extinguisher', [(.0005, 0), (.052, .004), (.058, .02), (.058, .34), (.045, .385), (.020, .405), (.020, .43), (.0005, .43)], poppy, 48, place=q); lathe('Valve', [(.022, .43), (.024, .45), (.016, .475), (.0005, .48)], chrome, 24, place=q); block('Trigger', (.018, .10, .012), frame_black, place=q, at=(0, .02, .49), r=.004); sweep('Hose', curve([(.02, 0, .455), (.075, .01, .43), (.080, .02, .30), (.066, .03, .18)], 8), circle(.009, 10), frame_black, place=q); [block('Clasp', (.13, .11, .022), chrome, place=q, at=(0, -.035, z), r=.006) for z in (.10, .29)]
for k, a in enumerate((-12, -4, 4, 12)):
    q = on_wall_(GEAR + a, 1.60) @ T((0, .02, 0)); lathe('Mask hook', [(.014, 0), (.014, .05), (.020, .055), (.018, .066), (.0005, .068)], chrome, 20, place=q @ T((0, 0, .20)) @ LAID); w = q @ T((0, .060, .02)); lathe('Mask', [(.074, -.03), (.082, .0), (.072, .035), (.044, .062), (.030, .066)], orange, 48, place=w @ LAID @ Matrix.Diagonal((.92, 1.2, 1, 1))); lathe('Mask eye', [(.064, .040), (.042, .064), (.0005, .070)], frame_black, 40, place=w @ T((0, .002, .02)) @ LAID @ Matrix.Diagonal((1, .72, 1, 1))); lathe('Filter', [(.030, .05), (.032, .10), (.028, .108), (.0005, .108)], chrome, 32, place=w @ T((0, .002, -.055)) @ LAID); sweep('Mask strap', curve([(-.066, .0, .05), (-.045, -.02, .13), (0, -.03, .185), (.045, -.02, .13), (.066, .0, .05)], 8), round_rect(.016, .004, .001), frame_black, up=(0, 1, 0), place=w)
q = on_wall_(GEAR + 8, .98) @ T((0, .018, 0)); block('Telephone', (.17, .06, .27), poppy, place=q, at=(0, .03, 0), r=.018); [lathe('Key', [(.012, 0), (.011, .005), (.0005, .006)], dial_white, 16, place=q @ T((.036 + .030 * (i - 1), .060, -.055 - .034 * j)) @ LAID) for i in range(3) for j in range(3)]
sweep('Handset', curve([(-.052, .088, .125), (-.052, .108, .09), (-.052, .112, .0), (-.052, .108, -.09), (-.052, .088, -.125)], 8), round_rect(.040, .026, .010), frame_black, up=(0, 1, 0), place=q); [lathe('Earpiece', [(.027, 0), (.029, .018), (.022, .030), (.0005, .032)], frame_black, 28, place=q @ T((-.052, .062, z)) @ LAID) for z in (-.115, .115)]
sweep('Telephone cord', [(-.052 + .012 * math.cos(2.4 * k) + .06 * math.sin(math.pi * k / 90), .070 + .012 * math.sin(2.4 * k), -.13 - .20 * math.sin(math.pi * k / 90) + .02 * k / 90) for k in range(91)], circle(.004, 6), poppy, up=(.1, .2, 1), place=q)
block('Lit sign', (.24, .03, .075), frame_black, place=on_pod(DOOR_AT, 2.20, ROOM_R - .02) @ turned('Z', 180), r=.012); block('Lit sign glass', (.20, .006, .045), lit_amber, place=on_pod(DOOR_AT, 2.20, ROOM_R - .02) @ turned('Z', 180), at=(0, .016, 0), r=.002)
for y, z in ((-.86, 1.25), (.86, 1.25)):  # A grab bar on each side of the way to the hatch.
    a = DOOR_AT - math.degrees(math.asin(y / ROOM_R)); q = on_wall_(a, z); sweep('Grab bar', rounded([(0, -.01, -.30), (0, .075, -.27), (0, .075, .27), (0, -.01, .30)], .05, 8, False), circle(.016, 16), frame_black, up=(1, 0, 0), place=q); rod('Grab grip', (0, .075, -.17), (0, .075, .17), .0205, orange, 20, place=q); [lathe('Grab foot', [(.032, 0), (.030, .010), (.0005, .011)], chrome, 24, place=q @ T((0, .0, e)) @ LAID) for e in (-.295, .295)]
def inner_x(y): return math.sqrt(ROOM_R ** 2 - (abs(y) + .03) ** 2) - .008
sweep('Hatch way frame', [TO_DOOR @ V((POD - inner_x(y), y, z)) for y, z in arch(HATCH_WAY)], round_rect(.055, .044, .012), orange, up=TO_DOOR.to_3x3() @ V((1, 0, 0))); sweep('Hall way frame', [V((POD + inner_x(y), y, z)) for y, z in arch(door_tool)], round_rect(.055, .044, .012), orange, up=(-1, 0, 0))

piece('hood')
def pod_x(y): return POD - math.sqrt(POD_R ** 2 - y * y)
FOLDS = 8; HOOD = [(y, z) for y, z in shifted(oval(1.40, 2.14, .36, 12), 0, .94)]; dense = []
for a, b in zip(HOOD, HOOD[1:] + HOOD[:1]): c_n = max(1, int(math.dist(a, b) / .09)); dense += [(a[0] + (b[0] - a[0]) * k / c_n, a[1] + (b[1] - a[1]) * k / c_n) for k in range(c_n)]
def grown_(e): return [(y * (1 + e / .70), .94 + (z - .94) * (1 + e / 1.07)) for y, z in dense]
rings_ = []
for k in range(2 * FOLDS + 1): t = k / (2 * FOLDS); e = .13 if k % 2 else .045; rings_.append([V((pod_x(y) * (1 - t) + (skin_x(y, z) + .05) * t, y, z)) for y, z in grown_(e)])
at_door(loft('Hood folds', rings_, rubber, smooth=20)); at_door(loft('Hood lining', [[V((pod_x(y) * (1 - t) + (skin_x(y, z) + .04) * t, y, z)) for y, z in grown_(.0)] for t in (0, .5, 1)], frame_black))
sweep('Hood lip', [V((skin_x(y, z) + .035, y, z)) for y, z in grown_(.05)], round_rect(.15, .07, .030), rubber, up=(1, 0, 0), closed=True, place=TO_DOOR); sweep('Hood collar', [V((pod_x(y) - .03, y, z)) for y, z in grown_(.07)], round_rect(.17, .10, .025), frame_black, up=(1, 0, 0), closed=True, place=TO_DOOR)
steps_ = [-.60 + .1 * k for k in range(13)]; at_door(loft('Hood floor', [[V((pod_x(y) + .45, y, .004)) for y in steps_], [V((skin_x(y, 0) + .06, y, .004)) for y in steps_]], mat_black, closed=False))
