"""Canopies, lines and risers. A canopy stands on the point where its lines meet, with up along z. Everything about it is a number in MAIN and DROGUE."""
import random
from mathutils import noise

def cloth(name, color, through=.42):
    """Thin nylon: some light comes through, and it's a little creased along the seams."""
    m = paint(name, color, .72, edge=0); n, l = m.node_tree.nodes, m.node_tree.links; b = shader(m, 'BSDF_PRINCIPLED'); end = shader(m, 'OUTPUT_MATERIAL')
    t = n.new('ShaderNodeBsdfTranslucent'); t.inputs[0].default_value = linear(color); x = n.new('ShaderNodeMixShader'); x.inputs[0].default_value = through
    uv = n.new('ShaderNodeTexCoord'); fit = n.new('ShaderNodeMapping'); fit.inputs['Scale'].default_value = (7, 1.1, 1); crease = n.new('ShaderNodeTexNoise'); crease.inputs['Scale'].default_value = 1.0; crease.inputs['Detail'].default_value = 4
    bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .35; bump.inputs['Distance'].default_value = .05
    l.new(uv.outputs['UV'], fit.inputs[0]); l.new(fit.outputs[0], crease.inputs['Vector']); l.new(crease.outputs[0], bump.inputs['Height'])
    for s_ in (b, t): l.new(bump.outputs[0], s_.inputs['Normal'])
    l.new(b.outputs[0], x.inputs[1]); l.new(t.outputs[0], x.inputs[2]); l.new(x.outputs[0], end.inputs[0]); return m
orange_ = cloth('chute orange', '#f2691c'); white_ = cloth('chute white', '#eeebe3'); tape = paint('chute tape', '#d9d5ca', .8, edge=0); cord = paint('chute cord', '#cfcabd', .8, edge=0); strap = paint('chute strap', '#4c4a45', .85, edge=0, grain=.3, grain_size=90); link = paint('chute link', '#a9acaf', .3, 1., edge=.002)

# Outlines from the vent to the hem, as (out, up), in shares of how wide it is when it's open. The hem is at 0.
OPEN = [(.045, .985), (.20, .965), (.42, .885), (.65, .745), (.85, .55), (.97, .335), (1.0, .17), (.975, .06), (.93, .0)]
REEFED = [(.045, 1.50), (.14, 1.47), (.26, 1.37), (.36, 1.20), (.40, 1.0), (.385, .76), (.33, .48), (.265, .22), (.215, .0)]
CONE = [(.06, .66), (.24, .615), (.48, .49), (.70, .345), (.88, .195), (.98, .07), (1.0, .0)]
# wide is half of it, in meters. Three mains this size let the capsule down at about 8 m/s.
MAIN = dict(wide=13.4, gores=36, rings=10, colors='OOWWOOWWOO', shape=OPEN, gap=.0, puff=.24, sail=.055, lines=38., cord=.016, hem=.05)
DROGUE = dict(wide=2.3, gores=20, rings=9, colors='OOOWWWOOO', shape=CONE, gap=.13, puff=.20, sail=.0, lines=8.5, cord=.009, hem=.02)

def even(shape, count):
    """Points along an outline, the same distance apart."""
    pts = curve([(x, 0, z) for x, z in shape], 24); run = [0.]
    for a, b in zip(pts, pts[1:]): run.append(run[-1] + (b - a).length)
    def at(t):
        d = t * run[-1]; i = max(1, next((k for k, r in enumerate(run) if r >= d), len(run) - 1)); u = (d - run[i - 1]) / max(run[i] - run[i - 1], 1e-9); return pts[i - 1].lerp(pts[i], u)
    return at, run[-1]

def cords(name, pairs, r, m, place, sides=5):
    """Many thin straight lines in one object."""
    v, f = [], []
    for a, b in pairs:
        a, b = V(a), V(b); d = (b - a).normalized(); x = d.orthogonal().normalized(); y = d.cross(x); o = len(v)
        for p in (a, b): v += [p + (x * math.cos(2 * math.pi * k / sides) + y * math.sin(2 * math.pi * k / sides)) * r for k in range(sides)]
        f += [(o + k, o + (k + 1) % sides, o + sides + (k + 1) % sides, o + sides + k) for k in range(sides)]
    return thing(name, v, f, m, place=place, smooth=80)

def canopy(name, spec, place, seed=0, shape=None, full=1.):
    """One canopy with its lines, standing on the point where they meet. full is how much its rings fill out, 1 when it's open."""
    q = dict(spec); shape = shape or q['shape']; W, G, N, up = q['wide'], q['gores'], q['rings'], q['lines']; at, length = even(shape, N); rnd = random.Random(seed); A, Rw = 8, 5
    turn = rnd.random() * 6.28
    def point(t, a, out=0.):
        """t runs from the vent to the hem, and a round it in gores."""
        p = at(min(max(t, 0), 1)); b = at(min(t + .01, 1)) - at(max(t - .01, 0)); face = V((-b.z, 0, b.x)); face = (face if face.x + face.z > 0 else -face).normalized()
        u = a % 1; bulge = math.sin(math.pi * u); chord = 2 * math.pi * p.x * W / G; ang = 2 * math.pi * a / G + turn
        push = bulge ** .8 * chord * q['puff'] + out; r, z = p.x * W + face.x * push, p.z * W + face.z * push
        # Between its lines the hem is drawn up a little, and no canopy is quite round.
        z += bulge * q['hem'] * W * .5 * max(0, (t - .9) / .1) ** 2; c = V((math.cos(ang), math.sin(ang), 0)); sway = noise.noise(V((c.x * 1.3, c.y * 1.3, t * 2 + seed * 7))) * .035 * W * t
        return V((c.x * (r + sway), c.y * (r + sway), z + up))
    v, f, of, uv = [], [], [], []
    for ring in range(N):
        t0, t1 = ring / N, (ring + 1 - q['gap']) / N; o = len(v); count = G * A
        for j in range(Rw + 1):
            t = t0 + (t1 - t0) * j / Rw
            for k in range(count):
                a = k / A; sail = full * q['sail'] * W / N * 1.65 * (j / Rw) ** 2 * math.sin(math.pi * (a % 1)) * (2.6 if ring > 3 else 1.2)
                v.append(point(t, a, sail)); uv.append((a, t * 14 + seed))
        for j in range(Rw):
            for k in range(count): f.append((o + j * count + k, o + (j + 1) * count + k, o + (j + 1) * count + (k + 1) % count, o + j * count + (k + 1) % count)); of.append(0 if q['colors'][ring] == 'O' else 1)
    thing(name, v, f, [orange_, white_], of=of, place=place, smooth=70, uv=uv)
    # Tapes over the seams, and round the vent and the hem.
    w = .0035 * W; steps = 30; v, f = [], []
    for g in range(G):
        o = len(v)
        for j in range(steps + 1):
            p = point(j / steps, g, .012); c = 2 * math.pi * g / G + turn; side = V((-math.sin(c), math.cos(c), 0)); lift = (p - point(j / steps, g, 0)).normalized() * .012; v += [p - side * w, p - side * w + lift, p + side * w + lift, p + side * w]
        f += [(o + 4 * j + k, o + 4 * j + (k + 1) % 4, o + 4 * j + 4 + (k + 1) % 4, o + 4 * j + 4 + k) for j in range(steps) for k in range(4)]
    thing(name + ' tapes', v, f, tape, place=place, smooth=60)
    for t in (0, 1): sweep(name + ' band', [point(t, k / A, .006) for k in range(G * A)], round_rect(.010 * W ** .5, .022 * W ** .5, .004), tape, up=(0, 0, 1), closed=True, place=place)
    hem = [point(1, g) for g in range(G)]; vent = [point(0, g) for g in range(G)]
    cords(name + ' lines', [(p, (0, 0, 0)) for p in hem] + [(vent[g], vent[g + G // 2]) for g in range(G // 2)], q['cord'], cord, place)
    return place

def leaning(foot, lean, turn):
    """A place at a point, with up leaning away from straight."""
    return Matrix.Translation(foot) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Rotation(math.radians(lean), 4, 'Y')

def ring_link(at, r, place=None):
    lathe('Link', [(r + .035 * math.cos(a), .035 * math.sin(a)) for a in [2 * math.pi * k / 12 for k in range(12)]], link, 40, place=Matrix.Translation(at) @ Matrix.Rotation(math.pi / 2, 4, 'X'), closed=True)

def band(name, a, b, w=.09): rod(name, a, b, .02, strap, 8).data; d = V(b) - V(a); return sweep(name, [a, b], round_rect(w, .022, .008), strap, up=d.orthogonal())
