"""The cab's outline: a stack of rounded rings from the sill to the roof. Everything on the cab asks this file where the skin is."""
W, RADIUS, REAR = .75, .285, -2.0  # Half the width, how big the wheels are, and where the rear axle is.
# Height, front, back, half width, and how round the front and the back corners are.
KEYS = [(.30, .575, -.560, .700, .10, .03), (.38, .630, -.560, .735, .12, .04), (.55, .660, -.560, .750, .13, .04), (.80, .658, -.560, .750, .14, .04), (1.00, .632, -.560, .748, .15, .04), (1.10, .592, -.558, .742, .15, .04), (1.17, .535, -.556, .735, .14, .045), (1.45, .315, -.550, .698, .12, .05), (1.72, .100, -.540, .655, .11, .06)]
BULGE, TOP = .055, 1.72
LINE = curve([V(k) for k in KEYS], 24)
def level(z):
    """The ring at a height."""
    if z <= LINE[0][0]: return LINE[0]
    for a, b in zip(LINE, LINE[1:]):
        if z <= b[0]: return a.lerp(b, (z - a[0]) / (b[0] - a[0]))
    return LINE[-1]
def ring(q, into=0.):
    """One ring's points, or the same ring made smaller all round."""
    z, front, back, w, rf, rb = q; front -= into; back += into; w -= into; rf, rb = max(rf - into, .02), max(rb - into, .012); pts = []
    def corner(cx, cy, r, a0, a1, n): return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * k / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * k / n))) for k in range(n + 1)]
    across = [-(w - rf) + 2 * (w - rf) * k / 20 for k in range(1, 20)]; side = lambda y: [(back + rb + (front - rf - back - rb) * k / 18, y) for k in range(1, 18)]
    pts += corner(front - rf, -(w - rf), rf, -90, 0, 10) + [(front, y) for y in across] + corner(front - rf, w - rf, rf, 0, 90, 10); far = len(pts)
    pts = [(x - BULGE * (y / w) ** 2 * max(0, (x - (front - rf)) / rf), y) for x, y in pts]
    pts += side(w)[::-1] + corner(back + rb, w - rb, rb, 90, 180, 5) + [(back, (w - rb) * (1 - 2 * k / 12)) for k in range(1, 12)] + corner(back + rb, -(w - rb), rb, 180, 270, 5) + side(-w)
    return [V((x, y, z)) for x, y in pts]
def hull(name, m, into=0., low=.30, dome=.095, crown=.022):
    """The whole cab as one solid, or a smaller one that fits inside it."""
    zs = [low] + [q[0] for q in LINE if q[0] > low + .004]; rings = [ring(level(z), into) for z in zs]; last = LINE[-1]
    for k in range(1, 9): a = math.radians(90 * k / 8); rings.append([p + V((0, 0, (dome - into) * math.sin(a))) for p in ring(last, into + .10 * (1 - math.cos(a)))])
    top = rings[-1]; mid = sum(top, V((0, 0, 0))) / len(top)
    for t in (.85, .6, .3): rings.append([mid + (p - mid) * t + V((0, 0, crown * (1 - t * t))) for p in top])
    n = len(top); v = [p for r in rings for p in r] + [mid + V((0, 0, crown))]; f = [(j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k) for j in range(len(rings) - 1) for k in range(n)]
    e = (len(rings) - 1) * n; f += [(e + k, e + (k + 1) % n, len(v) - 1) for k in range(n)] + [tuple(reversed(range(n)))]; return facing(thing(name, v, f, m, smooth=30))
def side_y(z): return level(z)[3]
def front_x(y, z):
    _, front, _, w, rf, _ = level(z); y = min(abs(y), w - .001); over = max(0, y - (w - rf)); x = front - rf + math.sqrt(max(rf * rf - over * over, 0)); return x - BULGE * (y / w) ** 2 * max(0, (x - (front - rf)) / rf)
def back_x(z): return level(z)[2]
def on_side(x, z, s=1):
    """A place on the cab's side whose y points out. s is 1 on the left."""
    slope = (side_y(z + .02) - side_y(z - .02)) / .04; return frame((x, s * side_y(z), z), (0, s, -slope))
def on_front(y, z):
    dy, dz = (front_x(y + .01, z) - front_x(y - .01, z)) / .02, (front_x(y, z + .02) - front_x(y, z - .02)) / .04; return frame((front_x(y, z), y, z), (1, -dy, -dz))

def cut(o, tools, how='DIFFERENCE'):
    """Cuts tools out of an object, or keeps only what's inside them. One at a time: stacked up, the cab came out empty."""
    for t in tools:
        b = o.modifiers.new('Cut', 'BOOLEAN'); b.object = t; b.operation = how; b.solver = 'EXACT'; b.material_mode = 'TRANSFER'; scene().view_layers[0].update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
        if not len(me.polygons): raise RuntimeError(f'Nothing is left of {o.name} after {t.name}.')
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(28)); return o
def gone(*tools): [bpy.data.objects.remove(t, do_unlink=True) for t in tools]
def spread(points, step=.04):
    """The same closed outline with points close together, to follow a curved skin."""
    out_ = []
    for a, b in zip(points, points[1:] + points[:1]): n = max(1, math.ceil((V(b) - V(a)).length / step)); out_ += [V(a).lerp(V(b), k / n) for k in range(n)]
    return out_
def grown(points, by):
    """An outline moved outward, or inward when by is negative."""
    c = len(points); area = sum(points[k - 1][0] * points[k][1] - points[k][0] * points[k - 1][1] for k in range(c)); out_ = []
    for k in range(c): d = (V(points[(k + 1) % c]) - V(points[k - 1])).normalized(); n = V((d[1], -d[0])) * (1 if area > 0 else -1); out_.append(V(points[k]) + n * by)
    return out_
def tidy(points):
    """An outline without doubled points. Where two round corners meet they share one, and the cuts fail on it."""
    pts = [V(p) for p in points]; return [tuple(p) for k, p in enumerate(pts) if (p - pts[k - 1]).length > .0005]
