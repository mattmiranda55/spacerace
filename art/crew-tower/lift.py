"""The lift. The cab is built round its own middle, with its floor at 0 and its doors toward -x."""
LW, LH, LOUT = .96, 2.32, .06  # Half as wide as it is inside, how tall, and its wall.
def cab_wall(p): return p
cab = library('lift cab')
CORNER = [(p.x, p.y) for p in rounded([(-LW, -LW, 0), (LW, -LW, 0), (LW, LW, 0), (-LW, LW, 0)], .16, 10)]; BIGGER = [(x * (1 + LOUT / LW), y * (1 + LOUT / LW)) for x, y in CORNER]; n = len(CORNER)
v = [(x, y, z) for ring_ in (BIGGER, CORNER) for z in (0., LH) for x, y in ring_]; f = []
for k in range(n): j = (k + 1) % n; f += [(k, j, n + j, n + k), (2 * n + k, 3 * n + k, 3 * n + j, 2 * n + j), (k, 2 * n + k, 2 * n + j, j), (n + k, n + j, 3 * n + j, 3 * n + k)]
walls_ = thing('Cab walls', v, f, panel_white, smooth=0); facing(walls_); walls_.data.polygons.foreach_set('use_smooth', [True] * len(walls_.data.polygons)); walls_.data.set_sharp_from_angle(angle=math.radians(40))
VIEW, SMALL = shifted(oval(1.36, .98, .30), 0, 1.52), shifted(oval(.80, .98, .30), .16, 1.52)
carve(walls_, [across('Tool', VIEW, .5, 1.5, frame_black), prism('Tool', SMALL, .5, 1.5, frame_black), prism('Tool', SMALL, -1.5, -.5, frame_black), across('Tool', [(-.60, -.1), (.60, -.1), (.60, 2.10), (-.60, 2.10)], -1.5, -.5, frame_black)])
sweep('View frame', [V((LW - .002, y * 1.02, 1.52 + (z - 1.52) * 1.02)) for y, z in VIEW], round_rect(.055, .024, .010), frame_black, up=(-1, 0, 0), closed=True); across('View pane', VIEW, LW + .030, LW + .034, pane); sweep('View bead', [V((LW - .012, y * 1.055, 1.52 + (z - 1.52) * 1.06)) for y, z in VIEW], circle(.007, 8), brass, up=(-1, 0, 0), closed=True)
for s in (-1, 1): sweep('Side frame', [V((x, s * (LW - .002), z)) for x, z in SMALL], round_rect(.055, .024, .010), frame_black, up=(0, -s, 0), closed=True); prism('Side pane', SMALL, s * (LW + .030), s * (LW + .034), pane)
lathe('Cab floor', [(1.42, 0), (.0005, 0)], mat_black, 4, place=T((0, 0, .001)) @ turned('Z', 45)); boxes('Cab floor rib', [(-.88 + .055 * k, 0, .004, .024, 1.80, .006) for k in range(33) if abs(-.88 + .055 * k) > .52], mat_black)
lathe('Floor disc', [(.50, .002), (.50, .010), (.0005, .010)], mat_black, 96); lathe('Floor inlay', [(.50, .003), (.512, .003), (.512, .011), (.50, .011)], brass, 96); mark_on(T((0, 0, .010)) @ turned('Z', -90) @ turned('X', 90), .84, dial_white, mat_black)
def round_cab(inset, z0, z1, m, name): r = [(x * (1 - inset / LW), y * (1 - inset / LW)) for x, y in CORNER]; return loft(name, [[V((x, y, z0)) for x, y in r], [V((x, y, z1)) for x, y in r]], m)
def follow(inset, z, name, prof, m):
    """Goes round the walls, but not past the doors."""
    r = [V((x * (1 - inset / LW), y * (1 - inset / LW), z)) for x, y in CORNER]; k0 = next(i for i in range(len(r)) if r[i].x > -LW * .9 and r[i - 1].x < -LW * .9 or i == len(r) - 1)
    line_ = sorted((p for p in r), key=lambda p: math.atan2(-p.y, -p.x) % (2 * math.pi)); line_ = [V((-LW + inset, -.70, z))] + [p for p in line_ if p.x > -LW + inset + .001 or abs(p.y) > .69][::1] + [V((-LW + inset, .70, z))]
    line_ = [p for i, p in enumerate(line_) if not i or (p - line_[i - 1]).length > .004]; line_.sort(key=lambda p: (math.atan2(p.y, p.x) + math.pi) % (2 * math.pi)); return sweep(name, line_, prof, m)
follow(.075, .90, 'Cab rail', circle(.021, 16), orange); follow(.012, .09, 'Cab floor light', round_rect(.022, .075, .006), glow_white); follow(.008, .155, 'Cab bead', circle(.006, 8), brass); follow(.010, .040, 'Cab kick', round_rect(.016, .040, .004), frame_black)
for x, y in ((.885, -.55), (.885, .55), (.0, -.885), (.0, .885), (-.62, -.885), (-.62, .885)): d = V((1, 0, 0)) if abs(x) > .8 else V((0, math.copysign(1, y), 0)); rod('Rail arm', (x, y, .90), V((x, y, .90)) + d * .08, .010, chrome, 12)
thing('Cab ceiling', [(x, y, LH - .03) for x, y in CORNER], [tuple(range(n))], panel_white, smooth=0); lathe('Cab lamp rim', [(.60, LH - .03), (.59, LH - .065), (.565, LH - .075), (.54, LH - .065), (.54, LH - .03)], brass, 96); lathe('Cab lamp', [(.55, LH - .045), (.35, LH - .07), (.0005, LH - .08)], glow_soft, 96)
thing('Cab roof', [(x, y, LH + .04) for x, y in BIGGER], [tuple(range(n))], mount_gray, smooth=0); block('Cab beam', (.16, 2.02, .22), mount_gray, at=(0, 0, LH + .15), r=.02); lathe('Cab pulley', [(.16, -.03), (.16, .03), (.13, .03), (.13, -.03)], chrome, 32, place=T((0, 0, LH + .36)) @ turned('X', 90), closed=True)
# Two buttons, up and down, on a brass plate beside the doors. The dial over the doors shows where the cab is.
q = frame((-LW + .001, .712, 1.16), (1, 0, 0)); prism('Button plate', oval(.13, .36, .05, 8), 0, .008, brass, place=q); [lathe('Plate screw', [(.006, 0), (.005, .003), (.0005, .0035)], chrome, 12, place=q @ T((x, .008, z)) @ LAID) for x in (-.040, .040) for z in (-.155, .155)]
for z, way, m in ((.085, 1, lit_amber), (-.075, -1, dial_white)):
    lathe('Button ring', [(.052, .006), (.050, .022), (.044, .024), (.042, .012)], chrome, 48, place=q @ T((0, 0, z)) @ LAID); lathe('Button', [(.041, .008), (.040, .028), (.034, .033), (.0005, .034)], m, 48, place=q @ T((0, 0, z)) @ LAID); prism('Arrow', [(-.018, z - .011 * way), (.018, z - .011 * way), (0, z + .017 * way)], .0342, .0350, navy, place=q)
def half_dial(q):
    """A half-moon dial: the ground at one end, the walkway at the other."""
    half = [(.20 * math.cos(math.pi * k / 40), .20 * math.sin(math.pi * k / 40)) for k in range(41)]; prism('Dial back', [(x * 1.12, z * 1.12 - .02) for x, z in half] + [(-.224, -.045), (.224, -.045)], 0, .014, brass, place=q); prism('Dial face', half + [(-.20, -.018), (.20, -.018)], .010, .0165, dial_white, place=q)
    for k in range(11): a = math.radians(12 + 15.6 * k); r0 = .150 if k % 5 else .138; prism('Dial line', [(r * math.cos(a) + w * math.sin(a), r * math.sin(a) - w * math.cos(a)) for r, w in ((r0, -.0022), (.178, -.0022), (.178, .0022), (r0, .0022))], .0165, .0172, navy, place=q)
    a = math.radians(168); prism('Dial hand', [(-.03 * math.cos(a) + .006 * math.sin(a), -.03 * math.sin(a) - .006 * math.cos(a)), (.150 * math.cos(a), .150 * math.sin(a)), (-.03 * math.cos(a) - .006 * math.sin(a), -.03 * math.sin(a) + .006 * math.cos(a))], .020, .022, orange, place=q); lathe('Dial hub', [(.014, .016), (.014, .024), (.010, .028), (.0005, .029)], brass, 24, place=q @ LAID)
half_dial(frame((-LW + .001, 0, 2.115 - .0), (1, 0, 0)) @ T((0, 0, .015)) @ Matrix.Diagonal((.72, 1, .72, 1)))
def leaf(name, x, y0, y1, open_, z1=2.10):
    """A sliding door with a tall window, moved open_ meters along y."""
    y0 += open_; y1 += open_; wide = y1 - y0; mid = (y0 + y1) / 2; o = across(name, [(y0, .012), (y1, .012), (y1, z1), (y0, z1)], x - .018, x + .018, cream); hole = shifted(oval(.26, 1.02, .13), mid, 1.34); carve(o, [across('Tool', hole, x - .1, x + .1, frame_black)]); across(name + ' pane', hole, x - .003, x + .003, pane)
    for e in (-1, 1): sweep(name + ' rim', [V((x + e * .018, y, z)) for y, z in hole], round_rect(.026, .012, .004), brass, up=(e, 0, 0), closed=True); across(name + ' stripe', [(y0, .56), (y1, .56), (y1, .70), (y0, .70)], x + e * .0185 - .0006, x + e * .0185 + .0006, poppy)
OPEN = .56
for s in (-1, 1): leaf('Cab door', -LW - .035, *((-.60, 0.) if s < 0 else (0., .60)), s * OPEN)

front = library('lift front')  # Round the shaft's doors, on every floor where it stops. Its middle is the cab's middle.
FX = -LW - .17; face_ = across('Front wall', [(-1.32, 0), (1.32, 0), (1.32, 2.78), (-1.32, 2.78)], FX - .05, FX + .02, cream); carve(face_, [across('Tool', shifted(oval(1.20, 2.40, .16), 0, .92), FX - .2, FX + .2, frame_black)])
sweep('Front frame', [V((FX - .052, y, z)) for y, z in arch(shifted(oval(1.25, 2.45, .17), 0, .92))], round_rect(.07, .034, .012), poppy, up=(-1, 0, 0)); [across('Front stripe', [(a, z0), (b, z0), (b, z1), (a, z1)], FX - .0515, FX - .0505, m) for z0, z1, m in ((.62, .80, poppy), (.55, .585, navy)) for a, b in ((-1.32, -.67), (.67, 1.32))]
half_dial(frame((FX - .05, 0, 2.30), (-1, 0, 0))); q = frame((FX - .05, -.90, 1.16), (-1, 0, 0)); prism('Call plate', oval(.13, .20, .045, 8), 0, .008, brass, place=q); lathe('Call ring', [(.044, .006), (.042, .020), (.036, .022), (.034, .012)], chrome, 48, place=q @ LAID); lathe('Call button', [(.033, .008), (.032, .024), (.027, .028), (.0005, .029)], lit_amber, 48, place=q @ LAID)
for s in (-1, 1): leaf('Shaft door', FX + .055, *((-.60, 0.) if s < 0 else (0., .60)), s * OPEN)
block('Sill', (.24, 1.24, .02), chrome, at=(FX + .06, 0, -.004), r=.004)
