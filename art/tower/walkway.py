"""The crew's way from the red tower into the large ship: the lift's top stop, a landing, and a covered walkway that ends in a round room at the ship's door. It's the small crew tower's walkway, made longer.
Run it with art/on-mini.sh art/satellites/build.py art/ship-cabin/build.py art/tower/walkway.py art/shoot.py. The rocket stands on x = 0, y = 0 with its heat shield toward the tower, which is on +x, so the walkway passes beside the ship to its other side."""
import os
if 'ALONE' not in globals(): ALONE = False  # True leaves out the rocket, the pad and the pictures. export_walkway.py only needs what the crew walks on.
CABIN, ROCKETS, SMALL_TOWER, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/crew-tower/', ROOT + 'art/tower/'
KIT = [CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ROCKETS + 'common', ROCKETS + 'large/steel']
asked_ = globals().get('WIDE', 1000)  # pad.py has a WIDE of its own.
if 'Cabin window glass' not in bpy.data.materials: clear_ = glass_.copy(); clear_.name = 'Cabin window glass'  # The small capsule's outside has it, which isn't built here.

GROUND, SCENE, KIND, R = -16.0, 'Large rocket', 'Large ', 5.0
if not ALONE:
    people_ = PEOPLE['stand']; run_all(KIT + [ROCKETS + 'shapes'] + [ROCKETS + 'large/' + p for p in ('engines', 'gear', 'lifter')])
    rocket_ = library('boarding rocket'); copy(lift_down, UP); lifter_ship_at(T((0, 0, LIFT_TOP)), boarding=True)
SCENE, KIND = 'Catch tower', 'Tower '
run_all(KIT + [ROCKETS + 'shapes', ROCKETS + 'ground', HERE + 'steelwork', HERE + 'gantry'] + ([] if ALONE else [HERE + 'grip', HERE + 'pad']))
if not ALONE:
    far_ = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
    tower_ = work_the_tower('tower for the crew', 19, 66, 0); carriage_, catch_arm_ = frame_, arm
LIFT_X, FACE, COLUMN = shaft[0], -HALF, X - HALF

# The walkway in its own place, like the small one: its floor is z = 0, it runs along x, and the ship's side is where the capsule would be.
SCENE, KIND, HIGHER = 'Boarding', 'Boarding ', 0.
SHIP_R, DOOR_TURN, REACH_ = 4.83, -24.375 - 90, 7.30  # The ship's skin, where its door is seen from the tower, and how far the round room's middle is from the ship's.
POD, POD_R, ROOM_R = 4.75, 2.05, 1.72; HALL0, HALL1, BAYS = 6.85, 6.85 + 9 * 2.0875, 9; TRUSS0, TRUSSES = 5.4, 14
DOOR_AT = DOOR_TURN + 180
ROOM = dict(ports=(149, 208, 270, 312), gaps=((93, 332),), benches=((136, 162), (198, 328)), board=180, gear=117, stripes=((94, 322),), marks=(180, 239))
def skin_x(y, z): return POD - REACH_ + math.sqrt(SHIP_R ** 2 - y * y)
run_all(KIT + [HERE + 'steelwork', SMALL_TOWER + 'paint', SMALL_TOWER + 'hall', SMALL_TOWER + 'pod', SMALL_TOWER + 'lift'])
parts_ = [bpy.data.collections[KIND + n] for n in ('hall outside', 'hall truss', 'hall inside', 'pod', 'pod inside', 'hood')]
for c in parts_: scene().collection.children.unlink(c)
MIDDLE = V((REACH_ * math.cos(math.radians(DOOR_TURN)), REACH_ * math.sin(math.radians(DOOR_TURN)), CREW)); ARM = T(MIDDLE - V((POD, 0, 0)))  # The round room's middle, and where that puts the rest.
END = (ARM @ V((HALL1, 0, 0))).x; SIDE_Y = MIDDLE.y; PIN_AT = V((END + .80, SIDE_Y - 2.62, CREW))

arm_ = library('arm')
for c in parts_: copy(c, ARM)
hx, hy = HALL1 + .80, -2.62
block('Bridge', (1.60, 1.56, .07), mat_black, at=(HALL1 + .76, 0, -.036), place=ARM)  # It reaches past the catch arms' carriage, which needs the room beside the tower's front.
for s in (-1, 1): block('Bridge side', (1.48, .05, 1.0), cream, at=(HALL1 + .81, s * .80, .47), r=.02, place=ARM); block('Bridge stripe', (1.485, .054, .16), poppy, at=(HALL1 + .81, s * .80, .71), place=ARM); rod('Bridge rail', (HALL1 + .08, s * .80, 1.02), (HALL1 + 1.54, s * .80, 1.02), .026, brass, 12, place=ARM)
def arm_beam(a, b, w): beam(ARM @ V(a), ARM @ V(b), w, poppy)
for z in (-2.75, -.52, 2.55):
    lathe('Hinge ring', [(.24, z - .16), (.24, z + .16), (.15, z + .16), (.15, z - .16)], mount_gray, 40, place=ARM @ T((hx, hy, 0)), closed=True); arm_beam((hx, hy, z), (TRUSS1 if z < 0 else HALL1 - .1, -.74 if z < 0 else -1.15, z), .20)
for s in (-1, 1): arm_beam((TRUSS1, s * .74, DEEP), (TRUSS1, s * .74, -.52), .16)
arm_beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, DEEP), .16); arm_beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, -.52), .10)
lathe('Turning gear', [(.15, -1.72), (.62, -1.72), (.62, -1.52), (.15, -1.52)], chrome, 72, place=ARM @ T((hx, hy, 0)), closed=True); arm_beam((hx, hy, -1.62), (HALL1 - .2, -.74, -1.62), .16)
def swung(by): return T(PIN_AT) @ turned('Z', by) @ T(-PIN_AT)  # It turns away from the ship and out beside the tower.
AWAY = 120

# What stays on the tower: the landing outside its open side, and the lift's top stop. Heights are from the walkway's floor.
stays = library('landing'); L0, L1, Y0, Y1, LANE = END + 1.575, 24.65, SIDE_Y - 1.45, SIDE_Y + 1.45, 21.75; LIFT_FACE = -1.56
def guard(a, b, place=UP):
    """A cream panel with a stripe and a brass rail between two spots."""
    a, b = V((*a, 0)), V((*b, 0)); d = b - a; q = place @ T((a + b) / 2) @ turned('Z', math.degrees(math.atan2(d.y, d.x))); n = d.length; block('Guard', (n, .05, 1.0), cream, place=q, at=(0, 0, .47), r=.02); block('Guard stripe', (n - .03, .054, .16), poppy, place=q, at=(0, 0, .71)); block('Guard line', (n - .03, .054, .035), navy, place=q, at=(0, 0, .57)); rod('Guard rail', a + V((0, 0, 1.02)), b + V((0, 0, 1.02)), .026, brass, 12, place=place)
def slab_(x0, x1, y0, y1, z, tall): return ((x0 + x1) / 2, (y0 + y1) / 2, z, x1 - x0, y1 - y0, tall)
boxes('Landing floor', [slab_(L0, L1, Y0, Y1, -.03, .06), slab_(LANE, L1, Y1, LIFT_FACE + .02, -.03, .06)], mat_black); boxes('Landing inlay', [slab_(L0, L1 - .12, Y0 + .12, Y0 + .14, .002, .006), slab_(L0, LANE + .12, Y1 - .14, Y1 - .12, .002, .006), slab_(LANE + .12, LANE + .14, Y1 - .14, LIFT_FACE, .002, .006), slab_(L1 - .14, L1 - .12, Y0 + .12, LIFT_FACE, .002, .006)], brass)
for a, b in (((L0, Y0), (L1, Y0)), ((L1, Y0), (L1, LIFT_FACE + .1)), ((L0, Y1), (LANE, Y1)), ((LANE, Y1), (LANE, LIFT_FACE + .1))): guard(a, b)
for x in (L0 + .15, LANE + .1, L1 - .15): beam((x, FACE, -.20), (x, Y0, -.20), .20, poppy)
for y in (Y0 + .1, Y1 - .1): beam((L0 + .05, y, -.20), (L1 - .05, y, -.20), .20, poppy)
beam((L0 + .15, FACE - .2, -1.35), (L0 + .15, Y0 + .7, -.30), .16, poppy); beam((X + HALF, FACE, -.20), (L1 - .1, Y0 + .1, -.20), .20, poppy); boxes('Lane beams', [slab_(x - .08, x + .08, FACE, LIFT_FACE, -.16, .20) for x in (LANE + .1, L1 - .1)], poppy)
def canopy(x0, x1, y0, y1, posts, lamps, place=UP):
    """A thin cream roof with a red edge, on posts, with round lamps under it."""
    xm, ym = (x0 + x1) / 2, (y0 + y1) / 2; roof_ = oval(x1 - x0, y1 - y0, .4, 8); n = len(roof_)
    thing('Canopy', [(xm + x, ym + y, z) for z in (2.98, 3.14) for x, y in roof_], [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)], cream, smooth=30, place=place); sweep('Canopy band', [V((xm + x * 1.003, ym + y * 1.003, 3.06)) for x, y in roof_], round_rect(.02, .09, .004), poppy, closed=True, place=place)
    for x, y in posts: rod('Canopy post', (x, y, 0), (x, y, 2.99), .040, cream, 16, place=place)
    for x, y in lamps: lathe('Canopy lamp rim', [(.31, 2.98), (.30, 2.945), (.28, 2.938), (.26, 2.95), (.26, 2.98)], brass, 64, place=place @ T((x, y, 0))); lathe('Canopy lamp', [(.27, 2.965), (.0005, 2.94)], glow_soft, 64, place=place @ T((x, y, 0)))
ym = (Y0 + Y1) / 2; canopy(L0 + .06, L1 + .25, Y0 - .20, Y1 + .22, ((L0 + .12, Y0), (L1, Y0), (L1, Y1), (LANE, Y1)), ((L0 + 1.2, ym), (L1 - 1.4, ym)))
STOP = T((LIFT_X, LIFT_FACE - (FX - .05), 0)) @ turned('Z', 90); DOWN = LOW_STOP - CREW; sx = 1.45  # The cab's middle at the top stop, and how far down it goes.
copy(cab, STOP)
for q in (UP, T((0, 0, DOWN))):
    copy(front, q @ STOP); boxes('Shaft wall', [(LIFT_X, sx - .05, 1.45, 2 * sx, .10, 3.1), (LIFT_X - sx + .05, 0, 1.45, .10, 2 * sx, 3.1), (LIFT_X + sx - .05, 0, 1.45, .10, 2 * sx, 3.1)], cream, place=q)
# Where the lift starts: a floor above the pad's slope, with stairs down to the flat ground, under the tower's braces.
low_ = T((0, 0, DOWN)); F0, F1, FY, SX0 = 21.75, 26.4, -4.2, 24.2; FLAT_ = GROUND + .14 - LOW_STOP; RISERS = 13; RUN = 5.2
boxes('Low floor', [slab_(F0, F1, FY, LIFT_FACE + .02, -.03, .06)], mat_black, place=low_); boxes('Low inlay', [slab_(F0 + .12, SX0 - .1, FY + .12, FY + .14, .002, .006), slab_(F0 + .12, F0 + .14, FY + .12, LIFT_FACE, .002, .006), slab_(F1 - .14, F1 - .12, FY, LIFT_FACE, .002, .006)], brass, place=low_)
boxes('Low step', [((SX0 + F1) / 2, FY - RUN * (k + .5) / RISERS, FLAT_ * (k + 1) / RISERS - .03, F1 - SX0 - .1, RUN / RISERS + .03, .06) for k in range(RISERS - 1)], mat_black, place=low_)
boxes('Low nosing', [((SX0 + F1) / 2, FY - RUN * k / RISERS - .012, FLAT_ * k / RISERS + .002, F1 - SX0 - .12, .03, .006) for k in range(1, RISERS)], brass, place=low_)
for x in (SX0, F1):
    a, b = V((x, FY, -.16)), V((x, FY - RUN, FLAT_ - .02)); beam(low_ @ a, low_ @ b, .10, poppy, .34); posts_ = [a.lerp(b, k / 4) for k in range(5)]
    for p in posts_[1:]: rod('Low post', p, p + V((0, 0, 1.18)), .026, cream, 12, place=low_)
    rod('Low rail', a + V((0, 0, 1.18)), b + V((0, 0, 1.18)), .026, brass, 12, place=low_)
for a, b in (((F0, FY), (SX0, FY)), ((F0, FY), (F0, LIFT_FACE + .1)), ((F1, FY), (F1, LIFT_FACE + .1))): guard(a, b, low_)
for x, y, foot in ((F0 + .1, FY + .1, -2.6), (SX0, FY + .1, FLAT_), (F1 - .1, FY + .1, FLAT_), (F1 - .1, LIFT_FACE - .1, FLAT_)): beam(low_ @ V((x, y, -.06)), low_ @ V((x, y, foot)), .18, poppy)
for y in (FY + .1, LIFT_FACE - .1): beam(low_ @ V((F0 + .02, y, -.16)), low_ @ V((F1 - .02, y, -.16)), .20, poppy)
canopy(F0 - .15, F1 + .15, FY - .15, LIFT_FACE + .04, ((F0, FY), (SX0, FY), (F1, FY)), ((23.2, -2.9), (25.3, -2.9)), low_)
px, py = PIN_AT.x, PIN_AT.y; rod('Hinge', (px, py, -3.2), (px, py, 3.35), .15, chrome, 32)
for z in (-2.75, -.52, 2.55): lathe('Hinge lug', [(.24, z + .18), (.24, z + .40), (.15, z + .40), (.15, z + .18)], mount_gray, 40, place=T((px, py, 0)), closed=True); elbow = (COLUMN + 1.40, FACE - 1.70, z + .29); beam((px, py, z + .29), elbow, .20, mount_gray); beam(elbow, (COLUMN + .45, FACE - .25, z + .29), .20, mount_gray); beam(elbow, (COLUMN + 2.6, FACE - .1, z + .29), .16, mount_gray)
block('Turning motor', (.50, .42, .62), mount_gray, at=(px + .90, py + .25, -1.62), r=.05); beam((px + .90, py + .25, -.23), (px + .90, py + .25, -1.4), .14, mount_gray); beam((px + .90, py + .17, -.23), (px + 1.0, py + 2.2, -.23), .14, mount_gray)

if not ALONE: run_all([HERE + 'boarding'])
