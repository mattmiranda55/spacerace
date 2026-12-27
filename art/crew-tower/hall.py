"""The walkway's hall: a cream car with rounded corners, deep black windows, and strips of light along the floor and the ceiling."""
SIDE, OUT_SIDE = .98, 1.30  # Where its walls are, inside and outside.
WINDOW_Z = 1.47; BAYS = 4; STEP = (HALL1 - HALL0) / BAYS; WINDOWS = [HALL0 + STEP * (k + .5) for k in range(BAYS)]
LOOK_IN, LOOK_OUT = oval(1.72, .94, .27), oval(1.44, .70, .21)
def both(points): return points + [(-y, z) for y, z in reversed(points)]
OUTSIDE_ = [(p.x, p.y) for p in rounded([(-.80, -.42, 0), (.80, -.42, 0), (1.30, .02, 0), (1.30, 2.32, 0), (.92, 2.74, 0), (-.92, 2.74, 0), (-1.30, 2.32, 0), (-1.30, .02, 0)], [.22, .22, .34, .36, .30, .30, .36, .34], 10)]
SHRUNK = [(y * .978, 1.16 + (z - 1.16) * .984) for y, z in OUTSIDE_]

piece('hall outside')
skin_ = pipe_shell('Hall skin', OUTSIDE_, SHRUNK, HALL0 - .45, HALL1 + .10, cream)
carve(skin_, [prism('Tool', shifted(LOOK_OUT, x, WINDOW_Z), -2, 2, frame_black) for x in WINDOWS])
for s in (-1, 1):
    run('Stripe', [(s * (OUT_SIDE + .003), z) for z in (.62, .80)], [HALL0 - .42, HALL1 + .06], poppy); run('Stripe', [(s * (OUT_SIDE + .003), z) for z in (.55, .585)], [HALL0 - .42, HALL1 + .06], navy)
    for x in WINDOWS:
        q = [V((x + a, s * (OUT_SIDE + .002), WINDOW_Z + b)) for a, b in LOOK_OUT]; sweep('Window seal', q, round_rect(.055, .030, .010), frame_black, up=(0, s, 0), closed=True); q = [V((x + a * 1.045, s * (OUT_SIDE + .002), WINDOW_Z + b * 1.09)) for a, b in LOOK_OUT]; sweep('Window rim', q, round_rect(.014, .030, .005), brass, up=(0, s, 0), closed=True)
        prism('Window pane', shifted(LOOK_OUT, x, WINDOW_Z), s * (OUT_SIDE - .030), s * (OUT_SIDE - .034), pane)
for k in range(BAYS + 1):
    x = HALL0 + STEP * k
    if k < BAYS and k: pipe_shell('Outside rib', [(y * 1.014, 1.16 + (z - 1.16) * 1.012) for y, z in OUTSIDE_], [(y * .99, 1.16 + (z - 1.16) * .99) for y, z in OUTSIDE_], x - .055, x + .055, cream)
for x in (HALL0 + STEP * .5, HALL0 + STEP * 2.5): block('Air unit', (1.5, .95, .34), panel_white, at=(x, 0, 2.90), r=.06); [block('Air unit slat', (1.3, .03, .02), frame_black, at=(x, -.36 + .09 * k, 3.075)) for k in range(9)]
for s in (-1, 1): rod('Roof rail', (HALL0, s * .80, 3.02), (HALL1, s * .80, 3.02), .022, mount_gray, 10); [rod('Roof post', (HALL0 + STEP * k / 2, s * .80, 2.70), (HALL0 + STEP * k / 2, s * .80, 3.02), .018, mount_gray, 8) for k in range(2 * BAYS + 1)]
rod('Roof pipe', (HALL0 - .3, .52, 2.80), (HALL1 + .5, .52, 2.80), .055, pipe_blue); rod('Roof pipe', (HALL0 - .3, -.52, 2.79), (HALL1 + .5, -.52, 2.79), .045, chrome)

piece('hall truss')
TRUSS0, TRUSS1, DEEP = 5.4, HALL1 + .55, -2.75; low = lambda x: -.95 + (DEEP + .95) * (x - TRUSS0) / (TRUSS1 - TRUSS0); n = 7; xs = [TRUSS0 + (TRUSS1 - TRUSS0) * k / n for k in range(n + 1)]
for s in (-1, 1):
    y = s * .74; beam((TRUSS0 - .3, y, -.52), (TRUSS1, y, -.52), .16, poppy); beam((TRUSS0, y, low(TRUSS0)), (TRUSS1, y, DEEP), .18, poppy); beam((TRUSS0 - .3, y, -.52), (TRUSS0, y, low(TRUSS0)), .13, poppy)
    for k in range(n + 1): beam((xs[k], y, -.52), (xs[k], y, low(xs[k])), .10, poppy); (k < n) and beam((xs[k], y, -.52), (xs[k + 1], y, low(xs[k + 1])), .10, poppy); block('Joint plate', (.34, .03, .30), poppy, at=(xs[k], y + s * .07, -.60), r=.01); block('Joint plate', (.34, .03, .30), poppy, at=(xs[k], y + s * .07, low(xs[k]) + .06), r=.01)
for k in range(n + 1): beam((xs[k], -.74, low(xs[k])), (xs[k], .74, low(xs[k])), .10, poppy); (k < n) and beam((xs[k], (-1) ** k * .74, low(xs[k])), (xs[k + 1], (-1) ** (k + 1) * .74, low(xs[k + 1])), .07, poppy)

piece('hall inside')
ends = [HALL0, HALL1]
for s in (-1, 1):
    wall_ = prism('Wall', [(HALL0, .27), (HALL1, .27), (HALL1, 1.99), (HALL0, 1.99)], s * SIDE, s * (SIDE + .025), panel_white); carve(wall_, [prism('Tool', shifted(LOOK_IN, x, WINDOW_Z), -2, 2, frame_black) for x in WINDOWS])
    for x in WINDOWS:
        near, far = [(x + a, s * (SIDE - .004), WINDOW_Z + b) for a, b in LOOK_IN], [(x + a, s * (OUT_SIDE - .028), WINDOW_Z + b) for a, b in LOOK_OUT]; loft('Window well', [near, far], frame_black)
        sweep('Window frame', [V((x + a * 1.02, s * SIDE, WINDOW_Z + b * 1.035)) for a, b in LOOK_IN], round_rect(.060, .024, .010), frame_black, up=(0, -s, 0), closed=True)
        run('Grille', [(s * (SIDE - .003), z) for z in (.36, .52)], [x - .55, x + .55], grille, uv=True); sweep('Grille edge', [V((x + a, s * (SIDE - .003), .44 + b)) for a, b in oval(1.12, .18, .03, 5)], round_rect(.012, .008, .003), panel_white, up=(0, -s, 0), closed=True)
    # Light along the floor and the ceiling, each between two white lips with a brass bead.
    run('Floor light', [(s * .955, .235), (s * .925, .150), (s * .870, .085)], ends, glow_white, smooth=60); run('Lip', [(s * SIDE, .275), (s * .945, .265), (s * .955, .235)], ends, panel_white); run('Kick', [(s * .870, .085), (s * .845, .060), (s * .800, .055), (s * .790, .0)], ends, frame_black)
    run('Ceiling light', [(s * .935, 2.045), (s * .880, 2.150), (s * .770, 2.235)], ends, glow_white, smooth=60); run('Lip', [(s * SIDE, 1.985), (s * .950, 1.990), (s * .935, 2.045)], ends, panel_white); run('Lip', [(s * .770, 2.235), (s * .745, 2.260), (s * .700, 2.270), (s * .690, 2.320)], ends, panel_white)
    for p in ((.957, .240), (.937, 2.040), (.878, 2.148), (.768, 2.237)): rod('Bead', (HALL0, s * p[0], p[1]), (HALL1, s * p[0], p[1]), .0065, brass, 8)
    for k in range(1, 2 * BAYS):  # Clips that hold the light's covers.
        x = HALL0 + STEP * k / 2; run('Clip', [(s * .953, .237), (s * .921, .152), (s * .868, .089)], [x - .012, x + .012], panel_white); run('Clip', [(s * .932, 2.045), (s * .877, 2.147), (s * .768, 2.231)], [x - .012, x + .012], panel_white)
    rail_ = SIDE - .085; rod('Handrail', (HALL0 + .12, s * rail_, .885), (HALL1 - .12, s * rail_, .885), .021, frame_black, 20)
    for k in range(BAYS + 1):
        x = min(max(HALL0 + STEP * k, HALL0 + .22), HALL1 - .22); rod('Rail sleeve', (x - .17, s * rail_, .885), (x + .17, s * rail_, .885), .0245, orange, 20); sweep('Rail bracket', rounded([(x, s * SIDE, .81), (x, s * rail_, .81), (x, s * rail_, .87)], .03, 6, False), circle(.011, 12), chrome, up=(1, 0, 0)); lathe('Rail foot', [(.030, 0), (.028, .008), (.0005, .009)], chrome, 24, place=frame((x, s * SIDE, .81), (0, -s, 0)) @ LAID)
def ring_at(x, wide, thick, m, lift=0.):
    """A frame round the hall's walls and ceiling."""
    line_ = [(SIDE, .27), (SIDE, 1.985), (.935, 2.045), (.880, 2.150), (.770, 2.235), (.700, 2.31)]; path = [V((x, y, z)) for y, z in both(line_)]; middle = V((x, 0, 1.2)); sweep('Rib', path, round_rect(wide, thick, .006), m, up=[(middle - p).normalized() if 0 < i < len(path) - 1 else V((0, -math.copysign(1, p.y), 0)) for i, p in enumerate(path)])
for k in range(1, BAYS): ring_at(HALL0 + STEP * k, .13, .05, panel_white); ring_at(HALL0 + STEP * k, .030, .058, orange)
run('Ceiling', [(-.70, 2.318), (.70, 2.318)], ends, holes, uv=True)
for k in range(1, 2 * BAYS): run('Ceiling joint', [(-.70, 2.316), (.70, 2.316)], [HALL0 + STEP * k / 2 - .004, HALL0 + STEP * k / 2 + .004], joint)
for x in WINDOWS: lathe('Air vent', [(.115, 0), (.110, -.012), (.095, -.016), (.090, -.006), (.070, -.006), (.066, -.018), (.050, -.020), (.046, -.008), (.028, -.010), (.0005, -.026)], panel_white, 48, place=T((x, 0, 2.318)))
run('Floor', [(-.80, 0), (.80, 0)], ends, mat_black); boxes('Floor rib', [((HALL0 + HALL1) / 2, -.60 + .05 * k, .003, HALL1 - HALL0, .022, .006) for k in range(25)], mat_black)
for s in (-1, 1): boxes('Floor inlay', [((HALL0 + HALL1) / 2, s * .690, .002, HALL1 - HALL0, .012, .006)], brass)

# The ends: a black doorway in a white wall.
INNER_ = both([(.80, .0), (SIDE + .02, .20), (SIDE + .02, 2.02), (.74, 2.34)])
def end_wall(x0, x1):
    w = across('End wall', INNER_, x0, x1, panel_white); carve(w, [across('Tool', shifted(oval(1.42, 2.20, .30), 0, 1.0), x0 - .1, x1 + .1, frame_black)])
end_wall(HALL0 - .03, HALL0); end_wall(HALL1, HALL1 + .03)
for x, up_ in ((HALL0, 1), (HALL1, -1)): sweep('Door frame', [V((x, y, z)) for y, z in arch(shifted(oval(1.46, 2.24, .30), 0, 1.0))], round_rect(.055, .030, .010), orange, up=(up_, 0, 0))
cap_ = across('End cap', OUTSIDE_, HALL1 + .03, HALL1 + .10, cream); carve(cap_, [across('Tool', shifted(oval(1.42, 2.20, .30), 0, 1.0), HALL1 - .1, HALL1 + .3, frame_black)])
sweep('Way in frame', [V((HALL1 + .10, y, z)) for y, z in arch(shifted(oval(1.46, 2.24, .30), 0, 1.0))], round_rect(.09, .05, .014), orange, up=(1, 0, 0))
