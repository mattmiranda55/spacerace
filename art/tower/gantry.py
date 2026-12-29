"""The red tower. It stands on the +x side of the pad, X out from the middle."""
X, HALF, BAY, FOOT = 23.5, 4.5, 8.0, GROUND + 20; TOP = FOOT + 12 * BAY
CREW = 79.3; CREW_BAY = int((CREW - FOOT) // BAY)  # The floor of the crew's walkway, level with the ship's main floor, and the stretch of the tower it leaves from.
LOW_STOP = -12.2  # Where the lift starts. The pad's slope covers the foot of its shaft.
def bay(name, low, high, tall, col, m, stairs=True, way=None):
    """One stretch of the tower between four corners below and four above, with a plate at every joint. way is a side left open to walk through, 2 for -y."""
    c = library(name)
    for k in range(4):
        a, b, p, q = V((*low[k], 0)), V((*low[(k + 1) % 4], 0)), V((*high[k], tall)), V((*high[(k + 1) % 4], tall)); beam(a, p, col, m); beam(p, q, col * .62, m); out_ = V((0, 0, 1)).cross(b - a).normalized() * -1
        if k == way:  # Braces under the floor and in the top corners.
            step_ = V((0, 0, CREW - FOOT - BAY * CREW_BAY - .35)); low_, side_ = (a + b) / 2 + step_, p - a; beam(a + step_, b + step_, col * .45, m); beam(a, low_, col * .36, m); beam(b, low_, col * .36, m)
            for u, v_, w in ((a, p, q), (b, q, p)): beam(u.lerp(v_, .55), v_.lerp(w, .20), col * .36, m)
            block('Splice', (col * 1.28, col * 1.28, 1.0), m, at=tuple(a), r=.04); continue
        beam(a, q, col * .36, m); beam(b, p, col * .36, m); t = (b - a).length / ((b - a).length + (q - p).length); mid_ = a.lerp(q, t); along = (b - a).normalized(); face = Matrix((along, out_, V((0, 0, 1)))).transposed().to_4x4(); face.translation = mid_; block('Joint plate', (1.25, col * .5, 1.25), m, place=face, r=.03); heads([(x, y) for x in (-.42, 0, .42) for y in (-.42, 0, .42) if x or y], face @ T((0, col * .25, 0)) @ turned('X', -90), .045, m)
        for corner, s in ((p, 1), (q, -1)): w = face.copy(); w.translation = corner; prism('Corner plate', [(0, .1), (s * 1.7, .1), (s * 1.7, -.35), (s * .5, -1.7), (0, -1.7)], -col * .34, col * .34, m, place=w); heads([(s * x, y) for x, y in ((.55, -.2), (.95, -.2), (1.35, -.2), (.55, -.6), (.55, -1.0), (.9, -.6))], w @ T((0, col * .34, 0)) @ turned('X', -90), .045, m)
        block('Splice', (col * 1.28, col * 1.28, 1.0), m, at=tuple(a), r=.04)
    if stairs:
        for j, s in ((0, 1), (1, -1)):
            z = j * tall / 2; n = 18
            for x in (2.35, 3.45): beam((x, -s * 2.7, z), (x, s * 2.7, z + tall / 2), .09, mount_gray, .28); rod('Stair rail', (x, -s * 2.7, z + 1.05), (x, s * 2.7, z + tall / 2 + 1.05), .035, mount_gray, 8)
            boxes('Steps', [(2.9, -s * 2.7 + s * 5.4 * (k + .5) / n, z + tall / 2 * (k + .5) / n, 1.05, .30, .05) for k in range(n)], grate); block('Landing', (1.3, 1.3, .08), grate, at=(2.9, s * 3.3, z + tall / 2))
    return c
def corners(x0, x1, y): return [(x1, y), (x0, y), (x0, -y), (x1, -y)]
square = corners(-HALF, HALF, HALF); knee = corners(-HALF, 6.4, 6.0); splay = corners(-HALF, 9.0, 8.2)
section = bay('section', square, square, BAY, .72, poppy); crew_section = bay('crew section', square, square, BAY, .72, poppy, way=2); foot_low = bay('foot low', splay, knee, 10.0, .92, poppy, False); foot_high = bay('foot high', knee, square, 10.0, .82, poppy, False)

tower = library('tower'); here = lambda z: T((X, 0, z)); copy(foot_low, here(GROUND)); copy(foot_high, here(GROUND + 10))
for k in range(12): copy(crew_section if k == CREW_BAY else section, here(FOOT + BAY * k))
for x, y in splay: high = GROUND + (7.6 if x < 0 else 1.3); lathe('Footing', [(2.6, GROUND), (2.6, high - .8), (2.0, high - .1), (.0005, high - .1)], pale, 4, place=T((X + x, y, 0)) @ turned('Z', 45), smooth=20); block('Foot plate', (2.1, 2.1, .16), plain_steel, at=(X + x, y, high), r=.03); heads([(i * .8, j * .8) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j], T((X + x, y, high + .08)), .11)
shaft = (X - .9, 0)
for z0, z1 in ((GROUND, LOW_STOP - .10), (LOW_STOP + 3.0, CREW - .10), (CREW + 3.0, TOP - 1)): block('Lift shaft', (2.9, 2.9, z1 - z0), cream, at=(shaft[0], 0, (z0 + z1) / 2), r=.06)  # In between, walkway.py puts the lift's stops.
for z in [GROUND + 4 + 4 * k for k in range(27)]: any(e - .1 < z < e + 3 for e in (LOW_STOP, CREW)) or block('Shaft band', (3.0, 3.0, .14), mount_gray, at=(shaft[0], 0, z))
for s in (-1, 1): boxes('Shaft window', [(shaft[0], s * 1.46, FOOT + 4 + 8 * k, .9, .05, 1.7) for k in range(12) if s > 0 or k != CREW_BAY], glass)
def floor_at(z):
    """A walkway on the sides and back. The front stays clear for the carriage."""
    e, w = HALF + 1.9, HALF + .35
    boxes('Floor', [(X + .9, s * (w + e) / 2, z, 2 * e - 1.8, e - w, .14) for s in (-1, 1)] + [(X + (w + e) / 2, 0, z, e - w, 2 * w, .14)], grate); boxes('Floor edge', [(X + .9, s * e, z + .05, 2 * e - 1.8, .10, .34) for s in (-1, 1)] + [(X + e, 0, z + .05, .10, 2 * e, .34)], poppy)
    p = [(X - HALF - .1, -e), (X + e, -e), (X + e, e), (X - HALF - .1, e)]
    for a, b in zip(p, p[1:]): railing((*a, z), (*b, z), mount_gray)
    for s in (-1, 1):
        for x in (-3.6, 0, 3.6): beam((X + x, s * HALF, z - 1.7), (X + x, s * (e - .1), z - .1), .16, poppy)
        block('Flood lamp', (.5, .9, .7), mount_gray, at=(X - HALF + .2, s * (e + .2), z + 1.5), r=.05); block('Flood glass', (.04, .76, .56), lamp_white, at=(X - HALF - .07, s * (e + .2), z + 1.5))
for z in (FOOT, FOOT + 24, FOOT + 48, FOOT + 72): floor_at(z)
block('Roof', (2 * HALF + 3.8, 2 * HALF + 3.8, .22), grate, at=(X, 0, TOP + .3)); e = HALF + 1.85
for k in range(4): q = T((X, 0, TOP + .4)) @ turned('Z', 90 * k); block('Roof edge', (.14, 2 * e + .1, .5), poppy, place=q, at=(e, 0, -.05)); railing((e - .1, -e + .1, 0), (e - .1, e - .1, 0), mount_gray, q)
for k in range(4): q = T((X, 0, TOP + .4)) @ turned('Z', 90 * k + 45) @ T((e * 1.38, 0, 0)); lathe('Warning lamp', [(.0005, 1.75), (.13, 1.68), (.16, 1.4), (.16, 1.2), (.0005, 1.2)], lamp_red, 20, place=q); rod('Warning post', q @ V((0, 0, 0)), q @ V((0, 0, 1.2)), .05, mount_gray)
for s in (-1, 1):  # The rails that the carriage climbs.
    beam((X - HALF - .62, s * HALF, 2.0), (X - HALF - .62, s * HALF, TOP - .5), .34, plain_steel); boxes('Rail foot', [(X - HALF - .42, s * HALF, 3 + 2 * k, .24, .8, .24) for k in range(int((TOP - 5) / 2))], mount_gray)
    beam((X - 2.0, s * 3.0, GROUND + 2), (X - 2.0, s * 3.0, TOP - 1), .30, pipe_blue if s > 0 else plain_steel)
block('Pulley box', (1.7, 6.4, 1.3), mount_gray, at=(X - HALF - .5, 0, TOP - .55), r=.08)
