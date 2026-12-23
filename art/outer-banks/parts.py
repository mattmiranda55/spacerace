"""One painted model for each rocket part. Sizes come from data/parts.json. Each stands on z = 0, and parts on the side face -y, away from the rocket."""
import json
SIZES = {p['id']: p for p in json.load(open(ROOT + 'data/parts.json'))['parts']}
GAP = .01  # Cut off each end, so two parts that touch never share a plane.
foil = mottle(mat('Foil', '#D29A3A', .28, 1), '#B9812A', '#E6B458', 9, 8, .05); panel = mottle(mat('Solar panel', '#101B3A', .2, .3), '#0D1630', '#182752', 6); inside = mat('Inside a bell', '#15110F', .8)

def tube(b, z0, z1, m, g=0, segs=96): b.lathe([(R + g, z0), (R + g, z1)], segs, m)
def ring(b, z, h=.022, g=.012, m=None): b.lathe([(R, z), (R + g, z), (R + g, z + h), (R, z + h)], 96, m or seam, cap=False)
def rivets(b, *rows):
    for z in rows:
        for k in range(48): a = 2 * math.pi * k / 48; b.box(((R + .003) * math.cos(a), (R + .003) * math.sin(a), z), (.012, .022, .022), seam, a)
def raceway(b, z0, z1, m): b.box((R * math.cos(-1.95), R * math.sin(-1.95), z0), (.14, .18, z1 - z0), m, -1.95)
def nozzle(b, x, y, r, h, segs=32):
    out = [(1, 0), (.95, .2), (.82, .45), (.6, .7), (.36, .88), (.27, .95), (.42, 1)]; w = .035
    b.lathe([(r * q, h * t) for q, t in out], segs, bell, (x, y, 0), cap=False)
    b.lathe([(r * (q - w), h * t) for q, t in reversed(out)], segs, inside, (x, y, 0), cap=False); b.lathe([(r * (1 - w), 0), (r, 0)], segs, bell, (x, y, 0), cap=False)
def check(b, z0, rows, h):
    b.lathe([(R + .003, z0 + h * j) for j in range(rows + 1)], 96, lambda k, j: black if (k // 12 + j) % 2 else cream)

def cluster(b, L):
    for i in range(9): a = 2 * math.pi * (i - 1) / 8; d = 0 if i == 0 else 1.6 * .33; nozzle(b, d * math.cos(a), d * math.sin(a), .19, .5, 24)
    tube(b, .25, 1.0, black); tube(b, 1.0, 1.07, brass, .012); tube(b, 1.07, L - GAP, orange); rivets(b, .34, .9)
def engine_sl(b, L): nozzle(b, 0, 0, .46, .8); tube(b, .45, .9, black); tube(b, .9, .97, brass, .012); tube(b, .97, L - GAP, orange); rivets(b, .52)
def engine_vac(b, L):
    nozzle(b, 0, 0, .6, 1.05); b.lathe([(R + (.012 if j % 2 else 0), .9 + (L - GAP - .9) * j / 24) for j in range(25)], 96, steel)
def steel_tank(b, L):
    tube(b, GAP, L - GAP, steel); ring(b, GAP); n = max(1, round(L / 2.1))
    for i in range(1, n): ring(b, L * i / n)
    rivets(b, .12, *[L * i / n - .1 for i in range(1, n)], L - .14); raceway(b, .02, L - .02, cream)
def cream_tank(b, L):
    band = {6.4: 3, 3.2: 2}.get(L, 0) * .6; tube(b, GAP, L - GAP, cream); ring(b, GAP); ring(b, L * .45); rivets(b, .12)
    if band: check(b, L - .02 - band, round(band / .6), .6)
    else: tube(b, L - .3, L - .16, black, .003)
    raceway(b, .02, L - .02 - band, cream)
def probe_core(b, L): tube(b, GAP, L - GAP, black); ring(b, .03, .04, .016, brass); ring(b, L - .07, .04, .016, brass)
def decoupler(b, L):
    tube(b, GAP, L - GAP, black); ring(b, .05, .05, .016, brass); ring(b, L - .1, .05, .016, brass); up = .88; q = .74
    for k in range(12):
        a, c = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12; f = lambda t, z: (q * math.cos(t), q * math.sin(t), z)
        b.beam(f(a, L), f(c, L + up), .022, redlead, 6); b.beam(f(c, L), f(a, L + up), .022, redlead, 6)
    b.lathe([(q - .03, L + up - .03), (q + .03, L + up - .03), (q + .03, L + up), (q - .03, L + up), (q - .03, L + up - .03)], 64, redlead, cap=False)
def guidance(b, L):
    tube(b, GAP, L - GAP, black); ring(b, .02, .03, .014, brass); ring(b, L - .05, .03, .014, brass)
    for k in range(4): a = k * math.pi / 2 + .4; b.box((R * math.cos(a), R * math.sin(a), .18), (.05, .3, .22), brass, a)
def nose_blunt(b, L):
    f = lambda j: (max(R * math.cos(math.pi / 2 * j / 20), .02), GAP + (L - .1) * math.sin(math.pi / 2 * j / 20)); b.lathe([f(j) for j in range(13)], 96, cream); b.lathe([f(j) for j in range(12, 21)], 96, orange); b.lathe([(.04, L - .12), (.012, L - GAP)], 12, brass)
def fairing(b, L): tube(b, GAP, L - GAP, black, .005)
def shell(b, L):
    q = [(r, z - SHELL + GAP) for r, z in nose(R + .02, 24, 1.8)]; q[-1] = (.03, L - .2); b.lathe(q[:11], 96, cream); b.lathe(q[10:], 96, orange); b.lathe([(.03, L - .22), (.01, L - GAP)], 12, brass); ring(b, .04, .03, .034, brass); ring(b, 1.1, .02, .03)
    for a in (0, math.pi): b.box(((R + .02) * math.cos(a), (R + .02) * math.sin(a), .05), (.02, .05, 1.05), seam, a)
def release_ring(b, L): b.lathe([(.62, GAP), (.62, L - GAP)], 64, brass)
def bus(b, L, extra=None):
    b.lathe([(.68, GAP), (.7, .04), (.7, L - .04), (.68, L - GAP)], 8, foil, smooth=False)
    for k in range(8):
        if k % 2: a = math.pi / 8 + 2 * math.pi * k / 8 + math.pi / 8; b.box((.655 * math.cos(a - math.pi / 8), .655 * math.sin(a - math.pi / 8), .06), (.02, .44, L - .12), panel, a - math.pi / 8)
def antenna(b, L): b.lathe([(.12, GAP), (.72, L - .04), (.74, L - GAP), (.7, L - GAP), (.1, .05)], 64, cream); b.lathe([(.03, .04), (.05, L - .02)], 12, brass)
def camera(b, L): bus(b, L - .25); b.lathe([(.32, L - .3), (.32, L - .03), (.27, L - GAP)], 48, black); b.lathe([(.26, L - .02), (.02, L - .012)], 48, mat('Lens', '#0A1420', .05))
def radar(b, L): bus(b, L - .2); b.lathe([(.62, L - .22), (.66, L - .05), (.64, L - GAP)], 6, cream, smooth=False)
def thrusters(b, L):
    b.box((0, 0, .02), (.16, .16, .16), cream)
    for x in (-1, 1): b.beam((x * .08, 0, .1), (x * .15, 0, .1), .025, bell, 10, .045)
def lander_leg(b, L):
    H = L + SIZES['lander_leg_16']['leg']['reach']; b.lathe([(.35, 0), (.35, .06), (.12, .15)], 32, steel); b.beam((0, 0, .1), (0, 0, H - GAP), .07, steel, 14); b.beam((0, 0, H * .5), (0, 0, H - .05), .11, cream, 14)
    b.slab([(-.02, H * .5), (.16, H * .55), (.14, H - .3), (-.02, H - .05)], .06, orange, lambda q: (q.y, -q.x, q.z))
def folding_leg(b, L):
    side = lambda q: (q.y, -q.x, q.z); b.beam((0, 0, 0), (0, 0, L), .055, steel, 14)
    b.slab([(-.03, -.02), (.36, -.02), (.52, .18), (.5, .42), (.36, 1.1), (.13, 2.2), (.03, 2.35), (-.03, 2.35)], .1, cream, side); b.slab([(.3, -.021), (.361, -.021), (.525, .18), (.505, .42), (.44, .8), (.34, .8)], .112, orange, side); b.beam((-.12, 0, 0), (.12, 0, 0), .075, brass, 14)
def foot(b, L): b.lathe([(.27, -.075), (.27, -.03), (.13, .05), (.08, .075)], 32, steel)
def grid_fin(b, L):
    w = SIZES['grid_fin_16']['gridFin']['area'] / L; n = 6
    for i in range(n): t = i / (n - 1); h = .035 if 0 < i < n - 1 else .05; b.box(((t - .5) * w, 0, -.1), (h, .1, L + .1), brass); b.box((0, 0, t * (L - h)), (w, .09, h), brass)
    b.beam((-.2, 0, -.05), (.2, 0, -.05), .05, steel, 12)

MAKERS = dict(engine_sl_16=engine_sl, engine_vac_16=engine_vac, cluster_sl_16=cluster, decoupler_16=decoupler, release_ring_16=release_ring, guidance_16=guidance, probe_core_16=probe_core, thrusters_small=thrusters, grid_fin_16=grid_fin,
    nose_blunt_16=nose_blunt, fairing_16=fairing, lander_leg_16=lander_leg, folding_leg_16=folding_leg, flat_bus_16=bus, flat_antenna_16=antenna, camera_bus_16=camera, radar_bus_16=radar)
MAKERS.update({k: steel_tank for k in SIZES if k.startswith('tank')})
missing = set(SIZES) - set(MAKERS)
if missing: raise ValueError(f'No model for {missing}')

def make_parts(scene):
    """Every part at the middle of the scene, one on top of the other. They're only for exporting."""
    def one(name, make, L): b = Build(scene, name); make(b, L); return b.done()
    made = [one(k, make, SIZES[k]['length']) for k, make in MAKERS.items()]
    made += [one(k + ' top', cream_tank, SIZES[k]['length']) for k in SIZES if k.startswith('tank')]
    return made + [one('fairing_16 shell', shell, SIZES['fairing_16']['shell']['length']), one('folding_leg_16 foot', foot, 0)]
