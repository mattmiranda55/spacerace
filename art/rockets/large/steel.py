"""Bare steel built up from rings, and what gets fixed to it."""
HOOP = 1.83  # How tall each ring of steel is.
def steel(name, color, rough=.30, dots=True):
    """Stainless steel, by its UV map in meters. Each plate has its own shade, with a weld round every ring and rows of spot welds up it."""
    m = paint(name, color, rough, .86, edge=0); t = m.node_tree; n, l = t.nodes, t.links; b = shader(m, 'BSDF_PRINCIPLED')
    def op(kind, a, c=None, d=None):
        q = n.new('ShaderNodeMath'); q.operation = kind
        for i, x in enumerate((a, c, d)):
            if isinstance(x, (int, float)): q.inputs[i].default_value = x
            elif x is not None: l.new(x, q.inputs[i])
        return q.outputs[0]
    uv = n.new('ShaderNodeTexCoord').outputs['UV']; at = n.new('ShaderNodeSeparateXYZ'); l.new(uv, at.inputs[0]); u, v = at.outputs[0], at.outputs[1]
    ring_ = op('FLOOR', op('DIVIDE', v, HOOP)); plate = op('FLOOR', op('DIVIDE', op('ADD', u, op('MULTIPLY', ring_, 2.9)), 7.07)); where = n.new('ShaderNodeCombineXYZ'); l.new(ring_, where.inputs[0]); l.new(plate, where.inputs[1])
    own = n.new('ShaderNodeTexWhiteNoise'); own.noise_dimensions = '2D'; l.new(where.outputs[0], own.inputs['Vector'])
    brushed = n.new('ShaderNodeTexNoise'); stretch = n.new('ShaderNodeMapping'); stretch.inputs['Scale'].default_value = (5., .16, 1.); l.new(uv, stretch.inputs['Vector']); l.new(stretch.outputs[0], brushed.inputs['Vector']); brushed.inputs['Scale'].default_value = 1.; brushed.inputs['Detail'].default_value = 5
    shade = op('ADD', op('MULTIPLY', own.outputs['Value'], .16), op('MULTIPLY', brushed.outputs[0], .34)); shade = op('ADD', shade, .72)
    marks = op('LESS_THAN', op('PINGPONG', v, HOOP / 2), .012)
    if dots: marks = op('MAXIMUM', marks, op('MULTIPLY', op('LESS_THAN', op('PINGPONG', u, .235), .011), op('LESS_THAN', op('PINGPONG', v, .075), .020)))
    shade = op('MULTIPLY', shade, op('SUBTRACT', 1., op('MULTIPLY', marks, .42))); tint = n.new('ShaderNodeMix'); tint.data_type = 'RGBA'; tint.blend_type = 'MULTIPLY'; i = [x for x in tint.inputs if x.enabled]; i[0].default_value = 1.; i[1].default_value = linear(color); grey = n.new('ShaderNodeCombineColor')
    for k in range(3): l.new(shade, grey.inputs[k])
    l.new(grey.outputs[0], i[2]); l.new(next(o for o in tint.outputs if o.enabled), b.inputs['Base Color']); l.new(op('ADD', op('MULTIPLY', brushed.outputs[0], .22), rough - .10), b.inputs['Roughness'])
    dent = n.new('ShaderNodeTexNoise'); soft = n.new('ShaderNodeMapping'); soft.inputs['Scale'].default_value = (.55, .75, 1.); l.new(uv, soft.inputs['Vector']); l.new(soft.outputs[0], dent.inputs['Vector']); dent.inputs['Scale'].default_value = 1.; bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .35; bump.inputs['Distance'].default_value = .035; l.new(dent.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    return m
bare = steel('bare steel', '#c3c6c9'); plain_steel = steel('plain steel', '#b7babd', .34, False); dark_steel = paint('dark steel', '#55585c', .45, .7, edge=.01, wear=.3); bay_wall = steel('bay wall', '#9a9da0', .42)

def plates(name, prof, m, a0=-180., a1=180., gap=None):
    """A turned skin with a UV map in meters. gap leaves out a stretch, or a list of them: two angles and two heights that fall on the skin's own lines, which are 1.875 degrees apart."""
    na = round((a1 - a0) / 1.875); w = na + 1; v, uv, run, last = [], [], 0., None
    for r, z in prof:
        run += math.dist((r, z), last) if last else 0; last = (r, z)
        for i in range(w): a = math.radians(a0 + 1.875 * i); v.append((r * math.cos(a), r * math.sin(a), z)); uv.append((math.radians(a0 + 1.875 * i) * R, run))
    gaps = gap if isinstance(gap, list) else [gap] if gap else []
    f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(len(prof) - 1) for i in range(na) if not any(g[0] <= a0 + 1.875 * (i + .5) <= g[1] and g[2] <= (prof[j][1] + prof[j + 1][1]) / 2 <= g[3] for g in gaps)]
    return thing(name, v, f, m, uv=uv)
def ribs(name, count, z0, z1, w, h, m, r=None, a0=0., a1=360.):
    """Upright stiffeners round a wall, in one mesh."""
    r = r or R; v, f = [], []
    for k in range(count):
        a = math.radians(a0 + (a1 - a0) * k / count); at = len(v); out_, side_ = V((math.cos(a), math.sin(a), 0)), V((-math.sin(a), math.cos(a), 0))
        for z in (z0, z1): v += [out_ * (r + y) + side_ * x + V((0, 0, z)) for x, y in ((-w / 2, -.01), (-w * .34, h), (w * .34, h), (w / 2, -.01))]
        f += [(at + j, at + j + 1, at + j + 5, at + j + 4) for j in range(3)] + [(at, at + 1, at + 2, at + 3), (at + 4, at + 5, at + 6, at + 7)]
    return facing(thing(name, v, f, m, smooth=0))
def port(turn, z, r, on=body, m=None):
    """A round opening with a plate and rivets round it."""
    q = on(turn, z) @ LAID; lathe('Port plate', [(r * 1.75, -.02), (r * 1.75, .010), (r * 1.05, .016), (r, .030), (r * .92, .030), (r * .90, .004), (.0005, .004)], [m or plain_steel], 48, place=q); lathe('Port hole', [(r * .90, .006), (.0005, .006)], dark_seam, 40, place=q); studs([on(turn, z) @ T((r * 1.5 * math.cos(math.pi * k / 10), .010, r * 1.5 * math.sin(math.pi * k / 10))) for k in range(20)], .016)
