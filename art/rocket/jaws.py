"""The nose that stays on the booster: a collar round the upper stage, and two halves that open like jaws so the stage can leave through them."""
NR, COLLAR, JAW, SHOULDER, WALL = 2.95, UPPER + .05, 14.0, 8.3, .11
def nose(z):
    """How wide the nose is at a height above the jaws' hinge."""
    return NR if z <= SHOULDER else NR * max(0, 1 - ((z - SHOULDER) / (JAW - SHOULDER)) ** 1.9) ** .70
carbon_black = paint('nose black', '#141518', .34, edge=0, grain=.05, grain_size=220, coat=.25, wear=.12); chalk = paint('chalk letters', '#dcdbd5', .5, edge=0)
lining = gridded('jaw lining', '#6e1712', '#0c0c0d', ((1.158, .83, .045), (1.158, .83, .045)), .62, vary=.14); line_red = paint('red line', '#c23a1c', .45, edge=0)
wide_wall = round_wall(NR)

collar = library('collar')
lathe('Collar', [(R - .06, .0), (R + .03, .0), (R + .03, .16), (R + .08, .34), (NR - .10, 1.92), (NR, 2.30), (NR, COLLAR - .03), (NR - .02, COLLAR), (NR - WALL, COLLAR), (NR - WALL, 2.34), (R + .06, .50), (R - .06, .10)], carbon_black, 256, closed=True)
lathe('Collar lining', [(NR - WALL - .003, COLLAR - .25), (NR - WALL - .003, 2.36)], paint('collar inside', '#1c1d20', .6, edge=0), 192)
band(COLLAR - .22, .17, titanium, .012, NR); studs([wide_wall(4 * k + 2, COLLAR - .135) @ T((0, .012, 0)) for k in range(90)], .018); studs([round_wall(R + .03)(5 * k, .08) for k in range(72)], .018)
lathe('Red line', [(NR + .0015, 6.92), (NR + .0025, 6.95), (NR + .0015, 6.98)], line_red, 192); words('SPACE RACE', -90, 7.52, .78, chalk, wide_wall, spread=1.12, cut=.08); words('SPACE RACE', 90, 7.52, .78, chalk, wide_wall, spread=1.12, cut=.08)
for a in (-38, 142): flag(a, 5.6, .85, wide_wall)
for k in range(12): prism('Collar vent', round_rect(.16, .30, .05), -.02, .010, dark_seam, place=wide_wall(30 * k + 15, 2.75))
for a in (0, 180):
    turn = turned('Z', a)
    for y in (-.62, 0, .62): block('Hinge base', (.20, .22, .34), titanium, place=turn, r=.03, at=(NR + .02, y - .17, COLLAR - .17)); block('Hinge base', (.20, .22, .34), titanium, place=turn, r=.03, at=(NR + .02, y + .17, COLLAR - .17))
    rod('Hinge pin', (NR + .06, -.95, COLLAR), (NR + .06, .95, COLLAR), .055, alu, 24, place=turn)

jaw = library('jaw')
def lining_at(z): return z if z < SHOULDER else SHOULDER + (z - SHOULDER) * (JAW - WALL * 1.4 - SHOULDER) / (JAW - SHOULDER)
zs = [SHOULDER * k / 16 for k in range(17)] + [SHOULDER + (JAW - SHOULDER) * (1 - (1 - k / 60) ** 2) for k in range(1, 61)]; na = 72; w = na + 1
def skin_grid(inner):
    v, uv, run, last = [], [], 0., None
    for z in zs:
        r = max(nose(z) - (WALL if z <= SHOULDER else WALL * (nose(z) / NR) ** .3 if nose(z) > .3 else nose(z) * .35), .0) if inner else nose(z); h = lining_at(z) if inner else z; run += math.dist((r, h), last) if last else 0; last = (r, h)
        for i in range(w): a = math.radians(-90 + 180 * i / na); v.append((r * math.cos(a), r * math.sin(a), h)); uv.append((math.radians(180 * i / na) * (NR - WALL), run))
    return v, uv
grid = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(len(zs) - 1) for i in range(na)]
v0, _ = skin_grid(False); v1, uv1 = skin_grid(True); facing(thing('Jaw', v0, grid, carbon_black)); lined = facing(thing('Jaw lining', v1, grid, lining, uv=uv1))
rim = [j * w for j in range(len(zs) - 1, -1, -1)] + list(range(1, w)) + [j * w + na for j in range(1, len(zs))]; n = len(rim)
facing(thing('Jaw rim', [v0[i] for i in rim] + [v1[i] for i in rim], [(k, k + 1, n + k + 1, n + k) for k in range(n - 1)], carbon_black, smooth=30))
for y in (-1, 1):
    side_ = [V((.0, y * (nose(z) + .004), z)) for z in zs if z < JAW - .02]; sweep('Jaw edge', side_, [(-.012, -.03), (.055, -.03), (.055, .012), (-.012, .012)] if y > 0 else [(-.055, -.03), (.012, -.03), (.012, .012), (-.055, .012)], titanium, up=[V((0, y, 0))] * len(side_))
    sweep('Jaw seal', [V((.004, y * max(nose(z) - .055, 0), z - .02)) for z in zs if z < JAW - .25], circle(.018, 10), black, up=(1, 0, 0))
    for z in [.55 + .92 * k for k in range(13)]: r_ = nose(z); tilt = math.atan2(nose(z - .05) - nose(z + .05), .10); block('Latch', (.13, .05, .20), titanium, place=T((.075, y * (r_ + .010), z)) @ turned('X', y * math.degrees(tilt)), r=.012)
studs([wide_wall(-84 + 6 * k, z) for z in (.10, .30) for k in range(29)], .015)
for z in (3.0, 6.0): sweep('Jaw ring', [((NR - WALL - .03) * math.cos(math.radians(-88 + 176 * k / 60)), (NR - WALL - .03) * math.sin(math.radians(-88 + 176 * k / 60)), z) for k in range(61)], [(-.04, -.05), (.03, -.05), (.03, .05), (-.04, .05)], hull)
for y in (-1, 1): block('Jaw arm', (.10, .22, 2.4), titanium, r=.03, at=(NR - WALL - .12, y * .62, 1.3))
for y in (-.62, 0, .62): prism('Hinge arm', rounded([(-.13, -.12), (.10, -.12), (.10, .55), (-.03, .75), (-.13, .75)], .05, 5), -.06, .06, titanium, place=T((NR + .06, y, 0)))
WIDEST = 34
def head(at, open_=0.):
    """Puts the collar and the jaws on a booster's top. open_ runs from 0 shut to 1 wide open."""
    copy(collar, at)
    for a in (0, 180): hinge = V((NR + .06, 0, COLLAR)); copy(jaw, at @ turned('Z', a) @ T(hinge) @ turned('Y', WIDEST * open_) @ T((-hinge.x, 0, 0)))
    if open_:
        for a in (0, 180):
            for y in (-1.05, 1.05): foot_ = V((NR - WALL - .22, y, COLLAR - 1.5)); q = T(hinge) @ turned('Y', WIDEST * open_) @ T((-hinge.x, 0, 0)); end = q @ V((math.sqrt((NR - WALL) ** 2 - y * y) - .05, y, 1.7)); half = foot_.lerp(end, .55); rod('Jaw ram', foot_, half, .075, titanium, 24, place=at @ turned('Z', a)); rod('Jaw ram rod', half, end, .045, alu, 20, place=at @ turned('Z', a))
