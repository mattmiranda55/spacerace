"""The large rocket's engine: a smooth black bell, few thick pipes, and bare metal only at the top. Meters, with the mouth at 0, then hung from its joint."""
BIG_TALL, BIG_MOUTH = 5.38, 1.24
soot = mottle(mat('Engine black', '#17181A', .36), '#141517', '#1D1E21', 2.2, 6, .008); burnt = mottle(mat('Burnt steel', '#38332F', .38, .75), '#2B2826', '#4C433B', 5, 8, .015)
bright = mottle(mat('Machined steel', '#B9BABB', .24, .95), '#A9ABAD', '#CBCBCA', 5, 6, .008); blued = mat('Heat blue', '#2C4668', .22, .95); gold_pipe = mat('Gold pipe', '#B0915C', .26, .95); red_ring = mat('Engine red', '#A32A1A', .4)
BIG_BELL = [(1.24, .0), (1.225, .28), (1.19, .56), (1.135, .84), (1.06, 1.12), (.965, 1.40), (.85, 1.68), (.735, 1.92), (.67, 2.06)]
def big_engine(b):
    n = sides(96); at = [(p.x, p.z) for p in way([(r, 0, z) for r, z in BIG_BELL], 3)]
    b.lathe([(1.20, .0), (1.252, .0), (1.262, .02), (1.262, .085), (1.24, .10)] + [(r, z) for r, z in at if z > .11], n, soot, cap=False, sure=True)
    b.lathe([(r - .035, z) for r, z in at[::-1]] + [(1.20, 0)], n, inside, cap=False, sure=True); b.lathe([(.64, 2.05), (.001, 2.06)], sides(48), inside, cap=False, sure=True)
    # The collar, with one red ring on it, and the narrow part above.
    hoop(b, 2.13, .69, .082, soot, n=96, round_=14); band(b, 2.215, 2.255, .655, .028, red_ring, n=96)
    neck = [(p.x, p.z) for p in way([(.655, 0, 2.20), (.64, 0, 2.29), (.52, 0, 2.48), (.39, 0, 2.70), (.33, 0, 2.86), (.31, 0, 3.00), (.33, 0, 3.12)], 4)]; b.lathe(neck, sides(72), soot, cap=False, sure=True)
    hoop(b, 2.80, .375, .092, soot, n=72, round_=14); hoop(b, 3.12, .345, .058, soot, n=72)
    b.lathe([(p.x, p.z) for p in way([(.32, 0, 3.14), (.40, 0, 3.22), (.41, 0, 3.33), (.37, 0, 3.41), (.43, 0, 3.49), (.475, 0, 3.58), (.46, 0, 3.68), (.40, 0, 3.76)], 4)], sides(72), soot, cap=False, sure=True)
    pumps = ((0, .87, .33), (142, .73, .27))  # Which way, how far out, how wide.
    # One thick plate ties the chamber and both pumps together.
    for (x, y), r in [((0, 0), .575)] + [(out(a, d, 0).xy, w + .05) for a, d, w in pumps]:
        b.lathe([(.01, 3.74), (r - .03, 3.74), (r, 3.77), (r, 3.815), (r - .018, 3.825), (r - .018, 3.845), (r, 3.855), (r, 3.905), (r - .025, 3.93), (.01, 3.93)], sides(72), soot, (x, y, 0), cap=False, sure=True)
    for a, d, w in pumps: b.box((*out(a, d / 2, 0).xy, 3.75), (d, w * 1.7, .17), soot, math.radians(a))
    bolts(b, 3.925, .475, 30, .018, .055, bright)
    # The chamber's top: bare metal, a ring of ports, and the joint it hangs from.
    b.lathe([(.43, 3.93), (.43, 3.975), (.36, 4.02), (.325, 4.10)], sides(64), bright, cap=False, sure=True); b.lathe([(p.x, p.z) for p in way([(.325, 0, 4.10), (.35, 0, 4.18), (.385, 0, 4.30), (.395, 0, 4.48), (.385, 0, 4.60), (.33, 0, 4.69)], 4)], sides(64), burnt, cap=False, sure=True)
    for k in range(8):
        a = 45 * k + 20; q = facing(out(a, .37, 4.46), out(a, 1, 0)); turn_on(b, q, [(.085, 0), (.085, .045), (.07, .06), (.07, .075), (.045, .08), (.045, .055)], burnt, 20); turn_on(b, q, [(.042, .04), (.042, .092), (.02, .10)], bright, 12)
        for j in range(6): c = 2 * math.pi * j / 6; b.beam(q @ Vector((.058 * math.cos(c), .058 * math.sin(c), .06)), q @ Vector((.058 * math.cos(c), .058 * math.sin(c), .088)), .008, bright, 6)
    band(b, 4.69, 4.75, .30, .135, bright); band(b, 4.765, 4.815, .30, .125, burnt); bolts(b, 4.66, .39, 22, .016, .235, bright)
    b.lathe([(.33, 4.815), (.33, 4.85), (.275, 4.89), (.262, 4.97), (.285, 4.985), (.285, 5.02), (.235, 5.05), (.235, 5.27)], sides(56), bright, cap=False, sure=True); b.lathe([(.235, 5.27), (.243, 5.28), (.243, 5.355), (.225, 5.38), (.01, 5.38)], sides(56), blued, cap=False, sure=True); hoop(b, 5.15, .237, .010, burnt)
    # The larger pump, and its wide elbow into the narrow part.
    x = .87; b.lathe([(p.x, p.z) for p in way([(.20, 0, 2.98), (.215, 0, 3.08), (.27, 0, 3.17), (.275, 0, 3.27), (.235, 0, 3.35), (.27, 0, 3.44), (.315, 0, 3.55), (.32, 0, 3.66), (.28, 0, 3.75)], 4)], sides(56), soot, (x, 0, 0), cap=False, sure=True)
    pipe(b, [(x, 0, 3.02), (x + .01, 0, 2.82), (x - .05, 0, 2.60), (x - .21, 0, 2.45), (x - .42, 0, 2.47)], [.20, .205, .20, .18, .16], soot, 28, 6); hoop(b, 2.98, .205, .028, soot, (x, 0), 40)
    b.lathe([(.27, 3.93), (.27, 3.99), (.215, 4.02), (.205, 4.12), (.245, 4.14), (.245, 4.21), (.21, 4.23), (.20, 4.33), (.225, 4.35), (.225, 4.39), (.155, 4.42), (.145, 4.50)], sides(48), bright, (x, 0, 0), cap=False, sure=True); b.lathe([(.145, 4.50), (.152, 4.51), (.152, 4.565), (.135, 4.58), (.01, 4.58)], sides(40), blued, (x, 0, 0), cap=False, sure=True); bolts(b, 3.985, .245, 16, .014, .03, burnt, (x, 0)); bolts(b, 4.20, .225, 14, .012, .03, burnt, (x, 0))
    # The big pipe that swings round the front, from the pump down to the ring at the throat.
    q = Vector((x + .10, -.17, 4.18)); d = Vector((.45, -1, .10)).normalized(); turn_on(b, facing(q, d), [(.13, -.06), (.13, .08), (.115, .10)], bright, 28); flange(b, q + d * .15, d, .175, .035, bright, 14)
    pipe(b, [q + d * .16, q + d * .30 + Vector((0, 0, .02)), (1.03, -.66, 4.08), (.96, -.76, 3.72), (.83, -.76, 3.32), (.60, -.66, 2.98), (.34, -.50, 2.83), (.08, -.40, 2.80)], [.108, .112, .115, .115, .115, .112, .108, .10], soot, 24, 7)
    flange(b, (.965, -.755, 3.76), (.12, .05, 1), .142, .022, soot)
    # The smaller pump behind, closed at the top, with a pipe of its own round the other side.
    c = out(142, .73, 0); b.lathe([(p.x, p.z) for p in way([(.10, 0, 3.02), (.17, 0, 3.05), (.215, 0, 3.15), (.20, 0, 3.28), (.245, 0, 3.40), (.262, 0, 3.55), (.24, 0, 3.75)], 4)], sides(48), soot, (c.x, c.y, 0), cap=False, sure=True)
    b.lathe([(.225, 3.93), (.225, 3.98), (.19, 4.00), (.19, 4.22), (.215, 4.24), (.215, 4.29), (.18, 4.33), (.12, 4.39), (.01, 4.41)], sides(44), burnt, (c.x, c.y, 0), cap=False, sure=True); bolts(b, 4.28, .20, 12, .012, .035, bright, (c.x, c.y)); bolts(b, 3.975, .207, 14, .012, .03, bright, (c.x, c.y))
    e = out(142, 1, 0); side = out(175, 1, 0); p = c + side * .19 + Vector((0, 0, 4.11)); flange(b, p + side * .02, side, .125, .028, bright, 10)
    pipe(b, [p, p + side * .14, out(168, 1.08, 3.92), out(176, 1.04, 3.55), out(190, .88, 3.18), out(204, .62, 2.92), out(222, .40, 2.80)], .078, soot, 20, 6); pipe(b, [(c.x, c.y, 3.05), (c.x, c.y, 2.80), out(140, .70, 2.50), out(134, .69, 2.26), out(131, .70, 2.14)], [.10, .085, .062, .055, .05], soot, 18, 6)
    # Thin lines from the ring at the throat to the collar.
    for a in (62, 250, 318): pipe(b, [out(a, .42, 2.83), out(a, .60, 2.80), out(a + 3, .705, 2.62), out(a + 4, .735, 2.38), out(a + 4, .735, 2.16)], .026, soot, 12, 5); turn_on(b, facing(out(a + 4, .735, 2.20), (0, 0, 1)), [(.04, 0), (.044, .01), (.044, .07), (.034, .08)], burnt, 14)
    # Valves in the corner between the chamber and the pump, and the gold line over them.
    for (vx, vy, vz), (w, l, h) in (((.52, -.17, 3.94), (.20, .17, .24)), ((.545, .12, 3.94), (.17, .19, .30)), ((.50, -.02, 4.19), (.15, .20, .13)), ((-.18, .47, 3.93), (.24, .13, .17))):
        b.box((vx, vy, vz), (w, l, h), bright, .1); b.box((vx, vy, vz + h * .32), (w * 1.1, l * 1.1, h * .12), burnt, .1); b.box((vx, vy, vz + h), (w * .7, l * .7, .025), burnt, .1)
    for px, py, pz, t in ((.47, -.27, 4.05, (-.2, -1, 0)), (.57, -.27, 4.05, (.2, -1, 0)), (.53, .22, 4.10, (.1, 1, 0)), (.50, -.13, 4.27, (-.1, -1, 0))): turn_on(b, facing((px, py, pz), t), [(.042, -.02), (.042, .05), (.052, .055), (.052, .085), (.03, .095)], bright, 16)
    pipe(b, [out(-15, .38, 4.60), out(-15, .52, 4.63), (.64, -.13, 4.60), (.70, -.10, 4.48), (.72, -.08, 4.32)], .034, gold_pipe, 14, 6); pipe(b, [out(12, .38, 4.55), (.55, .13, 4.62), (.70, .15, 4.52), (.76, .12, 4.38)], .020, gold_pipe, 10, 6)
    pipe(b, [out(120, .38, 4.58), out(124, .52, 4.60), out(134, .62, 4.48), out(140, .66, 4.36)], .024, gold_pipe, 12, 6)
    # Lugs the pushrods hold on to.
    for a in (228, 318):
        for e_ in (-.055, .055): t = math.radians(a); p = out(a, .47, 3.93) + Vector((-math.sin(t), math.cos(t), 0)) * e_; b.box(p, (.13, .028, .13), bright, t); s_ = Vector((-math.sin(t), math.cos(t), 0)) * .014; turn_on(b, facing(p + Vector((0, 0, .13)) - s_, s_), [(.065, 0), (.065, .028)], bright, 18, False)
    hung(b, BIG_TALL)
