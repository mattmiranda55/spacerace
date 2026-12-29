"""The ship's cargo bay from inside, and its door: two halves that pop out and slide round the hull, on rails sunk into it. Run after lifter.py. The door is at -90 on the ship, and the way down from the cabin comes through the middle of the roof."""
A0, A1, LOW, TOP = DOOR; FLOOR, ROOF, WALL = 5.85, 18.40, 4.62  # The room behind the skin.
quilt = paint('bay insulation', '#cfc8b8', .85, grain=.5, grain_size=1100, edge=0, wear=.25); rib_ = paint('bay rib', '#b4b7b6', .42, .35, grain=.1, grain_size=800, wear=.3); lining = paint('door lining', '#dedbd2', .55, grain=.1, grain_size=700, edge=.006, wear=.2); hold = paint('bay hold', '#d9481f', .45); tread = paint('bay floor', '#4d5155', .7, .2, grain=.3, grain_size=900, edge=.006, wear=.3); lamp_glow = paint('bay lamp', '#fff1dc', glow=34.); dark_ = paint('bay dark', '#24262a', .6, edge=.004); bag_ = paint('bay bag', '#d9d3c4', .9, grain=.6, grain_size=900, edge=0, wear=.25); strap = paint('bay strap', '#26282b', .8, edge=0)
def spin(a, r, z=0.): return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
def ring_path(a0, a1, r, z, n=48): return [spin(a0 + (a1 - a0) * k / n, r, z) for k in range(n + 1)]
def hoop_in(name, a0, a1, r, z, w, h, m): sweep(name, ring_path(a0, a1, r, z), round_rect(w, h, .015, 3), m)
def pad_of(name, half, z0, z1, thick=.05, cell=.42):
    """A stitched cushion for the wall, at angle 0."""
    c = library(name); nx, nz = 26, int((z1 - z0) / .05); cz = max(1, round((z1 - z0) / cell)); v = []; arc_ = math.radians(2 * half) * WALL; long = z1 - z0
    for j in range(nz + 1):
        for i in range(nx + 1):
            q, t = i / nx, j / nz; e = min(1, min(q, 1 - q) * arc_ / .06, min(t, 1 - t) * long / .06); u, w = q * 3 % 1, t * cz % 1; d = min(min(u, 1 - u) * arc_ / 3, min(w, 1 - w) * long / cz)
            v.append(spin(-half + 2 * half * q, WALL - .004 - thick * math.sqrt(1 - (1 - e) ** 2) * (.45 + .55 * min(1, d / .09) ** .6), z0 + long * t))
    o = thing('Insulation', v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)], quilt, smooth=80)
    if o.data.polygons[0].normal.x > 0: o.data.flip_normals()
    return c
RINGS = [FLOOR + .06, 8.36, 10.87, 13.38, 15.89, ROOF - .06]
pads = [pad_of(f'bay pad {k}', 6.7, a + .10, b - .10) for k, (a, b) in enumerate(zip(RINGS, RINGS[1:]))]
rib_of = library('bay rib'); sweep('Bay rib', [(WALL - .05, 0, FLOOR), (WALL - .05, 0, ROOF)], round_rect(.10, .10, .02, 3), rib_, up=(1, 0, 0))
for k in range(24): lathe('Rib bolt', [(.016, 0), (.016, .008), (.0005, .010)], dark_steel, 8, place=T((WALL - .10, 0, FLOOR + .3 + .52 * k)) @ turned('Y', -90))

bay = library('bay'); step_ = 15
zs = sorted({FLOOR, LOW, TOP, ROOF}); plates('Bay wall', [(WALL, z) for z in zs], bay_wall, gap=(A0, A1, LOW, TOP))
lathe('Bay floor', [(WALL, FLOOR), (.0005, FLOOR)], tread, 128); lathe('Bay roof', [(WALL, ROOF), (.60, ROOF), (.60, ROOF + .7), (.0005, ROOF + .7)], lining, 128)
for k in range(24):
    a = A0 + step_ * k; copy(rib_of, turned('Z', a)) if a >= A1 - .1 or k == 0 else None
    if A0 - .1 < a < A1 - .1: continue
    for p in pads: copy(p, turned('Z', a + step_ / 2))
for z in RINGS: hoop_in('Bay ring', A1, A0 + 360, WALL - .06, z, .12, .10, rib_) if LOW < z < TOP else hoop_in('Bay ring', -180, 179.99, WALL - .06, z, .12, .10, rib_)
for a, s_ in ((A0, -1), (A1, 1)):  # The hull's thick edge, a rubber strip for the door to press on, and lamps beside it.
    e_ = a + s_ * 1.15; sweep('Door frame', [spin(e_, 4.685, LOW - .02), spin(e_, 4.685, TOP + .02)], round_rect(.19, .20, .02), plain_steel, up=spin(e_, 1)); sweep('Door seal', [spin(a, 4.525, LOW - .1), spin(a, 4.525, TOP + .1)], round_rect(.24, .08, .02), dark_, up=spin(a, 1))
    b = a + s_ * 4.2; q_ = spin(b, 1); sweep('Lamp box', [spin(b, WALL - .12, LOW + .5), spin(b, WALL - .12, TOP - .5)], round_rect(.16, .10, .02), dark_, up=q_); sweep('Bay lamp', [spin(b, WALL - .18, LOW + .55), spin(b, WALL - .18, TOP - .55)], round_rect(.10, .03, .01), lamp_glow, up=q_)
for z in (LOW, TOP): hoop_in('Door seal', A0, A1, 4.525, z, .08, .30, dark_)
sweep('Roof lamp', ring_path(0, 360, 2.9, ROOF - .05, 96)[:-1], round_rect(.12, .04, .01), lamp_glow, closed=True); sweep('Roof lamp box', ring_path(0, 360, 2.9, ROOF - .02, 96)[:-1], round_rect(.22, .05, .01), dark_, closed=True)
for a in (-37.5, 142.5, 217.5):  # Holds for floating along the wall.
    for k in range(4): z = FLOOR + 1.6 + 2.9 * k; sweep('Hold', rounded([spin(a, WALL - .10, z), spin(a, WALL - .20, z), spin(a, WALL - .20, z + 1.1), spin(a, WALL - .10, z + 1.1)], .04, 6, False), circle(.02, 12), hold, up=spin(a + 90, 1))
for r in (1.2, 2.4, 3.6): lathe('Floor track', [(r - .03, FLOOR), (r - .03, FLOOR + .02), (r + .03, FLOOR + .02), (r + .03, FLOOR)], rib_, 128)
for a in range(0, 360, 30): block('Floor track', (3.3, .06, .02), rib_, place=turned('Z', a), at=(2.85, 0, FLOOR + .01))
for x in (-.24, .24): rod('Ladder side', (x, .40, FLOOR), (x, .40, ROOF + .6), .028, hold, 16)
for k in range(int((ROOF + .4 - FLOOR) / .30)): rod('Ladder step', (-.24, .40, FLOOR + .30 * (k + 1)), (.24, .40, FLOOR + .30 * (k + 1)), .017, rib_, 10)
for z in (8.36, 10.87, 13.38, 15.89): rod('Ladder arm', (.24, .40, z), (2.42, -.72, z), .022, rib_, 12); rod('Ladder arm', (-.24, .40, z), (-2.42, -.72, z), .022, rib_, 12)
for a in (45, 67.5, 90, 112.5, 135):  # Supplies along the back.
    for k, h in enumerate((.95, .80)): q = turned('Z', a) @ T((3.86, 0, FLOOR + .04 + .97 * k)); block('Crate', (1.05, 1.35 - .15 * k, h), (bag_, lining, bag_)[(k + int(a)) % 3], place=q, r=.07, at=(0, 0, h / 2)); [block('Crate strap', (1.07, .07, h + .02), strap, place=q, r=.01, at=(0, y, h / 2)) for y in (-.36, .36)]

# The rack: three trays on rails, each wide enough for a stack of flat satellites or two that stand up.
POST_X, FRONT, BACK, SHELF, STEP_Z = 2.46, -3.42, -.78, FLOOR + .30, 3.95
rack = library('bay rack')
for x in (-POST_X, POST_X):
    for y in (FRONT, BACK): block('Rack post', (.14, .14, ROOF - FLOOR), rib_, r=.015, at=(x, y, (ROOF + FLOOR) / 2))
    for k in range(4):
        z = SHELF + STEP_Z * k - .13; block('Rack rail', (.10, BACK - FRONT, .16), plain_steel, r=.012, at=(x, (FRONT + BACK) / 2, z))
        if k < 3: rod('Rack brace', (x, FRONT, z), (x, BACK, z + STEP_Z), .03, rib_, 12); rod('Rack brace', (x, BACK, z), (x, FRONT, z + STEP_Z), .03, rib_, 12)
for k in range(4): block('Rack beam', (2 * POST_X, .10, .12), rib_, r=.012, at=(0, BACK, SHELF + STEP_Z * k - .13))
tray = library('bay tray'); block('Tray', (2 * POST_X - .20, BACK - FRONT, .07), rib_, r=.012, at=(0, (FRONT + BACK) / 2, -.035)); block('Tray edge', (2 * POST_X - .20, .05, .16), hold, r=.015, at=(0, FRONT + .01, -.05))
for x in (-1.5, -.5, .5, 1.5): block('Tray rib', (.07, BACK - FRONT - .1, .10), dark_steel, r=.01, at=(x, (FRONT + BACK) / 2, -.11))
rail_out = library('tray rails'); [block('Tray rail', (.07, 3.0, .10), plain_steel, r=.01, at=(x, FRONT - 1.4, -.10)) for x in (-POST_X + .14, POST_X - .14)]
SURVEY = [bpy.data.collections['Satellite survey ' + n] for n in ('body', 'wings 1', 'wings 2')]; STACK_ = bpy.data.collections['Satellite stack']
def load(out_=0.):
    """What's on the trays. out_ slides the middle one through the door."""
    copy(rack, UP); mid = (FRONT + BACK) / 2
    for k in range(3):
        y = -out_ if k == 1 else 0; z = SHELF + STEP_Z * k; copy(tray, T((0, y, z)))
        if k != 1:
            copy(STACK_, T((0, mid, z)))
        else:
            for x in ((-1.12,) if out_ else (-1.12, 1.12)): copy(SURVEY[0], T((x, y + mid, z))); copy(SURVEY[1], T((x, y + mid, z)))
            if out_: copy(rail_out, T((0, 0, z)))

# The slots along the door's lower and upper edge: a dark channel in the hull with a steel rail in it. Across the opening they're open towards the door, so its arms can reach in.
slots = library('door slots'); IN_SLOT = 4.725
for (s0, s1, z0, z1), way in zip(SLOTS, (-1, 1)):
    far, near, mid = (z0, z1, (z0 + z1) / 2) if way < 0 else (z1, z0, (z0 + z1) / 2)
    hoop_in('Slot floor', s0, s1, 4.645, mid, .02, z1 - z0, dark_); hoop_in('Slot wall', s0, s1, 4.72, far, .16, .02, dark_); hoop_in('Slot rail', s0, s1, 4.675, mid, .05, .07, rib_); hoop_in('Slot lip', s0, s1, 4.798, far + way * .012, .02, .035, plain_steel)
    for a0, a1 in ((s0, A0), (A1, s1)): hoop_in('Slot wall', a0, a1, 4.72, near, .16, .02, dark_); hoop_in('Slot lip', a0, a1, 4.798, near - way * .012, .02, .035, plain_steel)
    for a in (s0, s1): block('Slot end', (.17, .03, z1 - z0 + .06), plain_steel, place=turned('Z', a), at=(4.72, 0, mid))

# The door's halves, each made shut where it sits on the ship. Side -1 is towards the left wing, 1 towards the right one.
import bmesh
MARK = library('door mark'); emblem(-90, 11.5, 3.1, letter, cream, lambda turn, z: skin_(turn, z) @ T((0, .008, 0)))
HOLDS = (8.0, 24.5); ARM = .42  # Where a half's arms hold it, in degrees from the middle, and how long they are.
def half_door(side_):
    c = library(f'door half {side_}'); edge_ = A1 if side_ > 0 else A0; a0, a1 = sorted((-90, edge_)); zz = [LOW + .03 + (TOP - LOW - .06) * k / 8 for k in range(9)]; inner = -90 + side_ * .55; outer = edge_ - side_ * .40
    plates('Door skin', [(4.8, z) for z in zz], cream, a0, a1); plates('Door lining', [(4.665, z) for z in zz], lining, a0, a1)
    sweep('Door edge', [spin(outer, 4.736, zz[0]), spin(outer, 4.736, zz[-1])], round_rect(.08, .16, .015), plain_steel, up=spin(outer, 1)); sweep('Door edge', [spin(inner, 4.718, zz[0]), spin(inner, 4.718, zz[-1])], round_rect(.08, .19, .015), plain_steel, up=spin(inner, 1))
    e_ = -90 + side_ * .23; sweep('Door rubber', [spin(e_, 4.708, zz[0]), spin(e_, 4.708, zz[-1])], round_rect(.034, .20, .012), dark_, up=spin(e_, 1))
    for z in (zz[0], zz[-1]): hoop_in('Door edge', a0 + .3, a1 - .3, 4.736, z, .16, .07, plain_steel)
    for k in range(1, 5): a = -90 + side_ * 7.5 * k; sweep('Door rib', [spin(a, 4.63, LOW + .25), spin(a, 4.63, TOP - .25)], round_rect(.08, .07, .015), rib_, up=spin(a, 1))
    for z in (LOW + .28, 7.9, 9.7, 11.5, 13.3, 15.1, TOP - .28): hoop_in('Door hoop', a0 + 1.2, a1 - 1.2, 4.625, z, .09, .11, rib_)
    for z in (7.0, 8.8, 10.6, 12.4, 14.2, 16.0):  # Latches: one half has the bolts, the other the boxes they go into.
        q = turned('Z', -90 + side_ * 2.6) @ T((4.60, 0, z)); block('Latch', (.10, .26, .18), dark_steel, place=q, r=.02)
        if side_ < 0: rod('Latch bolt', spin(-90 - 2.6, 4.60, z), spin(-90 - .3, 4.60, z), .035, plain_steel)
        block('Latch grip', (.05, .05, .26), hold, place=q, r=.015, at=(-.07, 0, 0))
    for b in HOLDS:
        for z, way in ((LOW, -1), (TOP, 1)): block('Arm foot', (.09, .20, .10), plain_steel, place=turned('Z', -90 + side_ * b), r=.015, at=(IN_SLOT + .02, 0, z + way * .02)); lathe('Arm pin', [(.0005, -.07), (.030, -.07), (.030, .07), (.0005, .07)], dark_steel, 16, place=turned('Z', -90 + side_ * b) @ T((IN_SLOT, 0, z + way * .09)))
    for o in MARK.objects:  # Each half takes its own side of the mark.
        b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(side_ * .045, 0, 0), plane_no=(-side_, 0, 0), clear_outer=True); me = o.data.copy(); b.to_mesh(me); b.free()
        n = bpy.data.objects.new('Emblem', me); n.visible_shadow = False; c.objects.link(n)
    return c
HALVES = {side_: half_door(side_) for side_ in (-1, 1)}
SLIDE, LIFT_OUT, POP = 38.6, .24, .22  # How far a half slides, in degrees, how far it comes out first, and how much of the time that takes.
def ease(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def slide_door(open_):
    """Puts the door in place, from 0 shut to 1 open. Arms in the slots push each half straight out, then it rides round the hull."""
    d, by = LIFT_OUT * ease(open_ / POP), SLIDE * ease((open_ - POP) / (1 - POP)); copy(slots, UP)
    for side_, leaf_ in HALVES.items():
        mid = -90 + side_ * 18.75; q = turned('Z', side_ * by) @ T(spin(mid, d)); copy(leaf_, q)
        for b in HOLDS:
            for z in ((SLOTS[0][2] + SLOTS[0][3]) / 2, (SLOTS[1][2] + SLOTS[1][3]) / 2):
                pin = q @ spin(-90 + side_ * b, IN_SLOT, z); r = math.hypot(pin.x, pin.y); a = math.degrees(math.atan2(pin.y, pin.x)); c_ = (r * r + IN_SLOT ** 2 - ARM ** 2) / (2 * r * IN_SLOT); car = a - side_ * math.degrees(math.acos(min(1, c_)))
                rod('Door arm', spin(car, IN_SLOT, z), pin, .034, plain_steel, 14); block('Door car', (.075, .24, .13), dark_steel, place=turned('Z', car), r=.015, at=(IN_SLOT - .015, 0, z))
