import bpy, math, random
from mathutils import Vector, Matrix, noise

OUT = ROOT + 'out/looks/'
# Heights of the stock rocket's parts in meters, from data/parts.json.
ENGINE, TANKS, PROBE, DECOUPLER, VACUUM, TANK2, GUIDE, RING, SHELL, TOP = 0, 1.5, 14.3, 14.6, 15.1, 16.9, 18.5, 19.1, 19.4, 24.0
R = 0.8
BASE = .17  # The top of the pad.

def linear(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c) + (1,)

def node(m, kind): return next(n for n in m.node_tree.nodes if n.type == kind)

GRIME = (.3, .26, .22)  # What dirt leaves of a paint's color. Surface.shader has the same numbers.
MADE = {}
def mat(name, color, rough=0.6, metal=0.0, glow=0.0):
    if name in MADE: raise ValueError(f'Two materials are called {name}')
    old = bpy.data.materials.get(name)
    if old: old.name = name + ' old'
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = node(m, 'BSDF_PRINCIPLED'); MADE[m.name] = dict(name=m.name, a=color, b=color, rough=rough, metal=metal, glow=glow, scale=1, bump=0, stretch=[1, 1, 1], lo=0, hi=1)
    b.inputs['Base Color'].default_value = linear(color); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if glow:
        b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Specular IOR Level'].default_value = 0
        b.inputs['Emission Color'].default_value = linear(color); b.inputs['Emission Strength'].default_value = glow
    return m

def mottle(m, a, b, scale, detail=6, bump=0.0, stretch=(1, 1, 1), lo=0.35, hi=0.65):
    """Two colors mixed by noise, so a big surface isn't one flat color."""
    MADE[m.name].update(a=a, b=b, scale=scale, bump=bump, stretch=list(stretch), lo=lo, hi=hi)
    t = m.node_tree; n = t.nodes; l = t.links; p = node(m, 'BSDF_PRINCIPLED')
    co = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch
    tx = n.new('ShaderNodeTexNoise'); tx.inputs['Scale'].default_value = scale; tx.inputs['Detail'].default_value = detail
    r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = lo; r.color_ramp.elements[1].position = hi
    r.color_ramp.elements[0].color = linear(a); r.color_ramp.elements[1].color = linear(b)
    l.new(co.outputs['Object'], mp.inputs['Vector']); l.new(mp.outputs['Vector'], tx.inputs['Vector']); l.new(tx.outputs[0], r.inputs[0]); l.new(r.outputs[0], p.inputs['Base Color'])
    if bump:
        bn = n.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = bump; l.new(tx.outputs[0], bn.inputs['Height']); l.new(bn.outputs[0], p.inputs['Normal'])
    return m

def worn(m, streak):
    """Darkens a paint by its model's 'Grime' and in streaks running down. streak is how dark the streaks get."""
    MADE[m.name]['streak'] = streak
    t = m.node_tree; n = t.nodes; l = t.links; into = node(m, 'BSDF_PRINCIPLED').inputs['Base Color']; paint = into.links[0].from_socket
    co = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (8, 8, .35); tx = n.new('ShaderNodeTexNoise'); tx.inputs['Scale'].default_value = 1
    l.new(co.outputs['Object'], mp.inputs[0]); l.new(mp.outputs[0], tx.inputs['Vector'])
    run = n.new('ShaderNodeMapRange'); run.inputs['From Min'].default_value = .45; run.inputs['From Max'].default_value = .75; run.inputs['To Max'].default_value = streak; l.new(tx.outputs[0], run.inputs['Value'])
    at = n.new('ShaderNodeVertexColor'); at.layer_name = 'Grime'; add = n.new('ShaderNodeMath'); add.operation = 'MULTIPLY_ADD'; add.use_clamp = True; add.inputs[1].default_value = .6; l.new(at.outputs[0], add.inputs[0]); l.new(run.outputs[0], add.inputs[2])
    mix = n.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; a, b = (i for i in mix.inputs if i.type == 'RGBA'); b.default_value = (*GRIME, 1)
    l.new(add.outputs[0], next(i for i in mix.inputs if i.type == 'VALUE' and i.enabled)); l.new(paint, a); l.new(next(o for o in mix.outputs if o.type == 'RGBA'), into)
    return m

class Build:
    """Collects simple shapes into one object."""
    def __init__(s, scene, name): s.scene, s.name, s.v, s.f, s.m, s.smooth, s.mats, s.sure, s.grime = scene, name, [], [], [], [], [], set(), {}
    def _i(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def face(s, idx, m, smooth=False): s.f.append(idx); s.m.append(s._i(m)); s.smooth.append(smooth)
    def lathe(s, prof, segs, m, at=(0, 0, 0), smooth=True, turn=0.0, cap=True, sure=False, grime=None):
        """prof is (radius, height) from the bottom up. m is a material, or a function of (segment, ring). sure keeps the way it faces: outward going up, inward going down. grime is a function of height."""
        b, first = len(s.v), len(s.f)
        for r, z in prof:
            for k in range(segs):
                a = 2 * math.pi * k / segs + turn; s.v.append((at[0] + r * math.cos(a), at[1] + r * math.sin(a), at[2] + z))
        pick = m if callable(m) else (lambda k, j: m)
        for j in range(len(prof) - 1):
            for k in range(segs):
                q = (k + 1) % segs; s.face((b + j * segs + k, b + j * segs + q, b + (j + 1) * segs + q, b + (j + 1) * segs + k), pick(k, j), smooth)
        if sure: s.sure.update(range(first, len(s.f)))
        if grime: s.grime.update({b + j * segs + k: grime(z) for j, (r, z) in enumerate(prof) for k in range(segs)})
        if cap:
            s.face(tuple(b + k for k in reversed(range(segs))), pick(0, 0)); t = b + (len(prof) - 1) * segs; s.face(tuple(t + k for k in range(segs)), pick(0, len(prof) - 2))
    def ball(s, at, r, m, segs=16, rings=8, squash=1.0, smooth=True, half=False):
        lo = 0 if half else -math.pi / 2
        s.lathe([(max(r * math.cos(lo + (math.pi / 2 - lo) * j / rings), 0.001), r * squash * math.sin(lo + (math.pi / 2 - lo) * j / rings)) for j in range(rings + 1)], segs, m, at, smooth)
    def hull(s, pts, faces, m):
        b = len(s.v); s.v += [tuple(p) for p in pts]
        for f in faces: s.face(tuple(b + i for i in f), m)
    def box(s, at, size, m, turn=0.0):
        """at is the middle of the bottom."""
        c, n = math.cos(turn), math.sin(turn); x, y, z = size[0] / 2, size[1] / 2, size[2]
        pts = [(at[0] + px * c - py * n, at[1] + px * n + py * c, at[2] + pz) for pz in (0, z) for px, py in ((-x, -y), (x, -y), (x, y), (-x, y))]
        s.hull(pts, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m)
    def beam(s, a, b, w, m, sides=4, end=None):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.orthogonal().normalized() if abs(d.z) < 0.99 else Vector((1, 0, 0)); v = d.cross(u); i = len(s.v); e = w if end is None else end
        for p, r in ((a, w), (b, e)):
            for k in range(sides):
                t = 2 * math.pi * (k + 0.5) / sides; s.v.append(tuple(p + (u * math.cos(t) + v * math.sin(t)) * r))
        for k in range(sides): q = (k + 1) % sides; s.face((i + k, i + q, i + sides + q, i + sides + k), m, sides > 6)
        s.face(tuple(i + k for k in reversed(range(sides))), m); s.face(tuple(i + sides + k for k in range(sides)), m)
    def slab(s, outline, thick, m, place):
        """A flat shape in (x, z), given thickness, then put in place by a function."""
        n = len(outline); pts = [place(Vector((x, t, z))) for t in (-thick / 2, thick / 2) for x, z in outline]
        s.hull(pts, [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(k, k + n, (k + 1) % n + n, (k + 1) % n) for k in range(n)], m)
    def done(s, bevel=0.0):
        me = bpy.data.meshes.new(s.name); me.from_pydata(s.v, [], s.f); [me.materials.append(m) for m in s.mats]
        me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', s.smooth); me.update()
        o = bpy.data.objects.new(s.name, me); s.scene.collection.objects.link(o)
        import bmesh; bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.index not in s.sure]); bm.to_mesh(me); bm.free()
        # Unity reads a missing color as white, which would be all dirt.
        if any('streak' in MADE.get(m.name, ()) for m in s.mats):
            c = me.color_attributes.new('Grime', 'FLOAT_COLOR', 'POINT')
            for i, d in enumerate(c.data): g = s.grime.get(i, 0); d.color = (g, g, g, 1)
        if bevel:
            b = o.modifiers.new('Bevel', 'BEVEL'); b.width = bevel; b.segments = 2; b.limit_method = 'ANGLE'
        return o

def around(n, first=math.pi / 4):
    """Placers for n parts round the rocket: local x points away from it."""
    for k in range(n):
        a = first + 2 * math.pi * k / n; yield lambda p, a=a: (p.x * math.cos(a) - p.y * math.sin(a), p.x * math.sin(a) + p.y * math.cos(a), p.z + BASE)

def land(scene, name, size, cells, height, m, smooth=True, at=(0, 0)):
    b = Build(scene, name); w = cells + 1
    for j in range(w):
        for i in range(w):
            x, y = at[0] + (i / cells - 0.5) * size, at[1] + (j / cells - 0.5) * size; b.v.append((x, y, height(x, y)))
    for j in range(cells):
        for i in range(cells):
            q = j * w + i
            if smooth: b.face((q, q + 1, q + w + 1, q + w), m(i, j) if callable(m) else m, True)
            else: b.face((q, q + 1, q + w + 1), m(i, j) if callable(m) else m); b.face((q, q + w + 1, q + w), m(i, j) if callable(m) else m)
    o = b.done()
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()
    return o

def person(b, at, suit, skin):
    x, y, z = at
    for side in (-0.11, 0.11): b.beam((x + side, y, z), (x + side, y, z + 0.85), 0.09, suit, 8)
    b.beam((x, y, z + 0.8), (x, y, z + 1.45), 0.2, suit, 8, 0.24); b.ball((x, y, z + 1.66), 0.15, skin, 12, 8)
    for side in (-1, 1): b.beam((x + side * 0.26, y, z + 1.42), (x + side * 0.34, y, z + 0.85), 0.07, suit, 8)

def truss(b, at, w, z0, z1, step, r, m, top=None):
    """A square lattice tower. top is its width at the top."""
    n = round((z1 - z0) / step); top = w if top is None else top
    def corners(j): h = (w + (top - w) * j / n) / 2; z = z0 + (z1 - z0) * j / n; return [(at[0] + sx * h, at[1] + sy * h, z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for j in range(n):
        a, c = corners(j), corners(j + 1)
        for k in range(4):
            q = (k + 1) % 4; b.beam(a[k], c[k], r, m); b.beam(c[k], c[q], r * 0.7, m); b.beam(*((a[k], c[q]) if j % 2 else (a[q], c[k])), r * 0.55, m)

def stage(name, view, look=(-3.5, 0, 12.2), eye=(20, -46, 4.0), lens=31):
    old = bpy.data.scenes.get(name)
    if old:
        for o in list(old.collection.all_objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.scenes.remove(old)
    s = bpy.data.scenes.new(name); s.render.resolution_x, s.render.resolution_y = 1600, 1000
    try: s.render.engine = 'BLENDER_EEVEE'
    except TypeError as e: print(e)
    e = s.eevee
    for k, v in (('taa_render_samples', 64), ('use_raytracing', True), ('use_shadows', True)):
        if hasattr(e, k): setattr(e, k, v)
    s.view_settings.view_transform = view
    c = bpy.data.objects.new(name + ' camera', bpy.data.cameras.new(name)); c.data.lens = lens; c.data.clip_end = 20000; c.location = eye
    c.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); s.collection.objects.link(c); s.camera = c
    s.world = bpy.data.worlds.new(name); s.world.use_nodes = True
    return s

def sun(s, towards, color, power, size=0.5):
    """towards points from the ground to the sun."""
    d = bpy.data.lights.new(s.name + ' sun', 'SUN'); d.color = linear(color)[:3]; d.energy = power; d.angle = math.radians(size)
    o = bpy.data.objects.new(d.name, d); o.rotation_euler = Vector(towards).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(o); return o

def sky(s, stops, power=1.0):
    """Colors by height, from straight down (0) through the horizon (0.5) to straight up (1)."""
    t = s.world.node_tree; n = t.nodes; l = t.links; bg = next(x for x in n if x.type == 'BACKGROUND')
    co = n.new('ShaderNodeTexCoord'); sp = n.new('ShaderNodeSeparateXYZ'); mr = n.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = -1
    r = n.new('ShaderNodeValToRGB'); e = r.color_ramp.elements
    while len(e) > 1: e.remove(e[-1])
    e[0].position, e[0].color = stops[0][0], linear(stops[0][1])
    for p, c in stops[1:]: x = e.new(p); x.color = linear(c)
    l.new(co.outputs['Generated'], sp.inputs[0]); l.new(sp.outputs['Z'], mr.inputs['Value']); l.new(mr.outputs[0], r.inputs[0]); l.new(r.outputs[0], bg.inputs['Color']); bg.inputs['Strength'].default_value = power

def shoot(s, name):
    s.render.filepath = OUT + name + '.png'; s.render.image_settings.file_format = 'PNG'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', name)

def nose(r, n=14, blunt=2.1):
    """The fairing's outline: straight for 1.1 m, then a 3.5 m nose."""
    return [(r, SHELL), (r, SHELL + 1.1)] + [(max(r * (1 - (j / n) ** blunt), 0.02), SHELL + 1.1 + 3.5 * j / n) for j in range(1, n + 1)]
