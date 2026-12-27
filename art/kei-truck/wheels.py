"""Four wheels, each a piece of its own that turns round its middle."""
def wheel(name, at, s):
    piece(name); q = T(at) @ (ALONG_Y if s > 0 else turned('X', 90)); R_, w = RADIUS, .078  # z points out of the truck.
    lathe('Tyre', [(.168, -w * .80), (.178, -w * .98), (.215, -w), (.255, -w * .96), (.274, -w * .82), (.278, -w * .60), (.278, w * .60), (.274, w * .82), (.255, w * .96), (.215, w), (.178, w * .98), (.168, w * .80)], rubber, 96, place=q, smooth=50)
    v, f = [], []
    def lug(a0, a1, z0, z1, r0, r1, skew=0.):
        n = len(v); v.extend((r * math.cos(a + (skew if z == z1 else 0)), r * math.sin(a + (skew if z == z1 else 0)), z) for r in (r0, r1) for a, z in ((a0, z0), (a1, z0), (a1, z1), (a0, z1))); f.extend(tuple(n + i for i in g) for g in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)))
    for k in range(44):
        a, d = 2 * math.pi * k / 44, 2 * math.pi / 44
        for e in (-1, 1): lug(a + (d / 2 if e > 0 else 0), a + (d / 2 if e > 0 else 0) + d * .68, *sorted((e * w * .36, e * w * .90)), .262, R_ - .001, .0); lug(a + d * .25 * (1 + e), a + d * .25 * (1 + e) + d * .74, *sorted((e * w * .05, e * w * .28)), .27, R_, e * .03)
    facing(thing('Tread', v, f, rubber, place=q, smooth=0))
    lathe('Rim', [(.170, -w * .85), (.176, -w * .92), (.176, -w * .80), (.160, -w * .6), (.150, w * .30), (.160, w * .62), (.176, w * .80), (.180, w * .93), (.174, w * .97), (.168, w * .84), (.152, w * .62), (.143, w * .28), (.143, -w * .55)], steel, 80, place=q, closed=True, smooth=35)
    face_ = lathe('Wheel face', [(.146, .008), (.140, .024), (.122, .044), (.104, .050), (.084, .042), (.066, .028), (.058, .034), (.046, .040), (.0005, .040), (.0005, .030), (.046, .030), (.066, .018), (.084, .032), (.104, .040), (.122, .034), (.134, .012)], steel, 80, smooth=35); holes_ = [lathe('Hole', [(.0005, -.1), (.0135, -.1), (.0135, .1), (.0005, .1)], under_black, 24, caps=True, place=turned('Z', 45 * k + 22.5) @ T((.111, 0, 0)) @ Matrix.Diagonal((.85, 1.25, 1, 1))) for k in range(8)]
    cut(face_, holes_); gone(*holes_); face_.matrix_world = q; lathe('Drum', [(.0005, .004), (.128, .004), (.128, -.05), (.0005, -.05)], under_black, 48, place=q)
    lathe('Hub cap', [(.036, .038), (.036, .052), (.030, .062), (.0005, .064)], dark, 40, place=q)
    for k in range(4): lathe('Wheel nut', [(.0095, .026), (.0095, .046), (.006, .051), (.0005, .051)], metal, 6, place=q @ turned('Z', 90 * k + 45) @ T((.058, 0, 0)), smooth=0)
    lathe('Valve', [(.0035, 0), (.0035, .028), (.0005, .029)], rubber, 10, place=q @ T((.146, 0, .012)))
TRACK = .625
for name, x, s in (('wheel front left', 0, 1), ('wheel front right', 0, -1), ('wheel back left', REAR, 1), ('wheel back right', REAR, -1)): wheel(name, (x, s * TRACK, RADIUS), s)
