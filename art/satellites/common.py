"""What the satellites share: solar cells, antenna tiles, foil, dishes, and wings that fold."""
if 'FOLD' not in globals(): FOLD = 1.

def gridded(name, color, line, steps, rough=.4, metal=0., coat=0., vary=0., dot=0.):
    """A surface ruled into cells, by its UV map in meters. steps is (across, along, line width) for each ruling. vary makes cells differ, dot puts a dot in each."""
    m = paint(name, color, rough, metal, coat=coat, edge=0); t = m.node_tree; n, l = t.nodes, t.links; b = shader(m, 'BSDF_PRINCIPLED')
    def op(kind, a, c=None):
        q = n.new('ShaderNodeMath'); q.operation = kind
        for i, x in enumerate((a, c)):
            if isinstance(x, (int, float)): q.inputs[i].default_value = x
            elif x is not None: l.new(x, q.inputs[i])
        return q.outputs[0]
    at = n.new('ShaderNodeSeparateXYZ'); l.new(n.new('ShaderNodeTexCoord').outputs['UV'], at.inputs[0]); on_line = 0.
    for across, along, width in steps:
        for out, step in ((at.outputs[0], across), (at.outputs[1], along)):
            on_line = op('MAXIMUM', on_line, op('LESS_THAN', op('PINGPONG', out, step / 2), width / 2))
    if dot:
        across, along, _ = steps[0]; dx, dy = (op('SUBTRACT', op('PINGPONG', out, step / 2), step / 2) for out, step in ((at.outputs[0], across), (at.outputs[1], along)))
        on_line = op('MAXIMUM', on_line, op('LESS_THAN', op('ADD', op('MULTIPLY', dx, dx), op('MULTIPLY', dy, dy)), dot * dot))
    def blend(f, a, c):
        q = n.new('ShaderNodeMix'); q.data_type = 'RGBA'; i = [x for x in q.inputs if x.enabled]; l.new(f, i[0])
        for x, v in ((i[1], a), (i[2], c)):
            if isinstance(v, tuple): x.default_value = v
            else: l.new(v, x)
        return next(o for o in q.outputs if o.enabled)
    base = linear(color)
    if vary:
        where = n.new('ShaderNodeCombineXYZ'); l.new(op('FLOOR', op('DIVIDE', at.outputs[0], steps[0][0])), where.inputs[0]); l.new(op('FLOOR', op('DIVIDE', at.outputs[1], steps[0][1])), where.inputs[1])
        r = n.new('ShaderNodeTexWhiteNoise'); r.noise_dimensions = '2D'; l.new(where.outputs[0], r.inputs['Vector']); base = blend(r.outputs['Value'], tuple(c * (1 - vary) for c in base[:3]) + (1,), tuple(c * (1 + vary) for c in base[:3]) + (1,))
    l.new(blend(on_line, base, linear(line)), b.inputs['Base Color']); return m
def crinkled(name, color, rough, size, deep):
    """Foil: flat facets that each catch the light their own way."""
    m = paint(name, color, rough, .82, edge=0); t = m.node_tree; n, l = t.nodes, t.links; b = shader(m, 'BSDF_PRINCIPLED')
    co = n.new('ShaderNodeTexCoord'); wobble = n.new('ShaderNodeTexNoise'); wobble.inputs['Scale'].default_value = size * .35; l.new(co.outputs['Object'], wobble.inputs['Vector'])
    def vec(op, a, c):
        q = n.new('ShaderNodeVectorMath'); q.operation = op
        for i, x in enumerate((a, c)):
            if isinstance(x, tuple): q.inputs[i].default_value = x
            elif x is not None: l.new(x, q.inputs[i])
        return q.outputs[0]
    spot = vec('ADD', co.outputs['Object'], vec('MULTIPLY', wobble.outputs['Color'], (.25, .25, .25))); tilt = None
    for scale, much in ((size, deep), (size * 2.7, deep * .5)):
        v = n.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = scale; l.new(spot, v.inputs['Vector']); one = vec('MULTIPLY', vec('SUBTRACT', v.outputs['Color'], (.5, .5, .5)), (much, much, much)); tilt = vec('ADD', tilt, one) if tilt else one
    l.new(vec('NORMALIZE', vec('ADD', n.new('ShaderNodeNewGeometry').outputs['Normal'], tilt), None), b.inputs['Normal']); return m

cells = gridded('solar cells', '#10245f', '#a3acbb', ((.082, .041, .0016), (.492, .328, .006)), .16, .0, coat=1., vary=.35)
tiles_white = gridded('white antenna', '#d8d9d6', '#8b8e90', ((.031, .031, .0), (.248, .248, .004)), .42, dot=.0065)
tiles_gray = gridded('gray antenna', '#7d8084', '#33363a', ((.024, .024, .0), (.192, .192, .004)), .36, .35, dot=.006)
gold = crinkled('gold foil', '#e2a848', .31, 24., .50); silver = crinkled('silver foil', '#cfd1d4', .31, 22., .44); tape = paint('foil tape', '#c08a3e', .42, .6, edge=0)
hull = paint('dark hull', '#2a2d32', .46, .2, grain=.1, wear=.3); alu = paint('aluminum', '#b9bdc2', .40, .65, edge=.002); white = paint('white paint', '#e4e3de', .45, edge=.002, wear=.25)
gray = paint('gray paint', '#6f7378', .5, edge=.002, wear=.3); black = paint('black', '#101113', .55, edge=0); wire = paint('wire', '#17181a', .6, edge=0); red = paint('red', '#c8401f', .42, edge=0)
bell = paint('nozzle', '#5a524c', .34, 1., edge=0); lens = paint('lens', '#170f33', .03, .0, coat=1., edge=0); back = paint('wing back', '#8b8e91', .55, edge=0)

UP = Matrix.Identity(4); T = Matrix.Translation
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
def sheet(name, w, d, m, place=UP):
    """A flat piece facing z, with its UV map in meters."""
    return thing(name, [(-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0)], [(0, 1, 2, 3)], m, place=place, smooth=0, uv=[(0, 0), (w, 0), (w, d), (0, d)])
def heads(spots, place, r=.006, m=None):
    """Bolt heads on a surface facing z, in one mesh."""
    v, f = [], []
    for x, y in spots:
        at = len(v)
        for e, h in ((r, 0), (r, r * .45), (r * .7, r * .7)): v += [(x + e * math.cos(math.pi * k / 4), y + e * math.sin(math.pi * k / 4), h) for k in range(8)]
        f += [(at + j * 8 + k, at + j * 8 + (k + 1) % 8, at + (j + 1) * 8 + (k + 1) % 8, at + (j + 1) * 8 + k) for j in range(2) for k in range(8)] + [tuple(range(at + 16, at + 24))]
    return thing('Bolts', v, f, m or alu, place=place)
def edge_spots(w, d, step):
    nx, ny = max(1, round(w / step)), max(1, round(d / step)); return [(-w / 2 + w * i / nx, s * d / 2) for i in range(nx + 1) for s in (-1, 1)] + [(s * w / 2, -d / 2 + d * j / ny) for j in range(1, ny) for s in (-1, 1)]
def tile(w, d, h, m, place, rim=None):
    """An antenna panel: a frame with the ruled face let into it."""
    block('Tile', (w, d, h), rim or alu, place=place, r=.004, at=(0, 0, h / 2)); sheet('Tile face', w - .024, d - .024, m, place @ T((0, 0, h + .0012)))
def unit(w, d, h, m, place, bolts=True):
    """An equipment box on a surface facing z."""
    block('Unit', (w, d, h), m, place=place, r=min(w, d, h) * .10, at=(0, 0, h / 2))
    if bolts: block('Unit foot', (w + .03, d + .03, .006), alu, place=place, r=.002, at=(0, 0, .003)); heads([(i * (w / 2 + .008), j * (d / 2 + .008)) for i in (-1, 1) for j in (-1, 1)], place @ T((0, 0, .006)), .005)
def cable(pts, r=.006, m=None, place=UP): sweep('Cable', curve(pts, 8), circle(r, 8), m or wire, up=(.13, .21, .97), place=place)

def dish(r, deep, place, ribs=12, struts=4, m=None):
    """A dish facing z, its middle at the origin: a thin bowl, ribs behind, and a small mirror held over it."""
    m = m or white; bowl = [(max(r * k / 20, .0005), r * deep * (k / 20) ** 2) for k in range(21)]; thick = max(.006, r * .016)
    lathe('Dish', bowl + [(r + thick, r * deep + thick * .4), (r + thick, r * deep - thick * .8)] + [(max(q - thick * .2, .0005), z - thick) for q, z in reversed(bowl)], m, 96, place=place); lathe('Dish hub', [(r * .20, -r * .16), (r * .24, -r * .13), (r * .24, r * deep * .05)], alu, 40, place=place)
    for k in range(ribs):
        q = place @ turned('Z', 360 * k / ribs); line = [(r * e, r * deep * e * e - thick) for e in (.18, .34, .50, .66, .82, .96)]; prism('Dish rib', line + [(x, z - r * .085 * (1.06 - x / r)) for x, z in reversed(line)], -thick * .35, thick * .35, m, place=q)
    focus = r * .74
    for k in range(struts): a = 2 * math.pi * (k + .5) / struts; rod('Dish strut', (r * .93 * math.cos(a), r * .93 * math.sin(a), r * deep * .87), (r * .10 * math.cos(a), r * .10 * math.sin(a), focus), max(.0035, r * .012), alu, 10, place=place)
    lathe('Small mirror', [(.0005, focus - r * .02), (r * .10, focus), (r * .135, focus + r * .012), (r * .135, focus + r * .035), (r * .06, focus + r * .07), (.0005, focus + r * .07)], m, 40, place=place); lathe('Feed horn', [(r * .05, 0), (r * .05, r * .16), (r * .085, r * .27), (r * .075, r * .27), (r * .03, r * .17), (.0005, r * .17)], alu, 32, place=place)
def pointed(place, r, tilt, spin, tall):
    """A dish on a two-axis mount."""
    base = place @ turned('Z', spin); lathe('Turntable', [(r * .42, 0), (r * .42, tall * .25), (r * .34, tall * .32), (.0005, tall * .32)], gray, 40, place=place)
    for k in (-1, 1): prism('Fork', rounded([(-r * .16, tall * .28), (r * .16, tall * .28), (r * .09, tall), (-r * .09, tall)], r * .05, 5), k * r * .27 - .006, k * r * .27 + .006, alu, place=base)
    axle = base @ T((0, 0, tall * .92)); rod('Axle', (0, -r * .33, 0), (0, r * .33, 0), r * .055, black, 20, place=axle); dish(r, .27, axle @ turned('Y', tilt) @ T((0, 0, r * .15)), 10, 3)
def laser(place, r, tilt, spin):
    """A laser link: a drum with a window, on a fork that turns."""
    base = place @ turned('Z', spin); lathe('Laser base', [(r * 1.05, 0), (r * 1.05, r * .28), (r * .9, r * .36), (.0005, r * .36)], white, 48, place=place)
    for k in (-1, 1): prism('Laser fork', rounded([(-r * .5, r * .3), (r * .5, r * .3), (r * .32, r * 1.55), (-r * .32, r * 1.55)], r * .2, 6), k * r * .92 - r * .09, k * r * .92 + r * .09, white, place=base)
    q = base @ T((0, 0, r * 1.22)) @ turned('Y', tilt); lathe('Laser drum', [(.0005, -r * .8), (r * .62, -r * .8), (r * .78, -r * .62), (r * .78, r * .55), (r * .70, r * .68), (r * .60, r * .68), (r * .58, r * .50)], black, 56, place=q); lathe('Laser window', [(r * .59, r * .52), (r * .3, r * .56), (.0005, r * .58)], lens, 48, place=q)
def tracker(place, r):
    """A star tracker: a flared shade on a box."""
    block('Tracker box', (r * 2.2, r * 2.2, r * 1.3), gray, place=place, r=r * .12, at=(0, 0, r * .65)); lathe('Tracker shade', [(r * .72, r * 1.3), (r * .78, r * 1.6), (r * 1.15, r * 3.3), (r * 1.08, r * 3.3), (r * .66, r * 1.6), (.0005, r * 1.5)], [white], 40, place=place); lathe('Tracker eye', [(r * .66, r * 1.62), (.0005, r * 1.68)], lens, 32, place=place)
def nozzle(place, r):
    """A thruster firing along z."""
    lathe('Nozzle', [(r * .5, -r * .8), (r * .34, 0), (r * .62, r * .7), (r, r * 2.), (r * .93, r * 2.), (r * .55, r * .7), (r * .25, r * .1), (.0005, r * .1)], bell, 32, place=place)
def ion_drive(place, r):
    """An electric engine: a ring-shaped slot in a dark disc."""
    lathe('Drive', [(r * 1.15, 0), (r * 1.15, r * .5), (r, r * .62), (r * .86, r * .62), (r * .82, r * .22), (r * .55, r * .22), (r * .50, r * .56), (r * .16, r * .56), (r * .12, r * .40), (.0005, r * .40)], [gray], 56, place=place); lathe('Drive slot', [(r * .82, r * .24), (r * .55, r * .24)], paint('drive slot', '#c9793c', .5, edge=0), 48, place=place); rod('Cathode', (r * 1.25, 0, 0), (r * 1.25, 0, r * .75), r * .13, alu, 14, place=place)

def folded(lengths, start, pitch, fold=None):
    """Where each panel of a wing starts and which way it points. The wing leaves along x. start is how far the whole wing swings while it opens, in degrees: -90 keeps the pack flat under a body, 0 keeps it flat against a wall."""
    fold = FOLD if fold is None else fold; shut = 1 - fold; way = math.radians(start * shut); x = z = 0.; out_ = []
    for k, L in enumerate(lengths):
        a = way + math.radians(90 * shut) * (1 if k % 2 else -1) * (1 if start else -1); out_.append((x, z, a)); x += L * math.cos(a) + pitch * shut * math.cos(way); z += L * math.sin(a) + pitch * shut * math.sin(way)
    return out_
def panel(L, W, place, thick=.014):
    """One wing panel: x is along the wing, y across it, z is the side with the cells."""
    block('Panel', (L - .010, W, thick * .6), back, place=place, at=(L / 2, 0, 0)); sheet('Cells', L - .040, W - .044, cells, place @ T((L / 2, 0, thick * .3 + .0010)))
    for k in (-1, 1): block('Panel edge', (L - .006, .016, thick), alu, place=place, at=(L / 2, k * (W / 2 - .008), 0))
    for x in (.010, L - .010): block('Panel end', (.012, W, thick * .85), alu, place=place, at=(x, 0, 0))
    for k in (-.36, .0, .36): rod('Hinge', (0, k * W - .035, 0), (0, k * W + .035, 0), thick * .62, alu, 12, place=place); block('Harness', (L - .03, .022, .002), tape, place=place, at=(L / 2, k * W * .8, -thick * .3 - .001))
def library(name):
    """Starts a piece that only shows through copies of it."""
    global INTO
    name = KIND + name; c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    INTO = c; return c
def copy(of, place):
    o = bpy.data.objects.new(of.name + ' copy', None); o.instance_type = 'COLLECTION'; o.instance_collection = of; o.empty_display_size = .1; INTO.objects.link(o); o.matrix_world = place; return o
