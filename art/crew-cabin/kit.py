"""Shapes and materials, for the crew cabin and the satellites. Set SCENE and KIND first to build in another scene. In the cabin up is z, the nose is up, and the crew's feet point to -y."""
import bpy, math
from mathutils import Vector, Matrix

if 'SCENE' not in globals(): SCENE, KIND = 'Crew cabin', 'Cabin '  # KIND goes in front of every material's and collection's name.
V = Vector

def linear(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c) + (1,)

def shader(m, kind): return next(n for n in m.node_tree.nodes if n.type == kind)

def paint(name, color, rough=.5, metal=0., glow=0., edge=.004, grain=0., grain_size=400., coat=0., mottle=None, wear=0.):
    """edge rounds the corners in the light, in meters. grain is how deep the surface's texture looks. mottle is a second color. wear is how dark corners and smudges get."""
    name = KIND + name; m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True
    t = m.node_tree; t.nodes.clear(); n, l = t.nodes, t.links
    out = n.new('ShaderNodeOutputMaterial'); b = n.new('ShaderNodeBsdfPrincipled'); l.new(b.outputs[0], out.inputs[0])
    b.inputs['Base Color'].default_value = linear(color); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = .08
    m.diffuse_color = linear(color); m.roughness = rough; m.metallic = metal
    if glow:
        b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Emission Color'].default_value = linear(color); b.inputs['Emission Strength'].default_value = glow
        return m
    normal = None
    if edge: bv = n.new('ShaderNodeBevel'); bv.samples = 4; bv.inputs['Radius'].default_value = edge; normal = bv.outputs[0]
    if grain or mottle:
        co = n.new('ShaderNodeTexCoord'); tx = n.new('ShaderNodeTexNoise'); tx.inputs['Scale'].default_value = grain_size; tx.inputs['Detail'].default_value = 3; l.new(co.outputs['Object'], tx.inputs['Vector'])
    if grain:
        bp = n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = grain; bp.inputs['Distance'].default_value = .001; l.new(tx.outputs[0], bp.inputs['Height'])
        if normal: l.new(normal, bp.inputs['Normal'])
        normal = bp.outputs[0]
    if mottle:
        r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .4; r.color_ramp.elements[1].position = .6; r.color_ramp.elements[0].color = linear(color); r.color_ramp.elements[1].color = linear(mottle); l.new(tx.outputs[0], r.inputs[0]); l.new(r.outputs[0], b.inputs['Base Color'])
    if wear:
        co = n.new('ShaderNodeTexCoord'); sm = n.new('ShaderNodeTexNoise'); sm.inputs['Scale'].default_value = 3.5; sm.inputs['Detail'].default_value = 6; l.new(co.outputs['Object'], sm.inputs['Vector'])
        ao = n.new('ShaderNodeAmbientOcclusion'); ao.samples = 6; ao.inputs['Distance'].default_value = .07
        dirt = n.new('ShaderNodeMapRange'); dirt.inputs['From Min'].default_value = .35; dirt.inputs['From Max'].default_value = .95; dirt.inputs['To Min'].default_value = 1 - wear; dirt.inputs['To Max'].default_value = 1; l.new(ao.outputs['AO'], dirt.inputs['Value'])
        smudge = n.new('ShaderNodeMapRange'); smudge.inputs['From Min'].default_value = .35; smudge.inputs['From Max'].default_value = .7; smudge.inputs['To Min'].default_value = 1 - wear * .22; smudge.inputs['To Max'].default_value = 1; l.new(sm.outputs[0], smudge.inputs['Value'])
        both = n.new('ShaderNodeMath'); both.operation = 'MULTIPLY'; l.new(dirt.outputs[0], both.inputs[0]); l.new(smudge.outputs[0], both.inputs[1])
        tint = n.new('ShaderNodeMix'); tint.data_type = 'RGBA'; i = [x for x in tint.inputs if x.enabled]; l.new(both.outputs[0], i[0]); c = linear(color); i[1].default_value = (c[0] * .30, c[1] * .27, c[2] * .23, 1); i[2].default_value = c; l.new(next(o for o in tint.outputs if o.enabled), b.inputs['Base Color'])
        shine = n.new('ShaderNodeMapRange'); shine.inputs['From Min'].default_value = .3; shine.inputs['From Max'].default_value = .7; shine.inputs['To Min'].default_value = rough - .10; shine.inputs['To Max'].default_value = rough + .14; l.new(sm.outputs[0], shine.inputs['Value']); l.new(shine.outputs[0], b.inputs['Roughness'])
    if normal: l.new(normal, b.inputs['Normal'])
    return m

def carbon(name):
    """Woven carbon fiber under a clear coat. It follows the UV map, one unit for 1 cm."""
    m = paint(name, '#16181b', .32, .0, coat=1., edge=0); t = m.node_tree; n, l = t.nodes, t.links; b = shader(m, 'BSDF_PRINCIPLED')
    uv = n.new('ShaderNodeTexCoord'); c = n.new('ShaderNodeTexChecker'); c.inputs['Scale'].default_value = 2.6; c.inputs['Color1'].default_value = linear('#0c0d0f'); c.inputs['Color2'].default_value = linear('#5a6068')
    l.new(uv.outputs['UV'], c.inputs['Vector']); l.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Metallic'].default_value = .35
    return m

def scene():
    s = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE); s.unit_settings.system = 'METRIC'
    return s

bpy.context.window_manager.windows[0].scene = scene()  # The cuts are worked out in the scene that's on screen.

INTO = None
def piece(name):
    """Starts a piece over: what it held before is removed."""
    global INTO
    name = KIND + name; c = bpy.data.collections.get(name)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    else: c = bpy.data.collections.new(name); scene().collection.children.link(c)
    INTO = c; return c

def thing(name, verts, faces, mats, of=None, smooth=40, sub=0, place=None, uv=None):
    """smooth is the largest angle between two faces that still looks round, in degrees. of is each face's material."""
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces)
    for m in (mats if isinstance(mats, (list, tuple)) else [mats]): me.materials.append(m)
    if of: me.polygons.foreach_set('material_index', of)
    if uv:
        u = me.uv_layers.new(name='UV')
        for loop in me.loops: u.data[loop.index].uv = uv[loop.vertex_index]
    me.validate(); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(smooth))
    o = bpy.data.objects.new(name, me); INTO.objects.link(o)
    if place is not None: o.matrix_world = place
    if sub: s = o.modifiers.new('Round', 'SUBSURF'); s.levels = s.render_levels = sub
    return o

def facing(o):
    import bmesh; b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); return o

def lathe(name, prof, m, segs=96, place=None, closed=False, caps=False, smooth=40, solid=True):
    """prof is (radius, height)."""
    n = len(prof); v = [(r * math.cos(2 * math.pi * k / segs), r * math.sin(2 * math.pi * k / segs), z) for r, z in prof for k in range(segs)]
    f = [(j * segs + k, j * segs + (k + 1) % segs, (j + 1) % n * segs + (k + 1) % segs, (j + 1) % n * segs + k) for j in range(n if closed else n - 1) for k in range(segs)]
    if caps: f += [tuple(reversed(range(segs))), tuple((n - 1) * segs + k for k in range(segs))]
    o = thing(name, v, f, m, place=place, smooth=0); facing(o); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(smooth)); return o

def prism(name, outline, y0, y1, m, place=None, slant=0., smooth=40):
    """An outline in (x, z), pushed along y. slant moves the far end forward for every meter up."""
    n = len(outline); v = [(x, y0, z) for x, z in outline] + [(x, y1 - slant * z, z) for x, z in outline]
    o = thing(name, v, [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(k, (k + 1) % n, (k + 1) % n + n, k + n) for k in range(n)], m, place=place, smooth=0); facing(o)
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(smooth)); return o

def block(name, size, m, place=None, r=.0, at=(0, 0, 0)):
    """A box around at, with its corners rounded by r."""
    x, y, z = (q / 2 for q in size); a = V(at); v = [a + V((i * x, j * y, k * z)) for k in (-1, 1) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    o = thing(name, v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, place=place, smooth=0)
    if r:
        b = o.modifiers.new('Round', 'BEVEL'); b.width = r; b.segments = 4; b.limit_method = 'NONE'
        o.data.polygons.foreach_set('use_smooth', [True] * 6); w = o.modifiers.new('Flat', 'WEIGHTED_NORMAL'); w.keep_sharp = False
    return o

def rounded(pts, r, n=8, closed=True):
    """Rounds the corners of a path or an outline. r is one radius, or one for each point."""
    pts = [V(p) for p in pts]; out = []; c = len(pts)
    for i, p in enumerate(pts):
        q = r[i] if isinstance(r, (list, tuple)) else r
        if (not closed and i in (0, c - 1)) or not q: out.append(p); continue
        a, b = pts[i - 1] - p, pts[(i + 1) % c] - p; a0, b0 = p + a.normalized() * min(q, a.length * .5), p + b.normalized() * min(q, b.length * .5)
        for k in range(n + 1): t = k / n; out.append(a0 * (1 - t) ** 2 + p * 2 * t * (1 - t) + b0 * t * t)
    return out

def curve(pts, n=10, closed=False):
    """A smooth line through points."""
    pts = [V(p) for p in pts]; c = len(pts); out = []
    get = (lambda i: pts[i % c]) if closed else (lambda i: pts[max(0, min(c - 1, i))])
    for i in range(c if closed else c - 1):
        a, b, d, e = get(i - 1), get(i), get(i + 1), get(i + 2)
        if not closed and i == 0: a = b * 2 - d
        if not closed and i == c - 2: e = d * 2 - b
        for k in range(n): t = k / n; out.append((b * 2 + (d - a) * t + (a * 2 - b * 5 + d * 4 - e) * t * t + (b * 3 - a - d * 3 + e) * t ** 3) * .5)
    if not closed: out.append(pts[-1])
    return out

def round_rect(w, h, r, n=5): return [tuple(p) for p in rounded([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], r, n)]
def circle(r, n=16): return [(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)) for k in range(n)]

def sweep(name, path, prof, m, up=(0, 0, 1), closed=False, place=None, smooth=40):
    """Pulls an outline of (side, up) along a path. up is one direction, or one for each point."""
    path = [V(p) for p in path]; c, n = len(path), len(prof); v, uv = [], []; run = 0.
    round_at = [0.]
    for k in range(1, n): round_at.append(round_at[-1] + math.dist(prof[k], prof[k - 1]))
    for i, p in enumerate(path):
        t = (path[(i + 1) % c] - path[i - 1]) if closed or 0 < i < c - 1 else (path[1] - path[0] if i == 0 else path[-1] - path[-2]); t.normalize()
        u = V(up[i] if isinstance(up, list) else up); side = t.cross(u).normalized(); u = side.cross(t).normalized(); run += (p - path[i - 1]).length if i else 0
        for k, (a, b) in enumerate(prof): v.append(p + side * a + u * b); uv.append((run * 100, round_at[k] * 100))
    f = [(i * n + k, i * n + (k + 1) % n, (i + 1) % c * n + (k + 1) % n, (i + 1) % c * n + k) for i in range(c if closed else c - 1) for k in range(n)]
    if not closed: f += [tuple(reversed(range(n))), tuple((c - 1) * n + k for k in range(n))]
    o = thing(name, v, f, m, place=place, smooth=0, uv=uv); facing(o); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.set_sharp_from_angle(angle=math.radians(smooth)); return o

def rod(name, a, b, r, m, segs=20, place=None):
    a, b = V(a), V(b); d = b - a; return sweep(name, [a, b], circle(r, segs), m, up=d.orthogonal(), place=place)

def frame(at, out, up=(0, 0, 1)):
    """A place whose y points along out, for things that stand on a wall."""
    y = V(out).normalized(); x = y.cross(V(up)).normalized(); z = x.cross(y); m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = V(at); return m

def carve(o, tools):
    """Cuts shapes out of an object. The cut takes the tool's material."""
    for t in tools: b = o.modifiers.new('Cut', 'BOOLEAN'); b.object = t; b.operation = 'DIFFERENCE'; b.solver = 'EXACT'; b.material_mode = 'TRANSFER'
    scene().view_layers[0].update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
    for t in tools: bpy.data.objects.remove(t, do_unlink=True)
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(35)); return o
