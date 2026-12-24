"""A landing leg and a grid fin, each made for the side that faces +x, folded and out."""
HINGE, LONG, SPREAD = V((1.80, 0, .80)), 10.2, 114  # SPREAD is how far a leg swings, in degrees.
def swing(degrees, at): return T(at) @ turned('Y', degrees) @ T(-V(at))
def on_leg(x, z, lift): a = x / R; return V(((R + lift) * math.cos(a), (R + lift) * math.sin(a), z))
def half_wide(t): return 1.62 - 1.24 * max(0, t - .06) / .94 if t < .955 else (1.62 - 1.24 * .895 / .94) * math.sqrt(max(0, 1 - ((t - .955) / .045) ** 2))
def low_edge(u, t): return HINGE.z + LONG * t + 1.35 * (1 - u * u) * (1 - t) ** 6  # The leg stands on two feet, with an arch between them.
def leg(name, down):
    c = library(name); turn = swing(SPREAD if down else 0, HINGE); nu, nt = 28, 90; ts = [1 - (1 - k / nt) ** 1.25 for k in range(nt + 1)]
    v = [on_leg((2 * i / nu - 1) * half_wide(t), low_edge(2 * i / nu - 1, t), lift) for lift in (.085, .012) for t in ts for i in range(nu + 1)]; w = nu + 1; far = len(v) // 2
    f = [(far * s_ + j * w + i, far * s_ + j * w + i + 1, far * s_ + (j + 1) * w + i + 1, far * s_ + (j + 1) * w + i) for s_ in (0, 1) for j in range(nt) for i in range(nu)]
    rim = [i for i in range(w)] + [j * w + nu for j in range(1, nt + 1)] + [nt * w + i for i in range(nu - 1, -1, -1)] + [j * w for j in range(nt - 1, 0, -1)]; f += [(rim[k], rim[(k + 1) % len(rim)], rim[(k + 1) % len(rim)] + far, rim[k] + far) for k in range(len(rim))]
    facing(thing('Leg panel', v, f, leg_black, place=turn))
    for k in (-1, 1):
        edge_ = [on_leg(k * (half_wide(t) - .02), low_edge(1, t), .085) for t in [j / 40 * .955 for j in range(41)]]; sweep('Leg tube', edge_, circle(.095, 20), leg_black, up=(1, 0, 0), place=turn); foot_ = edge_[0]
        lathe('Leg knuckle', [(.0005, -.17), (.15, -.17), (.17, -.13), (.17, .13), (.15, .17), (.0005, .17)], titanium, 32, place=turn @ T((HINGE.x, foot_.y, HINGE.z)) @ turned('X', 90))
        for t in (.30, .46, .62): z = HINGE.z + LONG * t; prism('Leg gusset', [(.40, 0), (.66, 0), (.40, .24)], -.022, .022, leg_black, place=turn @ frame(on_leg(0, z, .07), (0, 0, 1), (1, 0, 0)) @ Matrix.Diagonal((k, 1, 1, 1)))
        for t0, t1 in ((.16, .30), (.32, .46)):
            m = [on_leg(k * (half_wide(t) - .30 - e * (half_wide(t) - .30 - .56)), HINGE.z + LONG * t, .0875) for t, e in ((t0, 0), (t1, 0), (t1, 1), (t0, 1))]; path = [p for a, b in zip(m, m[1:] + m[:1]) for p in [on_leg((math.atan2(a.y, a.x) + (math.atan2(b.y, b.x) - math.atan2(a.y, a.x)) * j / 8) * R, a.z + (b.z - a.z) * j / 8, .0875) for j in range(8)]]
            sweep('Leg seam', path, [(-.008, -.002), (.008, -.002), (.008, .002), (-.008, .002)], dark_seam, up=[V((p.x, p.y, 0)).normalized() for p in path], closed=True, place=turn)
    # The strut's cover down the middle, cut slantwise at both ends.
    cuts = ((.15, .30, .0), (.19, .47, .36), (.30, .47, .44), (.80, .40, .42), (.90, .37, .34), (.955, .22, .02)); v = []
    for t, wide_, tall in cuts: z = HINGE.z + LONG * t; v += [on_leg(x, z, y) for x, y in ((-wide_, .02), (-wide_, .02 + tall * .62), (-wide_ * .74, .06 + tall), (wide_ * .74, .06 + tall), (wide_, .02 + tall * .62), (wide_, .02))]
    f = [(j * 6 + k, j * 6 + k + 1, j * 6 + k + 7, j * 6 + k + 6) for j in range(len(cuts) - 1) for k in range(5)] + [tuple(range(5, -1, -1)), tuple(range(len(v) - 6, len(v)))]; o = facing(thing('Strut cover', v, f, leg_black, place=turn, smooth=25)); b = o.modifiers.new('Edge', 'BEVEL'); b.width = .03; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(25)
    tip = on_leg(0, HINGE.z + LONG * .985, .10); lathe('Foot', [(.0005, -.14), (.26, -.14), (.30, -.10), (.30, .06), (.20, .14), (.0005, .14)], titanium, 40, place=turn @ T(tip) @ (turned('Y', -SPREAD)))
    studs([turn @ frame(on_leg(k * .56, HINGE.z + LONG * (.20 + .035 * j), .085), (math.cos(k * .56 / R), math.sin(k * .56 / R), 0)) for k in (-1, 1) for j in range(17)], .016)
    if down:
        a, b = V((R - .05, 0, 6.9)), turn @ on_leg(0, HINGE.z + LONG * .90, -.10); d = b - a
        for k, (r_, e) in enumerate(((.20, .30), (.165, .53), (.13, .77), (.095, 1.))): rod('Strut', a + d * (.0 if k == 0 else (.28, .51, .75)[k - 1]), a + d * e, r_, alu if k else titanium, 32)
        for e, r_ in ((.30, .225), (.53, .19), (.77, .155)): rod('Strut collar', a + d * (e - .008), a + d * (e + .004), r_, titanium, 32)
        block('Strut mount', (.30, .70, .60), leg_black, r=.05, at=(R + .02, 0, 6.9))
    return c
leg_up, leg_down = leg('leg folded', False), leg('leg down', True)
FOOT = (swing(SPREAD, HINGE) @ on_leg(0, HINGE.z + LONG * .985, .10)).z - .14  # Where the ground is when the legs are down.

FIN_HINGE = V((R + .20, 0, TANKS + .85))
def grid_fin(name, out_):
    c = library(name); turn = T(FIN_HINGE) @ turned('Y', 90 if out_ else 0); edge_ = [(-.34, .34), (-.86, .78), (-.86, 2.20), (-.70, 2.42), (.70, 2.42), (.86, 2.20), (.86, .78), (.34, .34)]; deep = .11
    for a, b in zip(edge_, edge_[1:] + edge_[:1]): a, b = V((0, *a)), V((0, *b)); sweep('Fin rim', [a, b], [(-.028, -deep), (.028, -deep), (.028, deep), (-.028, deep)], titanium, up=(1, 0, 0), place=turn); rod('Fin corner', a - V((deep, 0, 0)), a + V((deep, 0, 0)), .030, titanium, 12, place=turn)
    def clip(p, d):
        lo, hi = -9., 9.; cy, cz = 0, 1.4
        for (ay, az), (by, bz) in zip(edge_, edge_[1:] + edge_[:1]):
            ny, nz = bz - az, ay - by; side = -1 if ny * (cy - ay) + nz * (cz - az) > 0 else 1; ny *= side; nz *= side; over = ny * (p[0] - ay) + nz * (p[1] - az); rate = ny * d[0] + nz * d[1]
            if abs(rate) < 1e-9:
                if over > 0: return None
            elif rate > 0: hi = min(hi, -over / rate)
            else: lo = max(lo, -over / rate)
        return (lo, hi) if hi - lo > .02 else None
    for way in (-1, 1):
        d = (math.sqrt(.5), way * math.sqrt(.5))
        for k in range(-12, 13):
            p = (k * .27, 1.4); span = clip(p, d)
            if span: sweep('Fin web', [(0, p[0] + d[0] * e, p[1] + d[1] * e) for e in span], [(-.008, -deep * .9), (.008, -deep * .9), (.008, deep * .9), (-.008, deep * .9)], titanium, up=(1, 0, 0), place=turn)
    prism('Fin arm', rounded([(-.16, -.05), (.16, -.05), (.33, .36), (-.33, .36)], .03, 4), -.09, .09, titanium, place=turn @ turned('Z', 90)); rod('Fin shaft', (0, -.34, 0), (0, .34, 0), .105, titanium, 32, place=turn)
    for k in (-1, 1): block('Fin bracket', (.36, .11, .42), composite, r=.03, at=(R + .12, k * .40, FIN_HINGE.z))
    return c
fin_up, fin_out = grid_fin('fin folded', False), grid_fin('fin out', True)
