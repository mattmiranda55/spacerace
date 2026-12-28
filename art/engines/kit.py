"""Bent pipes, rings, bolts and flanges for engines, on top of Build from outer-banks/common.py. FINE makes everything rounder: 1 for a close look, less for the game."""
if 'FINE' not in globals(): FINE = 1.
def sides(n, least=6): return max(least, round(n * FINE))
def way(pts, per=8):
    """A smooth line through some points."""
    p = [Vector(q) for q in pts]; p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]; out = []; per = max(2, round(per * FINE))
    for j in range(1, len(p) - 2):
        a, c, d, e = p[j - 1:j + 3]
        for k in range(per): t = k / per; out.append(((c * 2) + (d - a) * t + (a * 2 - c * 5 + d * 4 - e) * t * t + (c * 3 - a - d * 3 + e) * t ** 3) / 2)
    return out + [p[-2]]
def pipe(b, pts, r, m, n=16, per=8):
    """A round pipe through some points. r is one width, or one for each point."""
    line = way(pts, per); n = sides(n); last = len(line) - 1; i = len(b.v); steps = len(pts) - 1
    def wide(k):
        if not isinstance(r, (list, tuple)): return r
        t = k / last * steps; j = min(int(t), steps - 1); return r[j] + (r[j + 1] - r[j]) * (t - j)
    ahead = [(line[min(k + 1, last)] - line[max(k - 1, 0)]).normalized() for k in range(last + 1)]; u = ahead[0].orthogonal().normalized()
    for k, (p, d) in enumerate(zip(line, ahead)):
        u = (u - d * u.dot(d)).normalized(); v = d.cross(u); b.v += [tuple(p + (u * math.cos(2 * math.pi * q / n) + v * math.sin(2 * math.pi * q / n)) * wide(k)) for q in range(n)]
    for k in range(last):
        for q in range(n): w = (q + 1) % n; b.face((i + k * n + q, i + k * n + w, i + (k + 1) * n + w, i + (k + 1) * n + q), m, True)
    b.face(tuple(i + q for q in reversed(range(n))), m); b.face(tuple(i + last * n + q for q in range(n)), m)
def turn_on(b, place, prof, m, n=24, smooth=True):
    """A turned shape at a place that isn't upright. prof is (width, distance along the place's z)."""
    i = len(b.v); b.lathe(prof, sides(n), m, smooth=smooth); b.v[i:] = [tuple(place @ Vector(v)) for v in b.v[i:]]
def facing(at, towards): return Matrix.Translation(Vector(at)) @ Vector(towards).to_track_quat('Z', 'Y').to_matrix().to_4x4()
def out(a, r, z): a = math.radians(a); return Vector((r * math.cos(a), r * math.sin(a), z))
def hoop(b, z, wide, r, m, at=(0, 0), n=64, tall=1., round_=10):
    k = sides(round_); b.lathe([(wide + r * math.cos(t), z + r * tall * math.sin(t)) for t in (-math.pi + 2 * math.pi * j / k for j in range(k + 1))], sides(n), m, (*at, 0), cap=False, sure=True)
def band(b, z0, z1, wide, thick, m, at=(0, 0), n=64):
    """A flat ring with its edges taken off."""
    e = min(thick, z1 - z0) * .3; b.lathe([(wide - .02, z0), (wide + thick - e, z0), (wide + thick, z0 + e), (wide + thick, z1 - e), (wide + thick - e, z1), (wide - .02, z1)], sides(n), m, (*at, 0), cap=False, sure=True, smooth=False)
def bolts(b, z, wide, count, r, tall, m, at=(0, 0)):
    for k in range(count): a = 2 * math.pi * k / count; p = (at[0] + wide * math.cos(a), at[1] + wide * math.sin(a), z); b.beam(p, (p[0], p[1], z + tall), r, m, 6)
def flange(b, at, towards, r, thick, m, count=0):
    """Two plates where pipes meet, with a dark gap between them."""
    q = facing(at, towards); e = thick * .15; turn_on(b, q, [(r - e, -thick), (r, -thick + e), (r, -e * .7), (r * .93, -e * .5), (r * .93, e * .5), (r, e * .7), (r, thick - e), (r - e, thick)], m, 24, False)
    for k in range(count): a = 2 * math.pi * k / count; b.beam(q @ Vector((r * .85 * math.cos(a), r * .85 * math.sin(a), -thick * 1.4)), q @ Vector((r * .85 * math.cos(a), r * .85 * math.sin(a), thick * 1.4)), r * .075, m, 6)
def skin_of(prof):
    """How wide a turned shape is at a height."""
    def f(z):
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            if min(z0, z1) <= z <= max(z0, z1) and z0 != z1: return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        return prof[0][0] if abs(z - prof[0][1]) < abs(z - prof[-1][1]) else prof[-1][0]
    return f
def crisp(o, angle=38):
    """Smooth where it curves, and sharp where two faces meet at a real edge."""
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(angle)); return o
def hung(b, height, size=1.):
    """Moves an engine so the joint it swings on is at 0, with the mouth below."""
    b.v = [((x * size), (y * size), (z - height) * size) for x, y, z in b.v]
