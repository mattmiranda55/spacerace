"""One painted model for each rocket part. Sizes come from data/parts.json. Each stands on z = 0, and parts on the side face -y, away from the rocket."""
import json
SIZES = {p['id']: p for p in json.load(open(ROOT + 'data/parts.json'))['parts']}
GAP = .01  # Cut off each end, so two parts that touch never share a plane.
FONT = bpy.data.fonts.load(ROOT + 'game/Assets/Menus/Fonts/Jost-600-Semi.ttf', check_existing=True)
foil = mottle(mat('Foil', '#D29A3A', .28, 1), '#B9812A', '#E6B458', 9, 8, .05); panel = mottle(mat('Solar panel', '#101B3A', .2, .3), '#0D1630', '#182752', 6); inside = mat('Inside a bell', '#15110F', .8)
cream = worn(mottle(mat('Worn cream', '#E9DFC8', .4), '#DDD2BA', '#F0E8D5', 1.1, 8, .02, (1, 1, .25)), .22); orange = worn(mottle(mat('Worn orange', '#C8431C', .42), '#B23A17', '#D35227', 1.4, 8, .02, (1, 1, .3)), .22)
black = worn(mottle(mat('Worn black', '#1F2022', .5), '#18191B', '#2B2D30', 3, 8, .03), .15); steel = worn(mottle(mat('Worn steel', '#C4BFB6', .38, 1), '#ADA9A2', '#DAD5CB', 2.2, 8, .02, (1, 1, .2)), .3)
metal = worn(mottle(mat('Worn metal', '#8C8F92', .32, 1), '#73777B', '#A5A8AA', 4, 8, .02), .2); brass = worn(mottle(mat('Worn brass', '#B98A3E', .3, 1), '#A67A34', '#CC9C4C', 3), .2)
CABLE = -1.95  # Where round the rocket the cable cover runs.

def tube(b, z0, z1, m, g=0, segs=96): b.lathe([(R + g, z0), (R + g, z1)], segs, m)
def grimy(*seams):
    """Dirt around each seam: a little above it, and a long way down below it."""
    return lambda z: max([0] + [1 - (z - s) / .05 if z >= s else 1 - (s - z) / .3 for s in seams])
def skin(b, courses, seams=(), r=R):
    """The outside of a part from the bottom up, as (bottom, top, how far it stands out, material). Bands are painted on, so nothing lies on top of anything."""
    dirt = grimy(*seams); last = None
    for z0, z1, g, m in courses:
        cuts = sorted({z0, z1, *[z for s in seams for z in (s - .3, s, s + .05) if z0 < z < z1]})
        b.lathe([(r + g, z) for z in cuts], 96, m, cap=False, sure=True, grime=dirt)
        if last is not None and g != last[0]: b.lathe([(r + last[0], z0), (r + g, z0)], 96, m if g > last[0] else last[1], cap=False, sure=True, smooth=False)
        last = g, m
    for z, g, way in ((courses[0][0], courses[0][2], -1), (courses[-1][1], last[0], 1)):
        i = len(b.v); b.v += [(q * math.cos(2 * math.pi * k / 96), q * math.sin(2 * math.pi * k / 96), z) for q in (r - .04, r + g) for k in range(96)]
        b.face(tuple(i + k for k in range(96))[::way], inside); b.sure.add(len(b.f) - 1)
        for k in range(96): q = (k + 1) % 96; b.face((i + k, i + 96 + k, i + 96 + q, i + q)[::way], metal); b.sure.add(len(b.f) - 1)
def ribs(b, z0, z1, m, n=40, g=.014):
    """Stiffeners up the skin."""
    first = len(b.f); i = len(b.v); w = 4 * n
    for z, d in ((z0, 0), (z0 + .024, g), (z1 - .024, g), (z1, 0)):
        for k in range(n):
            for t, up in ((0, 0), (.48, 0), (.58, 1), (.9, 1)): a = 2 * math.pi * (k + t) / n; r = R + .001 + d * up; b.grime[len(b.v)] = 0 if up else .45; b.v.append((r * math.cos(a), r * math.sin(a), z))
    for j in range(3):
        for k in range(w): q = (k + 1) % w; b.face((i + j * w + k, i + j * w + q, i + (j + 1) * w + q, i + (j + 1) * w + k), m)
    b.sure.update(range(first, len(b.f)))
def weld(b, z, m, r=R): b.lathe([(r - .002, z - .016), (r + .008, z), (r - .002, z + .016)], 96, m, cap=False, sure=True)
def on(a, z, r=R):
    """A place on the skin: x round the rocket, y up, z out."""
    return lambda x, y, up: ((r + up) * math.cos(a + x / r), (r + up) * math.sin(a + x / r), z + y)
def plate(b, place, w, h, lift, m, cut=.03, base=-.004):
    """A cover bent to the skin, with its corners cut."""
    xs = [-w / 2, -w / 2 + cut] + [-w / 2 + cut + (w - 2 * cut) * k / 4 for k in range(1, 4)] + [w / 2 - cut, w / 2]; n = len(xs); ys = [h / 2 - (cut if k in (0, n - 1) else 0) for k in range(n)]; first, i = len(b.f), len(b.v)
    for up in (lift, base): b.v += [place(x, -y, up) for x, y in zip(xs, ys)] + [place(x, y, up) for x, y in zip(xs, ys)]
    for k in range(n - 1): b.face((i + k, i + k + 1, i + n + k + 1, i + n + k), m, True)
    rim = list(range(n)) + list(reversed(range(n, 2 * n)))
    for k, a in enumerate(rim): c = rim[(k + 1) % len(rim)]; b.face((i + a, i + 2 * n + a, i + 2 * n + c, i + c), m)
    b.sure.update(range(first, len(b.f)))
def stud(b, place, x, y, r, up, m, sides=6): b.beam(place(x, y, -.004), place(x, y, up), r, m, sides, r * .8)
def door(b, a, z, w, h, m):
    p = on(a, z); plate(b, p, w + .024, h + .024, .006, inside, .036); plate(b, p, w, h, .014, m)
    for x in (-1, 1):
        for y in (-1, 1): stud(b, p, x * (w / 2 - .035), y * (h / 2 - .035), .011, .02, metal)
def port(b, a, z):
    p = on(a, z); stud(b, p, 0, 0, .075, .018, metal, 16); stud(b, p, 0, 0, .045, .024, inside, 12)
def dome(b, a, z):
    p = on(a, z); stud(b, p, 0, 0, .062, .03, black, 14); stud(b, p, 0, 0, .046, .055, black, 14)
def cable(b, z0, z1, m, w=.16, t=.055):
    """The cable cover up the side, with sloped ends and straps."""
    p = on(CABLE, 0); side = lambda z, up: [p(s * w / 2 * (.82 if up > 0 else 1), z, up) for s in (-1, 1)]
    b.hull(side(z0, -.004) + side(z0, .024) + side(z0 + .14, t) + side(z1 - .14, t) + side(z1, .024) + side(z1, -.004), [(k, k + 1, k + 3, k + 2) for k in range(0, 10, 2)] + [(0, 2, 4, 6, 8, 10), (11, 9, 7, 5, 3, 1), (10, 11, 1, 0)], m)
    n = max(1, round((z1 - z0) / 1.3))
    for k in range(n):
        z = z0 + .14 + (z1 - z0 - .28) * (k + .5) / n; q = [p(x, z + y, up) for up in (-.004, t + .01) for x, y in ((-w * .56, -.025), (w * .56, -.025), (w * .56, .025), (-w * .56, .025))]
        b.hull(q, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], metal)
def letters(b, text, a, z, tall, m):
    """Painted words, bent round the skin."""
    c = bpy.data.curves.new('Letters', 'FONT'); c.body, c.font, c.size, c.resolution_u, c.align_x, c.align_y = text, FONT, tall / .7, 2, 'CENTER', 'CENTER'
    o = bpy.data.objects.new('Letters', c); me = o.to_mesh(); p = on(a, z); i, first = len(b.v), len(b.f); b.v += [p(v.co.x, v.co.y, .004) for v in me.vertices]
    for f in me.polygons: b.face(tuple(i + k for k in (f.vertices if f.normal.z > 0 else reversed(f.vertices))), m)
    b.sure.update(range(first, len(b.f))); o.to_mesh_clear(); bpy.data.objects.remove(o); bpy.data.curves.remove(c)

def nozzle(b, x, y, r, h, segs=40, hoops=4, throat=.34):
    """A curved bell with hoops round it, its mouth at 0."""
    steps = 10 if segs > 30 else 6; curve = [(r * (throat + (1 - throat) * math.sin(t * math.pi / 2) ** .85), h * (1 - t)) for t in (k / steps for k in range(steps + 1))][::-1]; hoop = .035 * r; marks = {round(steps * (q + 1) / (hoops + 1)) for q in range(hoops)}
    out = [(r * .97, 0), (r, 0), (r, .03 * r)]
    for k, (q, z) in enumerate(curve[1:], 1): out += ([(q + .001, z - hoop), (q + hoop, z - hoop * .6), (q + hoop, z + hoop * .3)] if k in marks else []) + [(q - .02 * r, z)]
    b.lathe(out, segs, bell, (x, y, 0), cap=False, sure=True); b.lathe([(q * .95 - .02 * r, z) for q, z in curve[::-2]], segs, inside, (x, y, 0), cap=False, sure=True); b.lathe([(r * .93, .002), (r * .97, 0)], segs, bell, (x, y, 0), cap=False)
    b.lathe([(.001, h * .97), (r * throat, h * .97)], segs, inside, (x, y, 0), cap=False)
def plumbing(b, top, neck, mouth, h):
    """The chamber, its pumps and pipes, and the two struts that steer the bell."""
    t = top - neck; b.lathe([(.1, neck + t * .3), (.17, neck + t * .4), (.18, neck + t * .75), (.1, top)], 32, metal, cap=False); b.lathe([(mouth * .37, neck - .02), (mouth * .37, neck + .02), (.1, neck + t * .3)], 32, metal, cap=False)
    for x, y, w in ((.3, .12, 1), (-.28, -.14, .8)):
        q = .075 * w; b.lathe([(.7 * q, -1.6 * q), (.9 * q, -1.2 * q), (1.5 * q, -.9 * q), (1.5 * q, -.1 * q), (.8 * q, .2 * q), (.8 * q, top - neck - t * .5)], 18, metal, (x, y, neck + t * .5)); b.beam((x, y, neck + t * .5 - q), (x * .4, y * .4, neck - .03), .024, metal, 8)
    for a in (1.75, 3.32): d = Vector((math.cos(a), math.sin(a), 0)); head, foot = d * .56 + Vector((0, 0, top)), d * mouth * .72 + Vector((0, 0, h * .55)); mid = head.lerp(foot, .6); b.beam(head, mid, .032, cream, 10); b.beam(mid, foot, .016, metal, 8)
def thrust_section(b, z0, L, doors):
    """Black panels between a steel foot and an orange top, with doors to get at the engines."""
    top = L - .22; skin(b, [(z0, z0 + .09, .016, metal), (z0 + .09, top, 0, black), (top, top + .05, 0, brass), (top + .05, L - .06, 0, orange), (L - .06, L - GAP, .014, metal)], (top, L - .06))
    for k in range(8): plate(b, on(k * math.pi / 4 + .2, (z0 + .09 + top) / 2), .014, top - z0 - .09, .003, inside, .002)
    for a in doors: door(b, a, (z0 + .09 + top) / 2, .3, (top - z0 - .09) * .6, cream)

def cluster(b, L):
    b.lathe([(.76, .47), (R, .5)], 96, black); thrust_section(b, .5, L, [math.pi / 4 + k * math.pi / 2 for k in range(4)])
    for i in range(9):
        a = 2 * math.pi * (i - 1) / 8; d = 0 if i == 0 else 1.6 * .33; x, y = d * math.cos(a), d * math.sin(a); nozzle(b, x, y, .19, .43, 20, 2, .42); b.lathe([(.12, .41), (.165, .43), (.175, .475)], 24, metal, (x, y, 0), cap=False)
def engine_sl(b, L): b.lathe([(.3, .8), (.72, .8), (R - .02, .84)], 96, black); thrust_section(b, .84, L, (math.pi / 4, -math.pi * .75)); nozzle(b, 0, 0, .46, .6); plumbing(b, .8, .6, .46, .6)
def engine_vac(b, L):
    b.lathe([(.3, .9), (.7, .9), (R - .02, .93)], 96, black); skin(b, [(.93, 1.0, .016, metal), (1.0, 1.34, 0, black), (1.34, 1.39, 0, brass), (1.39, L - .06, 0, steel), (L - .06, L - GAP, .014, metal)], (1.34,)); ribs(b, 1.4, L - .07, steel, 56)
    for k in range(8): plate(b, on(k * math.pi / 4 + .2, 1.17), .014, .34, .003, inside, .002)
    for a in (math.pi / 4, -math.pi * .75): door(b, a, 1.17, .3, .22, cream)
    nozzle(b, 0, 0, .6, .72, 48, 5, .3); plumbing(b, .9, .72, .6, .72)

def solid(b, L):
    """Segments pinned together over a flared skirt, with small rockets on the skirt that pull it clear once it's let go."""
    skirt = SIZES['solid_long_16']['skirt']; wide, z0, z1 = skirt['diameter'] / 2, skirt['bottom'], skirt['top']; hi = L - .5; n = round((hi - z1) / 2.6); each = (hi - z1) / n
    front = round((CABLE + 1) / (2 * math.pi) * 96) % 96; joints = [z1 + each * k for k in range(n + 1)]; courses = []
    for j in range(n):
        lo, up = joints[j] + .06, joints[j + 1] - .06; mid = (lo + up) / 2; tall = each * .24
        check = lambda k, _, j=j: black if (k - front + 5 + 24 * (j % 2)) % 48 < 10 else cream
        courses += [(lo - (.12 if j else .06), lo, .022, metal), (lo, mid - tall, 0, cream), (mid - tall, mid + tall, 0, check), (mid + tall, up, 0, cream)]
    skin(b, courses + [(hi - .06, hi + .06, .022, metal), (hi + .06, hi + .09, 0, brass), (hi + .09, L - .06, 0, orange), (L - .06, L - GAP, .014, metal)], joints[1:] + [L - .06])
    for z in joints[1:]:
        for k in range(24): p = on(2 * math.pi * k / 24, z, R + .022); plate(b, p, .035, .075, .014, black, .008)
    for a in (CABLE + 1, CABLE + 1 + math.pi): letters(b, 'SOLID', a, (hi + .03 + L) / 2, .14, cream)
    cable(b, z1 + .12, hi - .12, cream)
    at = lambda z: wide + (R - wide) * (z - z0) / (z1 - z0); steep = (wide - R) / (z1 - z0)
    b.lathe([(at(z), z) for z in (z0 + .1, z0 + .4, z1 - .3, z1 - .06)] + [(R + .022, z1 - .06), (R + .022, z1)], 96, cream, cap=False, sure=True, grime=grimy(z1, z0 + .1))
    b.lathe([(wide - .06, z0), (wide + .015, z0), (wide + .015, z0 + .1), (at(z0 + .1), z0 + .1)], 96, black, cap=False, sure=True); b.lathe([(.3, z0 + .1), (wide - .06, z0 + .1), (wide - .06, z0)], 96, inside, cap=False)
    for k in range(24):
        a = 2 * math.pi * (k + .5) / 24; b.beam(*[((at(z) + .004) * math.cos(a), (at(z) + .004) * math.sin(a), z) for z in (z0 + .16, z1 - .12)], .016, cream)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; p = lambda x, z, up: ((at(z) + up) * math.cos(a) - x * math.sin(a), (at(z) + up) * math.sin(a) + x * math.cos(a), z + up * steep)
        lo, up = z0 + .38, z0 + .94; ring = lambda w, c, d: [p(x, z, d) for x, z in ((-w, lo + c), (-w + c, lo), (w - c, lo), (w, lo + c), (w, up - c), (w - c, up), (-w + c, up), (-w, up - c))]
        b.hull(ring(.13, .04, -.02) + ring(.13, .04, .1) + ring(.09, .03, .15), [tuple(range(16, 24))] + [(8 * j + k, 8 * j + (k + 1) % 8, 8 * j + 8 + (k + 1) % 8, 8 * j + 8 + k) for j in (0, 1) for k in range(8)], metal)
        for x in (-.055, .055): b.beam(p(x, lo + .03, .07), p(x, lo - .11, .085), .02, bell, 14, .042)
    b.lathe([(.44, z0 + .12), (.44, z0 + .04), (.38, z0 + .02), (.38, z0 - .05), (.31, z0 - .07), (.31, z0 - .14), (.24, z0 - .16)], 48, black, cap=False); nozzle(b, 0, 0, .5, .72, 48, 3, .42)
def tank(b, L, paint, checks):
    """A band where the two tanks inside meet. Checks go under the top edge of a tank with nothing on it."""
    edge = .05; skirt = min(.34, L * .12); lo, hi = edge + skirt, L - edge - skirt; split = lo + (hi - lo) * .42; band = min(.34, (hi - lo) * .16); rows, tall = {6.4: (3, .55), 3.2: (2, .4)}.get(L, (0, 0)) if checks else (0, 0); clear = hi - .06 - rows * tall if rows else hi
    line = split + band * .66; courses = [(GAP, edge, .014, metal), (edge, split - band / 2, 0, paint), (split - band / 2, split + band / 2, 0, black), (split + band / 2, line, 0, paint), (line, line + band * .16, 0, orange), (line + band * .16, clear, 0, paint)]
    courses += [(clear + tall * j, clear + tall * (j + 1), 0, lambda k, _, j=j: black if (k // 12 + j) % 2 else cream) for j in range(rows)]
    n = max(1, round((hi - lo) / 1.5)); welds = [lo + (hi - lo) * k / n for k in range(1, n)]; welds = [z for z in welds if not split - band < z < split + band and z < clear - .05]
    skin(b, courses + [(clear + tall * rows, L - edge, 0, paint), (L - edge, L - GAP, .014, metal)], [lo, hi, L - edge, *welds]); ribs(b, edge, lo, paint); ribs(b, hi, L - edge, paint)
    for z in welds: weld(b, z, paint)
    cable(b, edge * 1.4, L - edge * 1.4, paint)
    for a in (CABLE + 1, CABLE + 1 + math.pi): letters(b, 'LOX', a, (line + band * .16 + clear) / 2, .1, inside); letters(b, 'RP-1', a, (lo + split - band / 2) / 2, .1, inside)
    port(b, CABLE + .42, lo + .12); port(b, CABLE + .42, min(split + .45, clear - .12))
def steel_tank(b, L): tank(b, L, steel, False)
def cream_tank(b, L): tank(b, L, cream, True)

def ringed(b, L, courses, seams=(), rim=brass):
    """A short part between two steel edges, each with a colored ring inside it."""
    skin(b, [(GAP, .035, .014, metal), (.035, .06, 0, rim)] + courses + [(L - .06, L - .035, 0, rim), (L - .035, L - GAP, .014, metal)], seams)
def probe_core(b, L):
    ringed(b, L, [(.06, L - .06, 0, black)])
    for k in range(4): door(b, k * math.pi / 2 + .5, L / 2, .34, .13, metal)
    for a in (-.35, -.35 + math.pi): dome(b, a, L / 2)
def guidance(b, L):
    ringed(b, L, [(.06, L - .14, 0, cream), (L - .14, L - .1, 0, orange), (L - .1, L - .06, 0, cream)], (L - .06,)); z = .25
    for k in range(4): door(b, CABLE + 1 + math.pi / 4 + k * math.pi / 2, z, .48, .3, metal)
    for a in (CABLE + 1, CABLE + 1 + math.pi): letters(b, 'GUIDANCE', a, z + .07, .06, inside); plate(b, on(a, z - .06), .16, .1, .016, black)
    for a in (CABLE + 1 + math.pi / 2, CABLE + 1 - math.pi / 2): dome(b, a, z); p = on(a, z); b.beam(p(.12, -.12, 0), p(.12, .2, .05), .008, metal, 6)
def decoupler(b, L):
    """A clamp band that lets go in the middle, and the truss the next stage's engine sits in."""
    mid = L / 2; ringed(b, L, [(.06, mid - .02, 0, black), (mid - .02, mid + .02, 0, orange), (mid + .02, L - .06, 0, cream)], (mid,))
    for k in range(8): p = on(k * math.pi / 4 + .26, mid); plate(b, p, .1, .19, .045, black, .02); stud(b, p, 0, 0, .022, .056, metal, 8)
    for k in range(8): plate(b, on(k * math.pi / 4 + .65, (mid + L) / 2 - .02), .012, mid - .08, .003, inside, .002); plate(b, on(k * math.pi / 4 + .26, .15), .012, .14, .003, inside, .002)
    up = .88; q = .74
    for k in range(12):
        a, c = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12; f = lambda t, z: (q * math.cos(t), q * math.sin(t), z)
        b.beam(f(a, L), f(c, L + up), .022, redlead, 6); b.beam(f(c, L), f(a, L + up), .022, redlead, 6)
    b.lathe([(q - .03, L + up - .03), (q + .03, L + up - .03), (q + .03, L + up), (q - .03, L + up), (q - .03, L + up - .03)], 64, redlead, cap=False)

def crossed(b, r, z0, z1, count, skip, w, m, steps=4):
    """Beams that cross all the way round, open enough for exhaust to leave between them. Each leans over skip of the count."""
    for k in range(count):
        for way in (-1, 1):
            p = [((r * math.cos(a)), r * math.sin(a), z0 + (z1 - z0) * j / steps) for j in range(steps + 1) for a in [2 * math.pi / count * (k + way * skip * j / steps)]]
            for a, c in zip(p, p[1:]): b.beam(a, c, w, m, 4)
def hot_ring(b, L):
    """An open ring that the next stage's engine lights in, over a shield that turns its fire outward."""
    q, top = .74, L + .88; skin(b, [(GAP, .035, .014, metal), (.035, .06, 0, orange), (.06, .17, 0, black), (.17, .2, .01, metal)])
    b.lathe([(R - .01, .2), (.6, .22), (.34, .36), (.12, .56), (.001, .62)], 48, heat, cap=False, smooth=True)
    crossed(b, q, .19, top - .02, 12, 3, .022, metal, 6)
    for z in (L - .03, top - .05): b.lathe([(q - .03, z), (q + .035, z), (q + .035, z + .05), (q - .03, z + .05), (q - .03, z)], 64, metal, cap=False)

def shell_of(b, prof, tip, foot, m):
    """Two halves that part at a seam: prof is the outline from the bottom, tip the point on it where the color changes."""
    b.lathe(prof[:tip + 1], 96, m, cap=False, sure=True, grime=grimy(prof[0][1] + foot)); b.lathe(prof[tip:], 96, orange, cap=False, sure=True); b.lathe([(.001, prof[0][1]), prof[0]], 96, m, cap=False, smooth=False); end = next(k for k in range(tip, len(prof)) if prof[k][0] < .12)
    for a in (0, math.pi):
        for w, lift, paint in ((.07, .008, metal), (.018, .012, inside)):
            i = len(b.v); first = len(b.f)
            for k, (r, z) in enumerate(prof[:end + 1]):
                (r0, z0), (r1, z1) = prof[max(k - 1, 0)], prof[k + 1]; run = math.hypot(r1 - r0, z1 - z0); out, rise = (z1 - z0) / run, (r0 - r1) / run
                for x, up in ((-w / 2, -.004), (-w / 2, lift), (w / 2, lift), (w / 2, -.004)): q = r + up * out; b.v.append((q * math.cos(a) - x * math.sin(a), q * math.sin(a) + x * math.cos(a), z + up * rise))
            for j in range(end):
                for k in range(3): b.face((i + 4 * j + k, i + 4 * j + k + 1, i + 4 * j + k + 5, i + 4 * j + k + 4), paint)
            b.sure.update(range(first, len(b.f)))
    return end
def latches(b, prof, heights):
    for z in heights:
        k = next(k for k in range(len(prof) - 1) if prof[k + 1][1] >= z); (r0, z0), (r1, z1) = prof[k], prof[k + 1]; r = r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        for a in (0, math.pi): b.box((r * math.cos(a), r * math.sin(a), z - .035), (.06, .13, .07), metal, a)
def vents(b, z, r):
    for k in range(8): p = on(k * math.pi / 4 + math.pi / 8, z, r); stud(b, p, 0, 0, .055, .01, metal, 14); stud(b, p, 0, 0, .038, .013, inside, 14)
def nose_blunt(b, L):
    prof = [(max(R * math.cos(math.pi / 2 * j / 18), .02), .07 + (L - .16) * math.sin(math.pi / 2 * j / 18)) for j in range(19)]; b.lathe([(R + .012, GAP), (R + .012, .06), (R, .07)], 96, metal); shell_of(b, prof, 10, .06, cream); latches(b, prof, (.2, .4)); b.lathe([(.04, L - .12), (.012, L - GAP)], 12, brass)
def pointed(b, L, curve, tip):
    """A nose with a metal foot, a painted band, and an orange tip from a point on its outline."""
    prof = [(R, .07), (R - .001, .11), (R - .002, .19), (R - .003, .2)] + curve; b.lathe([(R + .012, GAP), (R + .012, .06), (R, .07)], 96, metal); end = shell_of(b, prof, tip, .06, lambda k, j: black if j == 1 else cream)
    top = prof[end][1]; latches(b, prof, [.32 + (top - .5) * k / 4 for k in range(5)]); b.lathe([(prof[-1][0], prof[-1][1] - .02), (.012, L - GAP)], 16, brass)
def nose_ogive(b, L):
    H = L - .3; rho = (R * R + H * H) / (2 * R); pointed(b, L, [(math.sqrt(rho * rho - h * h) + R - rho, .2 + h) for h in (H * k / 20 for k in range(1, 20))] + [(.02, L - .1)], 18)
def nose_cone(b, L): pointed(b, L, [(R + (.03 - R) * k / 16, .2 + (L - .3) * k / 16) for k in range(1, 17)], 15)
def nose_two_cone(b, L):
    knee = (R * .68, .2 + (L - .3) * .52); low = [(R + (knee[0] - R) * k / 8, .2 + (knee[1] - .2) * k / 8) for k in range(1, 9)]; pointed(b, L, low + [(knee[0] + (.03 - knee[0]) * k / 8, knee[1] + (L - .1 - knee[1]) * k / 8) for k in range(1, 9)], 11)
def fairing(b, L):
    skin(b, [(GAP, .06, .014, metal), (.06, .16, 0, cream), (.16, .185, 0, orange), (.185, L - GAP, 0, black)], (.06,))
    for k in range(12): p = on(k * math.pi / 6 + math.pi / 12, .24); plate(b, p, .09, .09, .024, metal, .015)
def shell(b, L):
    prof = [(r, z - SHELL + GAP) for r, z in nose(R + .014, 18, 1.8)]; prof[-1] = (.03, L - .2); prof[1:1] = [(prof[0][0], z) for z in (.06, .3)]; end = shell_of(b, prof, 11, .06, cream); latches(b, prof, [.25 + .62 * k for k in range(6)]); vents(b, .62, R + .014)
    b.lathe([(R + .015, .1), (R + .022, .105), (R + .022, .19), (R + .015, .195)], 96, black, cap=False, sure=True); weld_at = prof[3][1]; b.lathe([(R + .012, weld_at - .02), (R + .02, weld_at - .008), (R + .02, weld_at + .008), (R + .01, weld_at + .02)], 96, cream, cap=False, sure=True); b.lathe([(.03, L - .22), (.01, L - GAP)], 12, brass)
def release_ring(b, L):
    b.lathe([(.62, GAP), (.62, L - GAP)], 64, black); b.lathe([(.62, L / 2 - .025), (.645, L / 2 - .02), (.645, L / 2 + .02), (.62, L / 2 + .025)], 64, brass, cap=False)
    for z in (GAP, L - .04): b.lathe([(.62, z), (.65, z), (.65, z + .03), (.62, z + .03)], 64, metal)
    for k in range(6): plate(b, on(k * math.pi / 3 + .3, L / 2, .645), .09, .1, .03, metal, .015)

def bus(b, L, w=.94, panels=True):
    """A foil box in a metal frame, with folded solar panels on two sides and its radiators and boxes on the others."""
    h, z0 = w / 2, .05; b.lathe([(.5, GAP), (.5, .03), (.44, z0)], 40, metal); b.box((0, 0, z0), (w, w, L - GAP - z0), foil)
    for x in (-1, 1):
        for y in (-1, 1): b.box((x * h, y * h, z0 - .005), (.035, .035, L - z0 - .002), metal)
        for z in (z0 - .006, L - GAP - .03): b.box((x * h, 0, z), (.034, w - .03, .034), metal); b.box((0, x * h, z), (w - .03, .034, .034), metal)
    tall = L - z0 - .1
    for x in (-1, 1):
        if panels:
            for k in range(3): b.box((x * (h + .035 + .03 * k), 0, z0 + .045), (.014, w * .92, tall), panel if k == 2 else metal)
            for y in (-1, 1): b.box((x * (h + .06), y * w * .3, z0 + tall * .5), (.1, .05, .05), metal)
        b.box((-x * w * .2, x * h, z0 + .04 + tall * .34), (w * .42, .04, tall * .6), cream); b.box((x * w * .24, x * h, z0 + .04 + tall * .5), (w * .28, .12, tall * .42), black); b.box((x * w * .2, x * h, z0 + .04 + tall * .08), (w * .4, .08, tall * .22), metal)
        for y in (-1, 1): b.beam((x * w * .42, y * w * .42, .035), (x * w * .42, y * w * .42, -.0), .018, bell, 10, .034)
def antenna(b, L):
    b.lathe([(.1, GAP), (.16, .02), (.7, L - .05), (.74, L - .03), (.74, L - .018), (.7, L - .03), (.12, .05)], 64, cream); b.lathe([(.05, .04), (.035, L - .05), (.09, L - .03), (.09, L - GAP)], 16, brass)
    for k in range(3): a = 2 * math.pi * k / 3; b.beam((.46 * math.cos(a), .46 * math.sin(a), .105), (.07 * math.cos(a), .07 * math.sin(a), L - .025), .01, metal, 6)
def camera(b, L):
    deck = L - .26; bus(b, deck); b.lathe([(.36, deck - .01), (.36, deck + .03), (.32, deck + .04), (.32, L - .03), (.335, L - .025), (.335, L - GAP), (.29, L - GAP)], 48, cream, cap=False, sure=True); b.lathe([(.29, L - GAP), (.29, deck + .06)], 48, inside, cap=False, sure=True); b.lathe([(.29, deck + .06), (.02, deck + .05)], 48, mat('Lens', '#0A1420', .05), cap=False, sure=True); b.lathe([(.05, deck + .06), (.05, deck + .16)], 16, black)
    for x in (-1, 1): b.beam((x * .38, .36, deck - .02), (x * .38, .36, L - .06), .05, black, 14, .065)
def radar(b, L):
    deck = L - .22; bus(b, deck); b.box((0, 0, deck - .01), (1.0, .86, .05), metal); b.box((0, 0, deck + .04), (1.02, .88, .06), cream)
    for i in range(6):
        for j in range(4): b.box(((i - 2.5) * .165, (j - 1.5) * .205, deck + .1), (.14, .18, .02), brass)
    b.beam((0, 0, deck + .1), (0, 0, L - GAP), .03, metal, 10, .05)
def thrusters(b, L):
    """Four small nozzles on a wedge: one each way along the skin, one up and one down."""
    b.box((0, .06, .01), (.17, .04, .18), metal); b.hull([(-.06, .05, .03), (.06, .05, .03), (.06, .05, .17), (-.06, .05, .17), (-.045, -.045, .055), (.045, -.045, .055), (.045, -.045, .145), (-.045, -.045, .145)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], cream); b.box((0, -.046, .07), (.05, .012, .06), orange)
    for x, z in ((-1, 0), (1, 0), (0, 1), (0, -1)): b.beam((x * .045, 0, .1 + z * .045), (x * .115, -.01, .1 + z * .1), .014, bell, 12, .034)

side = lambda q: (q.y, -q.x, q.z)
def wedge(b, outline, thick, m, inset=.05):
    """A flat shape standing out from the rocket, thinned to an edge all round."""
    mid = sum((Vector((x, 0, z)) for x, z in outline), Vector()) / len(outline); n = len(outline); thin = [(x + (mid.x - x) * inset * 3, z + (mid.z - z) * inset) for x, z in outline]
    pts = [side(Vector((x, t, z))) for t, ring in ((-thick / 2, thin), (-thick * .15, outline), (thick * .15, outline), (thick / 2, thin)) for x, z in ring]; b.hull(pts, [tuple(range(n)), tuple(reversed(range(3 * n, 4 * n)))] + [(j * n + k, (j + 1) * n + k, (j + 1) * n + (k + 1) % n, j * n + (k + 1) % n) for j in range(3) for k in range(n)], m)
def lander_leg(b, L):
    H = L + SIZES['lander_leg_16']['leg']['reach']; b.lathe([(.33, 0), (.35, .02), (.35, .05), (.16, .13), (.1, .2)], 32, metal); b.ball((0, 0, .2), .09, brass, 16, 8); b.beam((0, 0, .2), (0, 0, H - GAP), .065, metal, 18); b.beam((0, 0, H * .5), (0, 0, H - .05), .105, cream, 20); wedge(b, [(-.02, H * .5), (.17, H * .55), (.15, H - .3), (-.02, H - .05)], .06, orange)
    for z in (H * .5, H * .72, H - .1): b.lathe([(.105, z), (.125, z + .005), (.125, z + .045), (.105, z + .05)], 20, brass if z == H * .5 else metal, cap=False)
def folding_leg(b, L):
    b.beam((0, 0, 0), (0, 0, L), .055, metal, 18); wedge(b, [(-.03, -.02), (.36, -.02), (.52, .18), (.5, .42), (.36, 1.1), (.13, 2.2), (.03, 2.35), (-.03, 2.35)], .1, cream); b.slab([(.33, .02), (.37, .02), (.525, .19), (.508, .42), (.44, .76), (.37, .76)], .098, orange, side)
    for z, x in ((.55, .4), (.95, .32), (1.35, .24)):
        for y in (-1, 1): b.beam((y * .05, .0, z), (y * .05, -x, z - .1), .008, metal, 6)
    for x in (-1, 1): b.beam((x * .045, 0, .75), (x * .045, 0, 2.1), .02, black, 8); b.beam((x * .07, 0, 0), (x * .15, 0, 0), .085, brass, 18)
    b.beam((-.17, 0, 0), (.17, 0, 0), .04, metal, 14); b.lathe([(.055, L - .3), (.075, L - .29), (.075, L - .22), (.055, L - .21)], 18, brass, cap=False)
def foot(b, L): b.lathe([(.25, -.075), (.27, -.06), (.27, -.03), (.13, .05), (.08, .075)], 32, metal); b.lathe([(.14, .045), (.15, .06), (.1, .07)], 24, brass, cap=False)
def lattice(b, edge, step, deep, frame, web, middle, m, webs):
    """Diagonal webs in a frame. The outline goes round counterclockwise, and middle is a height inside it."""
    def bar(p, q, deep, wide, m):
        d = Vector((q[0] - p[0], 0, q[1] - p[1])); o = d.normalized().cross(Vector((0, 1, 0))) * wide / 2; y = Vector((0, deep / 2, 0)); p, q = Vector((p[0], 0, p[1])), Vector((q[0], 0, q[1])); b.hull([p - o - y, p + o - y, p + o + y, p - o + y, q - o - y, q + o - y, q + o + y, q - o + y], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)
    n = len(edge)
    for k in range(n): bar(edge[k], edge[(k + 1) % n], deep, frame, m)
    for way in (-1, 1):
        for j in range(-9, 10):
            t0, t1 = -9, 9; p, d = (j * step, middle), (way * .7071, .7071)
            for k in range(n):
                a, c = edge[k], edge[(k + 1) % n]; nx, nz = c[1] - a[1], a[0] - c[0]; num, den = nx * (a[0] - p[0]) + nz * (a[1] - p[1]), nx * d[0] + nz * d[1]
                if abs(den) > 1e-6: t0, t1 = (t0, min(t1, num / den)) if den > 0 else (max(t0, num / den), t1)
            if t1 - t0 > .03: bar((p[0] + d[0] * t0, p[1] + d[1] * t0), (p[0] + d[0] * t1, p[1] + d[1] * t1), deep * (.84 if way > 0 else .78), web, webs)
def grid_fin(b, L):
    w = SIZES['grid_fin_16']['gridFin']['area'] / L; h, lo, cut = w / 2, .04, .15; lattice(b, [(-h, lo), (h, lo), (h, L - cut), (h - cut, L), (-h + cut, L), (-h, L - cut)], .16, .1, .035, .014, lo, brass, metal)
    b.beam((-.2, 0, -.05), (.2, 0, -.05), .045, metal, 16)
    for x in (-1, 1): b.beam((x * .06, 0, -.05), (x * w * .3, 0, lo), .032, metal, 10); b.beam((x * .2, 0, -.05), (x * .16, 0, -.05), .05, black, 16)

def fin(b, L):
    """A flat fin: a black root in a metal shoe, a metal front edge and an orange tip. Its root lies on the rocket's skin."""
    f = SIZES['fin_16']['fin']; root = -SIZES['fin_16']['diameter'] / 2; rows = [0, .1, .84, 1]; n = 10; i = len(b.v)
    def ring(t):
        front, low, w = L - f['sweep'] * t, .05 * t, .042 - .02 * t
        return [(root + f['span'] * t, y * w, low + (front - low) * q) for q, y in ((1, 0), (.95, .6), (.7, 1), (.25, 1), (0, .15), (0, -.15), (.25, -1), (.7, -1), (.95, -.6), (1, 0))]
    for t in rows:
        for x, y, z in ring(t): b.grime[len(b.v)] = .5 if t < .2 else 0; b.v.append(side(Vector((x, y, z))))
    for j, m in enumerate((black, cream, orange)):
        for k in range(n - 1): b.face((i + j * n + k, i + j * n + k + 1, i + (j + 1) * n + k + 1, i + (j + 1) * n + k), metal if k in (0, 8) and m != orange else m)
    b.face(tuple(i + 3 * n + k for k in range(n - 1)), orange)
    for q in (.3, .6):
        for y in (-1, 1):
            ends = [side(Vector((root + f['span'] * t, y * (.042 - .02 * t), .05 * t + (L - f['sweep'] * t - .05 * t) * q))) for t in (.1, .84)]; b.beam(*ends, .007, metal, 6)
    for x in (-1, 1): b.box((x * .062, -root - .02, .06), (.05, .05, L * .92), metal)
    for z in (.2, .75, 1.3, 1.85): b.beam((-.1, -root - .028, z), (.1, -root - .028, z), .022, brass, 8)
def side_coupler(b, L):
    """Two pads bent to the skins they sit on, with two bolts that let go and a truss between them."""
    d = SIZES['side_coupler_16']['diameter'] / 2; w, t = .23, .035
    for way, m in ((1, cream), (-1, cream)):
        xs = [-w, -w * .6, -w * .2, w * .2, w * .6, w]; i, n = len(b.v), 6; bend = lambda x: R - math.sqrt(R * R - x * x)
        for z in (.02, L - .02):
            for deep in (-.006, t): b.v += [(x, way * (d + bend(x) - deep), z) for x in xs]
        for k in range(n - 1): b.face((i + k, i + k + 1, i + 2 * n + k + 1, i + 2 * n + k), m, True); b.face((i + n + k, i + n + k + 1, i + 3 * n + k + 1, i + 3 * n + k), m, True); b.face((i + k, i + k + 1, i + n + k + 1, i + n + k), m); b.face((i + 2 * n + k, i + 2 * n + k + 1, i + 3 * n + k + 1, i + 3 * n + k), m)
        for k in (0, n - 1): b.face((i + k, i + n + k, i + 3 * n + k, i + 2 * n + k), m)
        for x in (-1, 1):
            for z in (.09, L / 2, L - .09): y = way * (d + bend(w * .82) - t); b.beam((x * w * .82, y + way * .004, z), (x * w * .82, y - way * .014, z), .02, metal, 8)
    y = d - t
    for z in (.2, L - .2):
        b.beam((0, y + .01, z), (0, -y - .01, z), .062, black, 20)
        for at, wide, thick, m in ((y, .1, .03, metal), (-y + .03, .1, .03, metal), (-.02, .085, .03, orange), (-.052, .078, .02, brass)): b.beam((0, at, z), (0, at - thick, z), wide, m, 20)
    for x in (-1, 1):
        for a, c in ((.2, L - .2), (L - .2, .2)): b.beam((x * .15, y + .004, a), (x * .15, -y - .004, c), .018, redlead, 8)

exec(open(ROOT + 'art/outer-banks/wide_parts.py').read())
exec(open(ROOT + 'art/outer-banks/heavy_parts.py').read())
MAKERS = dict(engine_sl_16=engine_sl, engine_vac_16=engine_vac, cluster_sl_16=cluster, decoupler_16=decoupler, hot_ring_16=hot_ring, release_ring_16=release_ring, guidance_16=guidance, probe_core_16=probe_core, thrusters_small=thrusters, grid_fin_16=grid_fin, fin_16=fin, side_coupler_16=side_coupler,
    solid_short_16=solid, solid_long_16=solid, nose_blunt_16=nose_blunt, nose_ogive_16=nose_ogive, nose_cone_16=nose_cone, nose_two_cone_16=nose_two_cone, fairing_16=fairing, lander_leg_16=lander_leg, folding_leg_16=folding_leg, flat_bus_16=bus, flat_antenna_16=antenna, camera_bus_16=camera, radar_bus_16=radar)
MAKERS.update({k: steel_tank for k in SIZES if k.startswith('tank')}); MAKERS.update(WIDE); MAKERS.update(HEAVY)
missing = set(SIZES) - set(MAKERS)
if missing: raise ValueError(f'No model for {missing}')

def make_parts(scene):
    """Every part at the middle of the scene, one on top of the other. They're only for exporting."""
    def one(name, make, L): b = Build(scene, name); make(b, L); return b.done()
    made = [one(k, make, SIZES[k]['length']) for k, make in MAKERS.items()]
    made += [one(k + ' top', {**WIDE, **HEAVY}.get(k, cream_tank), SIZES[k]['length']) for k in SIZES if SIZES[k]['kind'] == 'tank']
    return made + [one('fairing_16 shell', shell, SIZES['fairing_16']['shell']['length']), one('folding_leg_16 foot', foot, 0)] + [one(*extra) for extra in WIDE_EXTRAS + HEAVY_EXTRAS]
