"""The tower: red steel with a lift and stairs inside, cream round galleries, and our saucer on top. It's today's small tower, grown up."""
CX = 20.05; FLOORS_DOWN, FLOORS_UP = 10, 2; TOP_Z = BAY * FLOORS_UP  # CX is the middle of the lift.
warm = paint('warm window', '#ffd9a0', glow=1.6); dark_glass = paint('saucer glass', '#0e1a1e', .06, coat=.4, edge=0); at_tower = T((TOWER, 0, 0))
def square_(h): return [(h, h), (-h, h), (-h, -h), (h, -h)]
def bay_(name, low, high):
    c = library(name); a_, b_ = square_(low), square_(high)
    for k in range(4):
        a, b, p, q = V((*a_[k], 0)), V((*a_[(k + 1) % 4], 0)), V((*b_[k], BAY)), V((*b_[(k + 1) % 4], BAY)); beam(a, p, .36, poppy); beam(p, q, .24, poppy); m0, m1 = a.lerp(p, .5), b.lerp(q, .5); mid = (a + b) / 2; over = (p + q) / 2
        if k != 1: beam(a, q, .15, poppy); beam(b, p, .15, poppy); middle = a.lerp(q, (b - a).length / ((b - a).length + (q - p).length)); w = frame(middle, V((b - a)).cross(V((0, 0, 1)))); block('Joint plate', (.62, .24, .62), poppy, place=w, r=.02)
        else:  # The side toward the rocket stays open for the walkway, with a brace in each corner.
            for u, v_ in ((a, p), (b, q)): beam(u.lerp(v_, .72), v_.lerp(over, .55), .15, poppy); beam(u.lerp(v_, .28), u.lerp(mid, .55), .15, poppy)
            beam(a, b, .18, poppy)
        block('Splice', (.46, .46, .50), poppy, at=tuple(a), r=.03)
    n_ = 26  # Stairs, one flight up each side of a landing.
    for lane, way, z in ((1.72, 1, 0), (2.42, -1, BAY / 2)):
        for e in (-.32, .32): beam((-way * 2.1, lane + e, z), (way * 2.1, lane + e, z + BAY / 2), .05, mount_gray, .20); rod('Stair rail', (-way * 2.1, lane + e, z + 1.0), (way * 2.1, lane + e, z + BAY / 2 + 1.0), .022, brass, 8)
        boxes('Steps', [(way * (-2.1 + 4.2 * (k + .5) / n_), lane, z + BAY / 2 * (k + .5) / n_, .17, .62, .03) for k in range(n_)], grate)
    block('Landing', (.80, 1.40, .06), grate, at=(2.45, 2.07, BAY / 2)); return c
def piece_of(items):
    for of, place in items: copy(of, place)
straight = bay_('bay', HALF, HALF); knee_ = bay_('knee', HALF + .55, HALF); foot_ = bay_('foot', HALF + 1.7, HALF + .55)
shaft_ = library('shaft')
for x, y in ((-1.22, 1.24), (-1.22, -1.24), (1.20, 1.24), (1.20, -1.24)): beam((x, y, 0), (x, y, BAY), .09, cream)
for z in (0, BAY / 2):
    for a, b in (((-1.22, 1.24), (1.20, 1.24)), ((1.20, 1.24), (1.20, -1.24)), ((1.20, -1.24), (-1.22, -1.24))): beam((*a, z), (*b, z), .07, cream)
for s in (-1, 1): beam((0, s * 1.13, 0), (0, s * 1.13, BAY), .07, chrome, .12)
beam((1.12, -.55, 0), (1.12, -.55, BAY), .06, mount_gray); beam((1.12, .55, 0), (1.12, .55, BAY), .06, mount_gray)

def gallery(z, gap=None):
    """A cream ring with a brass rail. gap is the stretch left out, in degrees from +x."""
    a0, a1 = (gap[1] - 360, gap[0]) if gap else (0, 360); ring_ = [(3.0, z - .02), (3.0, z - .30), (3.9, z - .36), (4.75, z - .20), (4.95, z - .08), (4.95, z + .02), (4.86, z + .06), (4.80, z - .01)]
    arc('Gallery', ring_, a0, a1, cream, TOWER, ends=bool(gap)); arc('Gallery band', [(4.955, z - .085), (4.965, z - .085), (4.965, z + .0), (4.955, z + .0)], a0, a1, poppy, TOWER); n_ = round((a1 - a0) / 9)
    for k in range(n_ + 1): a = math.radians(a0 + (a1 - a0) * k / n_); p = V((TOWER + 4.86 * math.cos(a), 4.86 * math.sin(a), z)); rod('Gallery post', p, p + V((0, 0, 1.12)), .018, brass, 8)
    for h, r in ((1.12, .030), (.74, .012), (.38, .012)): sweep('Gallery rail', [(TOWER + 4.86 * math.cos(math.radians(a0 + (a1 - a0) * k / 120)), 4.86 * math.sin(math.radians(a0 + (a1 - a0) * k / 120)), z + h) for k in range(121)], circle(r, 10), brass)
piece('tower')
for k in range(FLOORS_DOWN + FLOORS_UP): z = GROUND + BAY * k; copy(foot_ if k == 0 else knee_ if k == 1 else straight, T((TOWER, 0, z - .19))); copy(shaft_, T((CX, 0, z)))
for x, y in square_(HALF + 1.7): lathe('Footing', [(1.3, GROUND), (1.3, GROUND + .5), (1.0, GROUND + .8), (.0005, GROUND + .8)], pale, 4, place=T((TOWER + x, y, 0)) @ turned('Z', 45), smooth=20)
GAP = (152, 250); gallery(0, GAP); gallery(-3 * BAY); gallery(-6 * BAY)
block('Tower base', (13.6, 13.6, 1.2), pale, at=(TOWER, 0, GROUND - .58), r=.06)  # A little over the pad, where they overlap.
for z in (-3 * BAY, -6 * BAY, -10 * BAY):
    if z > GROUND + 1: boxes('Deck', [(TOWER - 1.93, 0, z - .06, 2.10, 6, .12), (TOWER + 2.6, -.9, z - .06, .8, 4.2, .12), (TOWER + .6, -2.15, z - .06, 3.2, 1.7, .12)], grate)
    copy(front, T((CX, 0, z)))
# The top landing: a proper floor, a wall round the lift doors, and a roof with lamps.
boxes('Landing floor', [((16.05 + CX + FX) / 2 + .02, -.0, -.03, CX + FX - 16.05, 2.9, .06), (TOWER - 1.93, -2.2, -.05, 2.1, 1.6, .10), (TOWER - 2.2, 2.2, -.05, 1.6, 1.6, .10), (TOWER + 2.6, -.9, -.05, .8, 4.2, .10), (TOWER + .6, -2.15, -.05, 3.2, 1.7, .10)], mat_black); boxes('Landing inlay', [((16.05 + CX + FX) / 2, s * 1.36, .002, CX + FX - 16.05, .02, .006) for s in (-1, 1)], brass)
copy(front, T((CX, 0, 0))); copy(cab, T((CX, 0, 0)))
block('Bridge', (HALL1 + 1.0 - (HALL1 - .02), 1.56, .07), mat_black, at=(HALL1 + .47, 0, -.036)); block('Bridge edge', (.05, 1.56, .012), brass, at=(16.02, 0, .003))
for s in (-1, 1): block('Bridge side', (.98, .05, 1.0), cream, at=(HALL1 + .56, s * .80, .47), r=.02); block('Bridge stripe', (.985, .054, .16), poppy, at=(HALL1 + .56, s * .80, .71)); rod('Bridge rail', (HALL1 + .08, s * .80, 1.02), (HALL1 + 1.04, s * .80, 1.02), .026, brass, 12)
roof_ = [(x, y) for x, y in oval(CX + FX - 15.85, 3.3, .5, 8)]; xm = (CX + FX + 15.85) / 2; thing('Canopy', [(xm + x, y, z) for z in (2.80, 2.98) for x, y in roof_], [tuple(range(len(roof_)))[::-1], tuple(range(len(roof_), 2 * len(roof_)))] + [(k, (k + 1) % len(roof_), len(roof_) + (k + 1) % len(roof_), len(roof_) + k) for k in range(len(roof_))], cream, smooth=30)
sweep('Canopy band', [V((xm + x * 1.004, y * 1.004, 2.89)) for x, y in roof_], round_rect(.02, .10, .004), poppy, closed=True)
for x in (16.55, 17.85): lathe('Canopy lamp rim', [(.31, 2.80), (.30, 2.765), (.28, 2.758), (.26, 2.77), (.26, 2.80)], brass, 64, place=T((x, 0, 0))); lathe('Canopy lamp', [(.27, 2.785), (.0005, 2.76)], glow_soft, 64, place=T((x, 0, 0)))
rod('Hinge', (15.95, -2.62, -3.2), (15.95, -2.62, 3.1), .15, chrome, 32)  # The arm swings away on this before launch.
for z in (-2.75, -.52, 2.55):
    lathe('Hinge ring', [(.24, z - .16), (.24, z + .16), (.15, z + .16), (.15, z - .16)], mount_gray, 40, place=T((15.95, -2.62, 0)), closed=True); beam((15.95, -2.62, z), (TRUSS1 if z < 0 else HALL1 - .1, -.74 if z < 0 else -1.15, z), .20, poppy)
    lathe('Hinge lug', [(.24, z + .18), (.24, z + .40), (.15, z + .40), (.15, z + .18)], mount_gray, 40, place=T((15.95, -2.62, 0)), closed=True); beam((15.95, -2.62, z + .29), (TOWER - HALF, -HALF, z + .29), .20, mount_gray)
for s in (-1, 1): beam((TRUSS1, s * .74, DEEP), (TRUSS1, s * .74, -.52), .16, poppy)
beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, DEEP), .16, poppy); beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, -.52), .10, poppy)
rod('Swing ram', (TOWER - HALF, -.9, -3.3), (13.9, -.80, DEEP + .25), .09, chrome, 24); rod('Swing ram body', (TOWER - HALF, -.9, -3.3), (15.0, -.845, -2.88), .14, mount_gray, 24)

# The saucer, and its mast with a brass ball.
piece('saucer'); up_ = T((TOWER, 0, TOP_Z)); k_ = 1.62
def big(prof): return [(r * k_, (z - 26.2) * k_) for r, z in prof]
lathe('Saucer', big([(.0005, 26.2), (1.0, 26.2), (3.3, 26.9), (3.5, 27.1), (3.3, 27.3), (.0005, 27.3)]), cream, 160, place=up_); lathe('Saucer glass', big([(3.02, 27.3), (3.2, 28.6)]), dark_glass, 96, place=up_)
for k in range(32):
    a = 2 * math.pi * k / 32; rod('Saucer post', up_ @ V((3.05 * k_ * math.cos(a), 3.05 * k_ * math.sin(a), 1.1 * k_)), up_ @ V((3.23 * k_ * math.cos(a), 3.23 * k_ * math.sin(a), 2.4 * k_)), .06, cream, 10)
    if k % 4 != 1: a += math.pi / 32; q = frame(up_ @ V((3.125 * k_ * math.cos(a), 3.125 * k_ * math.sin(a), 1.75 * k_)), (math.cos(a), math.sin(a), 0)); prism('Warm window', oval(.62, 1.35, .16, 6), .02, .03, warm, place=q, slant=.138)
lathe('Saucer roof', big([(3.0, 28.55), (3.45, 28.6), (3.6, 28.72), (3.4, 28.9), (1.6, 29.45), (.5, 29.75), (.3, 30.1), (.0005, 30.1)]), poppy, 160, place=up_); lathe('Ball', [(.0005, -.62)] + [(.62 * math.sin(math.pi * k / 24), -.62 * math.cos(math.pi * k / 24)) for k in range(1, 24)] + [(.0005, .62)], brass, 64, place=up_ @ T((0, 0, 4.2 * k_)))
lathe('Mast', [(.12, 4.5 * k_), (.03, 8.8 * k_), (.0005, 8.8 * k_)], brass, 20, place=up_); lathe('Mast lamp', [(.0005, 8.8 * k_), (.09, 8.84 * k_), (.09, 8.92 * k_), (.0005, 8.98 * k_)], lamp_red, 20, place=up_)
