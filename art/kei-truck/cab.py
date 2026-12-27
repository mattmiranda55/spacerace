"""The cab's skin, its doors and its windows. The doors are pieces of their own that turn at their front edge."""
WALL = .035
DOOR = tidy(rounded([(.375, .70), (.375, 1.04), (.335, 1.155), (-.005, 1.655), (-.455, 1.690), (-.480, .40), (-.330, .40), (-.330, .60), (-.05, .70)], [.10, .3, .12, .10, .06, .05, .03, .22, .2], 6))
SIDE_GLASS = tidy(rounded([(.285, 1.115), (.008, 1.590), (-.405, 1.615), (-.420, 1.115)], [.06, .07, .05, .045], 6))
FRONT_GLASS = tidy(rounded([(-.655, 1.165), (.655, 1.165), (.575, 1.665), (-.575, 1.665)], [.07, .07, .09, .09], 7))
BACK_GLASS = tidy(rounded([(-.40, 1.22), (.40, 1.22), (.37, 1.57), (-.37, 1.57)], .07, 6))
def across(name, outline, y0, y1, m): return prism(name, outline, y0, y1, m)
def along(name, outline, x0, x1, m): n = len(outline); return facing(thing(name, [(x, y, z) for x in (x0, x1) for y, z in outline], [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)], m, smooth=0))

cab = piece('cab'); shell = hull('Cab', white); room = hull('Room', roof_lining, WALL, .40, .095)
holes = [across('Side opening', SIDE_GLASS, -1, 1, white), along('Front opening', FRONT_GLASS, -.02, 1.2, white), along('Back opening', BACK_GLASS, -.9, -.40, white)]
arches = [lathe('Arch', [(.0005, .43), (.335, .43), (.335, .90), (.0005, .90)], under_black, 64, caps=True, place=T((0, 0, RADIUS)) @ (ALONG_Y if s > 0 else turned('X', 90))) for s in (-1, 1)]
mouth = block('Mouth', (.30, .92, .10), under_black, at=(.66, 0, .435), r=.0)
cut(shell, [room] + holes + arches + [mouth])
doors = []
for s, side in ((1, 'left'), (-1, 'right')):
    piece('door ' + side); d = shell.copy(); d.data = shell.data.copy(); d.name = 'Door ' + side; INTO.objects.link(d); t = across('Door tool', grown(DOOR, -.0025), s * .45, s * .95, white); cut(d, [t], 'INTERSECT'); gone(t); doors.append(d)
INTO = cab
t = [across('Door hole', grown(DOOR, .0025), s * .45, s * .95, white) for s in (-1, 1)]; cut(shell, t); gone(*t)

pane = hull('Pane', glass, .012, .42); inner = hull('Pane inside', glass, .017, .41); cut(pane, [inner]); gone(inner)
def window(name, tool_, into):
    global INTO
    was = INTO; INTO = bpy.data.collections[KIND + into]; g = pane.copy(); g.data = pane.data.copy(); g.name = name; INTO.objects.link(g); cut(g, [tool_], 'INTERSECT'); gone(tool_); INTO = was; return g
window('Windshield', along('Tool', grown(FRONT_GLASS, .006), -.02, 1.2, glass), 'cab'); window('Back window', along('Tool', grown(BACK_GLASS, .006), -.9, -.40, glass), 'cab')
for s, side in ((1, 'left'), (-1, 'right')): window('Door window', across('Tool', grown(SIDE_GLASS, .006), s * .45, s * .95, glass), 'door ' + side)
gone(room, pane, mouth, *holes, *arches)

SEAL = [(-.013, -.010), (.013, -.010), (.011, .004), (.004, .007), (-.004, .007), (-.011, .004)]
def seal(name, places, into, m=None):
    global INTO
    was = INTO; INTO = bpy.data.collections[KIND + into]; sweep(name, [q.translation for q in places], SEAL, m or rubber, up=[q.col[1].xyz for q in places], closed=True); INTO = was
seal('Windshield seal', [on_front(y, z) for y, z in spread(FRONT_GLASS)], 'cab'); seal('Back seal', [frame((back_x(z), y, z), (-1, 0, 0)) for y, z in spread(BACK_GLASS)], 'cab')
for s, side in ((1, 'left'), (-1, 'right')): seal('Window seal', [on_side(x, z, s) for x, z in spread(SIDE_GLASS)], 'door ' + side)

for s, side in ((1, 'left'), (-1, 'right')):
    INTO = cab; lip = [on_side(.343 * math.cos(math.radians(a)), RADIUS + .343 * math.sin(math.radians(a)), s) for a in range(4, 177, 6)]; sweep('Arch lip', [q.translation for q in lip], [(-.012, -.010), (.012, -.010), (.010, .010), (-.004, .012)], white, up=[q.col[1].xyz for q in lip])
    v = [(r * math.cos(math.radians(a)), y, RADIUS + r * math.sin(math.radians(a))) for y, r in ((s * .735, .338), (s * .40, .338), (s * .40, .02)) for a in range(-12, 193, 6)]; n = len(v) // 3; thing('Arch liner', v, [(j * n + k, j * n + k + 1, (j + 1) * n + k + 1, (j + 1) * n + k) for j in range(2) for k in range(n - 1)], under_black)
    block('Mud flap', (.012, .20, .20), rubber, at=(-.385, s * .62, .30), r=.004)
    INTO = bpy.data.collections[KIND + 'door ' + side]
    q = on_side(-.385, .985, s); prism('Handle cup', round_rect(.150, .052, .020), -.012, .003, dark, place=q); prism('Handle', round_rect(.120, .022, .010), .001, .017, dark, place=q @ T((0, 0, .006))); q = on_side(-.385, .915, s); lathe('Lock', [(.0005, .004), (.011, .004), (.013, 0)], metal, 24, place=q @ ALONG_Y)
    crease = [on_side(x, .885, s) for x in [.360 - .835 * k / 24 for k in range(25)]]; sweep('Crease', [q.translation for q in crease], [(-.0065, -.004), (.0065, -.004), (.004, .0045), (-.004, .0045)], white, up=[q.col[1].xyz for q in crease])
    root = V((.300, s * (side_y(1.14) - .01), 1.150)); tip = root + V((.045, s * .150, .055)); sweep('Mirror arm', curve([root, root + V((.03, s * .07, .005)), tip], 8), round_rect(.030, .022, .009), dark); q = T(tip + V((-.005, s * .02, .035))) @ turned('Z', s * 12); block('Mirror', (.065, .135, .215), dark, place=q, r=.024); block('Mirror glass', (.004, .112, .188), mirror, place=q, at=(-.0325, 0, 0), r=.0)
    # The hinge side of the triangle where the mirror stands.
    prism('Mirror foot', [tuple(p) for p in rounded([(.312, 1.105), (.238, 1.232), (.200, 1.105)], .012, 4)], s * (side_y(1.15) - .02), s * (side_y(1.15) + .006), dark)
INTO = cab
block('Beacon foot', (.17, .17, .025), dark, at=(-.22, 0, 1.842), r=.008); lathe('Beacon', [(.066, 1.85), (.066, 1.915), (.055, 1.945), (.03, 1.958), (.0005, 1.96)], amber, 48, place=T((-.22, 0, 0))); lathe('Beacon ring', [(.069, 1.852), (.072, 1.856), (.072, 1.866), (.069, 1.870)], dark, 48, place=T((-.22, 0, 0)))
