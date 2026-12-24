"""Paint and panels that follow a curved skin. on(turn, z) gives a place on the skin whose y points out; the capsule's own is out()."""
import bmesh, glob
font = bpy.data.fonts.load(sorted(glob.glob(ROOT + 'game/Assets/Menus/Fonts/Jost*.ttf'))[0], check_existing=True)
def patch(name, a0, a1, z0, z1, m, lift=.002, on=None, sides=False, step=.06):
    """A piece that follows the skin between two angles and two heights."""
    on = on or out
    nx, nz = max(1, math.ceil((a1 - a0) / 2.5)), max(1, math.ceil((z1 - z0) / step)); up = [on(a0 + (a1 - a0) * i / nx, z0 + (z1 - z0) * j / nz) for j in range(nz + 1) for i in range(nx + 1)]; w = nx + 1
    v = [q @ V((0, lift, 0)) for q in up]; f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(nz) for i in range(nx)]
    if sides:
        rim = [i for i in range(w)] + [j * w + nx for j in range(1, nz + 1)] + [nz * w + i for i in range(nx - 1, -1, -1)] + [j * w for j in range(nz - 1, 0, -1)]; at = len(v); v += [up[k] @ V((0, -.01, 0)) for k in rim]; c = len(rim); f += [(rim[k], at + k, at + (k + 1) % c, rim[(k + 1) % c]) for k in range(c)]
    return thing(name, v, f, m)
def words(text, turn, z, size, m, on=None, spread=1., cut=None):
    """Paints words on the skin. Letters wide enough to bend need cut, the width in meters to slice them into."""
    on = on or out
    c = bpy.data.curves.new('Words', 'FONT'); c.body = text; c.font = font; c.size = size; c.space_character = spread; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.resolution_u = 6; o = bpy.data.objects.new('Words', c); scene().collection.objects.link(o); scene().view_layers[0].update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o, do_unlink=True); r = math.hypot(*on(turn, z).translation.xy)
    if cut:
        b = bmesh.new(); b.from_mesh(me); wide = max(abs(v.co.x) for v in b.verts)
        for k in range(-int(wide / cut), int(wide / cut) + 1): bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(k * cut, 0, 0), plane_no=(1, 0, 0))
        b.to_mesh(me); b.free()
    for v in me.vertices: v.co = on(turn + math.degrees(v.co.x / r), z + v.co.y) @ V((0, .0020, 0))
    me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new('Words', me); o.visible_shadow = False; INTO.objects.link(o); return o
def trace(pts, name, prof, m, on=None, lift=0., closed=False):
    """Pulls an outline along (angle, height) points on the skin."""
    on = on or out
    f = [on(*p) for p in pts]; return sweep(name, [q @ V((0, lift, 0)) for q in f], prof, m, up=[q.col[1].xyz for q in f], closed=closed)
GROOVE = [(-.004, -.001), (.004, -.001), (.004, .0012), (-.004, .0012)]
def flag(turn, z, tall, on=None):
    """Thirteen stripes and fifty stars."""
    on = on or out; r0 = math.hypot(*on(turn, z).translation.xy)
    wide = tall * 1.9; deg = lambda x: turn + math.degrees(x / r0); base = z - tall / 2
    for k in range(13): patch('Stripe', deg(-wide / 2), deg(wide / 2), base + tall * k / 13, base + tall * (k + 1) / 13, flag_red if k % 2 == 0 else flag_white, .0022, on)
    patch('Canton', deg(-wide / 2), deg(-wide / 2 + wide * .4), base + tall * 6 / 13, base + tall, flag_blue, .0030, on); v, f = [], []
    for row in range(9):
        for k in range(6 - row % 2):
            x = -wide / 2 + wide * .4 * (2 * k + 1 + row % 2) / 12; y = base + tall * (1 - 7 / 13 * (row + 1) / 10); at = len(v); r = tall * .0308
            for i in range(10): e = r if i % 2 == 0 else r * .4; a = math.radians(90 + 36 * i); v.append(on(deg(x + e * math.cos(a)), y + e * math.sin(a)) @ V((0, .0042, 0)))
            f.append(tuple(range(at, at + 10)))
    thing('Stars', v, f, flag_white, smooth=0).visible_shadow = False
flag_red, flag_white, flag_blue = paint('flag red', '#a8203a', .5, edge=0), paint('flag white', '#f2f1ec', .5, edge=0), paint('flag blue', '#22305c', .5, edge=0)
