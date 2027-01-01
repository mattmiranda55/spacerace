"""Turns finished Blender models into ones the game can draw: far fewer faces, a few shared paints, and the light of their lamps baked into a picture.
crew-tower/export.py and crew-cabin/export.py use it. A piece is (a list of (object, where it stands), the spot it turns round, 1 for the one that's seen from far away)."""
import json, os
from mathutils.bvhtree import BVHTree
ART = ROOT + 'game/Assets/Art/'; WAYS = {}
TURN = Matrix.Rotation(math.pi, 4, 'Z')  # In Unity, X is then Blender's x, Y its z, and Z its y.

def alone(path, **given):
    """Runs another model's script in a namespace of its own, so its short names don't replace the ones here. Its collections and paints stay."""
    window = bpy.context.window_manager.windows[0]; before = window.scene; g = {'ROOT': ROOT, **given}; exec(compile(open(ROOT + path).read(), path, 'exec'), g); window.scene = before; return g
def named(o): return o.name.split('.')[0]
def things(name, at=None):
    """Everything in a collection, also what's in the libraries it shows."""
    at = at or Matrix(); found = []
    for o in bpy.data.collections[name].objects:
        if o.instance_collection: found += things(o.instance_collection.name, at @ o.matrix_world @ Matrix.Translation(-o.instance_collection.instance_offset))
        elif o.type == 'MESH' and len(o.data.polygons): found.append((o, at @ o.matrix_world))
    return found
def pick(found, *names): return [q for q in found if named(q[0]) in names]
def drop(found, *names): return [q for q in found if named(q[0]) not in names]

def hexed(c): return '#' + ''.join('%02x' % round(255 * (v * 12.92 if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055)) for v in c[:3])
class Paints:
    """What each of Blender's paints is in the game. The look is the first one's, unless it's changed here."""
    def __init__(self, kind, groups):
        """groups: name in the game: (changes, names in Blender)"""
        self.kind, self.look, self.of = kind, {}, {}
        for new, (changes, *olds) in groups.items():
            full = f'{kind} {new}'; m = bpy.data.materials[olds[0]]; e = shader(m, 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value if m.use_nodes else 0; color = hexed(m.diffuse_color)
            self.look[full] = {**dict(name=full, a=color, b=color, rough=round(m.roughness, 3), metal=round(m.metallic, 3), glow=0, scale=1.4, bump=0, streak=0, stretch=[1, 1, 1], lo=.35, hi=.65, shaded=1), **changes}
            for old in olds: self.of[old] = full
            self.look[full]['bakes'] = e if changes.get('glow') else 0
    def material(self, name, lit=False):
        """A plain copy of the paint to bake with. A lit one shows its lamps' light in the game."""
        look, full = self.look[name], name + (' lit' if lit else ''); m = bpy.data.materials.get(full)
        if m: return m
        # Bare metal takes no light of its own in a bake, so it's painted for that.
        m = paint('game', look['a'], look['rough'], 0 if lit else look['metal'], glow=look['bakes'], edge=0); m.name = full; self.used.add(full); return m
    used = set()

def lighten(pieces, ratios, small, far_ratio):
    """Every object as plain points and faces, for each distance. All at once, because Blender works out the whole scene again each time it's asked."""
    work = bpy.data.scenes.new('Work'); todo, out_ = {}, {}
    for objects, _, far in pieces.values():
        for o, _ in objects:
            if (o.name, far) in todo or far and named(o) in small: continue
            c = o.copy(); c.matrix_world = Matrix(); c.data = o.data; work.collection.objects.link(c); todo[o.name, far] = c
    window = bpy.context.window_manager.windows[0]; window.scene = work; work.view_layers[0].update(); dg = bpy.context.evaluated_depsgraph_get()
    for (name, far), c in todo.items(): out_[name, far] = bpy.data.meshes.new_from_object(c.evaluated_get(dg))
    for (name, far), c in todo.items():
        tris = sum(len(p.vertices) - 2 for p in out_[name, far].polygons); ratio = ratios.get(named(bpy.data.objects[name]), 1) * (far_ratio if far else 1)
        c.modifiers.clear(); c.data = out_[name, far]
        if ratio < 1 and tris > 40: c.modifiers.new('Lighter', 'DECIMATE').ratio = max(ratio, 24 / tris)
    work.view_layers[0].update(); dg = bpy.context.evaluated_depsgraph_get()
    for key, c in todo.items(): out_[key] = bpy.data.meshes.new_from_object(c.evaluated_get(dg))
    return out_

def outer_side(me, axis):
    """Keeps the side of a window that faces out. The other side only makes it darker, and its cut edges would bend what it mirrors."""
    import bmesh; b = bmesh.new(); b.from_mesh(me)
    def outward(f): c = f.calc_center_median(); d = V((0, c.y, 0)) if axis is None else V((c.x - axis[0], c.y - axis[1], 0)); return f.normal.dot(d.normalized())
    bmesh.ops.delete(b, geom=[f for f in b.faces if outward(f) < .55], context='FACES'); b.to_mesh(me); b.free()

def face_in(me, eye_near):
    """Turns open sheets around that have their back to someone in the room. Blender shows both sides, but the game doesn't, and light only bakes onto the front."""
    import bmesh; b = bmesh.new(); b.from_mesh(me); b.faces.index_update(); seen, turned_ = set(), []
    for f in b.faces:
        if f.index in seen: continue
        stack, part = [f], []; seen.add(f.index)
        while stack:
            g = stack.pop(); part.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        if all(len(e.link_faces) == 2 for g in part for e in g.edges): continue
        area = sum(g.calc_area() for g in part)
        if area < 1e-9: continue
        eye = eye_near(sum((g.calc_center_median() * g.calc_area() for g in part), V()) / area)
        if sum(g.normal.dot((eye - g.calc_center_median()).normalized()) * g.calc_area() for g in part) < -.35 * area: turned_ += part
    if turned_: bmesh.ops.reverse_faces(b, faces=turned_); b.to_mesh(me)
    b.free(); return len(turned_)

def join(name, objects, pivot, far, light, paints, shelf, glass, axis, lit, small, eye_near=None):
    """Everything in a piece as one mesh, seen from where it turns. eye_near is where someone's eyes would be in the room, close to a point."""
    import bmesh; b = bmesh.new(); mats = []
    for o, place in objects:
        if far and named(o) in small: continue
        me = light[o.name, far].copy(); me.transform(place); slot = []
        if place.determinant() < 0: me.flip_normals()
        if me.materials and me.materials[0].name in glass: outer_side(me, axis)
        elif eye_near and face_in(me, eye_near): print('TURNED', name, o.name)
        for m in me.materials:
            n = glass.get(m.name) or paints.of[m.name]
            if n not in mats: mats.append(n)
            slot.append(mats.index(n))
        me.transform(TURN @ Matrix.Translation(-pivot))
        while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
        while me.color_attributes: me.color_attributes.remove(me.color_attributes[0])
        for p in me.polygons: p.material_index = slot[p.material_index]
        b.from_mesh(me); bpy.data.meshes.remove(me)
    out_ = bpy.data.meshes.new(name); b.to_mesh(out_); b.free()
    for n in mats: out_.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n) if n in glass.values() else paints.material(n, lit))
    out_.polygons.foreach_set('use_smooth', [True] * len(out_.polygons)); out_.set_sharp_from_angle(angle=math.radians(35)); o = bpy.data.objects.new(name, out_); shelf.collection.objects.link(o); o.location = TURN @ pivot
    print('PIECE', name, sum(len(p.vertices) - 2 for p in out_.polygons), len(mats)); return o

def shade(objects, around, glass, rays=40, reach=1.6, through=.35):
    """How much of the sky each corner can't see, in the green of its vertex color. through is how much of it a far wall lets by."""
    v, f = [], []
    for o in around:
        n = len(v); clear_ = {i for i, m in enumerate(o.data.materials) if m.name in glass.values()}; v += [q.co + o.location for q in o.data.vertices]; f += [tuple(n + i for i in p.vertices) for p in o.data.polygons if p.material_index not in clear_]
    tree = BVHTree.FromPolygons(v, f) if f else None; ways = [V((math.sqrt(1 - z * z) * math.cos(2.39996 * k), math.sqrt(1 - z * z) * math.sin(2.39996 * k), z)) for k in range(rays) for z in [1 - (k + .5) / rays]]
    for o in objects:
        me = o.data; seen, colors = {}, []; normals = [n.vector.copy() for n in me.corner_normals]
        for i, loop in enumerate(me.loops):
            if not rays: colors += (0, 0, 0, 1); continue
            n = normals[i]; key = (loop.vertex_index, round(n.x, 1), round(n.y, 1), round(n.z, 1))
            if key not in seen:
                p = me.vertices[loop.vertex_index].co + o.location + n * .006; q = n.to_track_quat('Z', 'Y'); free = 0
                for w in ways: hit = tree.ray_cast(p, q @ w, reach); free += 1 if hit[0] is None else hit[3] / reach * through
                seen[key] = 1 - free / rays
            colors += (0, seen[key], 0, 1)
        me.color_attributes.new('Shade', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', colors)

def islands(me):
    """The faces that hang together in the picture of the lamps."""
    uv = me.uv_layers['Lamps'].data; of = list(range(len(me.polygons))); first = {}
    def top(i):
        while of[i] != i: of[i] = of[of[i]]; i = of[i]
        return i
    for p in me.polygons:
        for i in p.loop_indices: k = (me.loops[i].vertex_index, round(uv[i].uv.x, 6), round(uv[i].uv.y, 6)); of[top(p.index)] = top(first.setdefault(k, p.index))
    found = {}
    for p in me.polygons: found.setdefault(top(p.index), []).append(p)
    return found.values()

def bake(lit, shelf, file, size, samples, also=(), often=None):
    """The light that lamps throw on everything, as a picture that all the lit pieces share. also is what shines on them without being in it.
    often tells how many times each face of a piece is seen, so the picture's room goes to what shows."""
    window = bpy.context.window_manager.windows[0]; window.scene = shelf; shelf.view_layers[0].update(); bpy.ops.object.select_all(action='DESELECT')
    # The simpler models stand in the same places and would block the lamps.
    for o in shelf.objects: o.hide_render = o not in lit and o not in also
    for o in lit: o.data.uv_layers.new(name='Lamps'); o.select_set(True)
    bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=1.5 / size, area_weight=0, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
    if often:
        groups = []
        for o in lit: seen = often(o); groups += [(o, g, sum(seen[p.index] for p in g) / max(sum(p.area for p in g), 1e-9), sum(p.area for p in g)) for g in islands(o.data)]
        shown = sorted((d, a) for _, _, d, a in groups if d); half = sum(a for _, a in shown) / 2; usual = next(d for k, (d, _) in enumerate(shown) if sum(a for _, a in shown[:k + 1]) >= half)
        for o, g, d, _ in groups:
            uv = o.data.uv_layers['Lamps'].data; much = min(max(math.sqrt(d / usual), .35), 1.3) if d else .15
            for p in g:
                for i in p.loop_indices: uv[i].uv = uv[i].uv * much
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=1.5 / size, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
        for o in lit:
            uv, seen, total, area = o.data.uv_layers['Lamps'].data, often(o), 0, 0
            for p in o.data.polygons:
                if seen[p.index]: q = [uv[i].uv for i in p.loop_indices]; total += abs(sum(q[i - 1].x * q[i].y - q[i].x * q[i - 1].y for i in range(len(q)))) / 2; area += p.area
            print('FINE', o.name, round((total / max(area, 1e-9)) ** .5 * size), 'texels per meter', flush=True)
    if not samples: return
    picture_ = bpy.data.images.new(file, size, size, float_buffer=True, alpha=False); picture_.generated_color = (0, 0, 0, 1)
    for m in {m for o in lit for m in o.data.materials}:
        if not m.use_nodes: m.use_nodes = True
        n = m.node_tree.nodes; t = n.new('ShaderNodeTexImage'); t.image = picture_; n.active = t
    shelf.world = bpy.data.worlds.new('Dark'); shelf.world.color = (0, 0, 0); s = shelf; s.render.engine = 'CYCLES'; c = s.cycles
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices_for_type('METAL')
    for d in p.devices: d.use = True
    c.device = 'GPU'; c.samples = samples; c.use_denoising = False; c.max_bounces = 6; c.diffuse_bounces = 5; c.sample_clamp_indirect = 4; r = s.render.bake; r.use_pass_direct = r.use_pass_indirect = True; r.use_pass_color = False; r.margin = 0  # Each piece's would go over the pieces next to it.
    # One at a time and the small ones first, for a big one can leave too little graphics memory for the next. Blender then says it's finished and leaves that piece black.
    began = time.time()
    for k, o in enumerate(sorted(lit, key=lambda o: len(o.data.polygons))):
        for other in lit: other.select_set(other == o)
        bpy.context.view_layer.objects.active = o; c.device = 'GPU'; bpy.ops.object.bake(type='DIFFUSE', use_clear=k == 0)
        if unlit(o, picture_) > .9: print('AGAIN on the processor', o.name, flush=True); c.device = 'CPU'; bpy.ops.object.bake(type='DIFFUSE', use_clear=False)
        print('baked', file, o.name, size, samples, f'{unlit(o, picture_):.0%} dark', round(time.time() - began), 's', flush=True)
        if unlit(o, picture_) > .9: raise RuntimeError(f'The bake of {o.name} came out dark. Is the graphics memory full?')
    save(picture_, s, ROOT + 'out/' + file + ' raw.exr'); smooth_out(picture_, s, ART + file + '.exr')  # The raw one is for trying out other ways to smooth it.

def unlit(o, picture_):
    """How much of a baked piece got no light at all, from 0 to 1."""
    import numpy as np
    w, h = picture_.size; raw = np.empty(w * h * 4, np.float32); picture_.pixels.foreach_get(raw); raw = raw.reshape(h, w, 4)[..., :3].sum(2); layer = o.data.uv_layers['Lamps'].data; at = np.empty(len(layer) * 2, np.float32); layer.foreach_get('uv', at); at = at.reshape(-1, 2)
    starts, counts, areas = (np.empty(len(o.data.polygons), t) for t in (np.int32, np.int32, np.float32)); o.data.polygons.foreach_get('loop_start', starts); o.data.polygons.foreach_get('loop_total', counts); o.data.polygons.foreach_get('area', areas)
    middle = np.add.reduceat(at, starts) / counts[:, None]; seen = raw[np.clip((middle[:, 1] * h).astype(int), 0, h - 1), np.clip((middle[:, 0] * w).astype(int), 0, w - 1)]; return float(areas[seen < .001].sum() / areas.sum())

def save(picture_, s, path): f = s.render.image_settings; f.file_format = 'OPEN_EXR'; f.color_depth = '16'; f.exr_codec = 'ZIP'; f.color_mode = 'RGB'; picture_.save_render(path, scene=s)

def fill_gaps(q, full, far=4):
    """Carries each piece a few texels out into the empty ones around it. Each of those takes after one close by, picked by chance, so the grain goes on into them too."""
    import numpy as np; rng = np.random.default_rng(1); q[~full] = 0; full = full.copy()
    for _ in range(far):
        best, got = np.full(full.shape, -1, np.float32), np.zeros_like(q)
        for step_ in ((y, x) for y in range(-2, 3) for x in range(-2, 3) if x or y): there = np.roll(full, step_, (0, 1)) & ~full; much = rng.random(full.shape, np.float32); new = there & (much > best); got[new] = np.roll(q, step_, (0, 1))[new]; best[new] = much[new]
        new = best >= 0; q[new] = got[new]; full |= new

def smooth_out(picture_, s, path):
    """Takes the grain out of a baked picture with Blender's own denoiser, and saves it."""
    import numpy as np, tempfile
    w, h = picture_.size; raw = np.empty(w * h * 4, np.float32); picture_.pixels.foreach_get(raw); q = raw.reshape(h, w, 4)[..., :3]; full = q.sum(2) > 0; window = bpy.context.window_manager.windows[0]; before = window.scene
    d = bpy.data.scenes.new('Denoise'); d.collection.objects.link(bpy.data.objects.new('Eye', bpy.data.cameras.new('Eye'))); d.camera = d.collection.objects[0]; r = d.render; r.engine = 'CYCLES'; d.cycles.samples = 1; r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100; r.use_compositing = True
    # Next to black the denoiser would lighten or darken the edge of each piece.
    fill_gaps(q, full); picture_.pixels.foreach_set(raw); picture_.update(); t = d.compositing_node_group = bpy.data.node_groups.new('Denoise', 'CompositorNodeTree'); t.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor'); a, clean, out_ = (t.nodes.new(n) for n in ('CompositorNodeImage', 'CompositorNodeDenoise', 'NodeGroupOutput'))
    a.image = picture_; t.links.new(a.outputs['Image'], clean.inputs['Image']); t.links.new(clean.outputs['Image'], out_.inputs['Image']); f = r.image_settings; f.file_format = 'OPEN_EXR'; f.color_depth = '32'; r.filepath = os.path.join(tempfile.mkdtemp(), 'clean.exr'); window.scene = d; bpy.ops.render.render(write_still=True); window.scene = before
    got = bpy.data.images.load(r.filepath); got.pixels.foreach_get(raw); os.remove(r.filepath); np.maximum(q, 0, out=q); fill_gaps(q, full)
    picture_.pixels.foreach_set(raw); save(picture_, s, path); print('light', 'middle', float(np.median(q[q.sum(2) > 0])), 'most', float(q.max()))

def bulb(shelf, at, watts, size=.4):
    """A lamp for a side of something that's lit from a room of another model. Watts, like all Blender's lamps."""
    l = bpy.data.lights.new('Bulb', 'POINT'); l.energy = watts; l.shadow_soft_size = size; l.color = (1, .95, .87); o = bpy.data.objects.new('Bulb', l); shelf.collection.objects.link(o); o.location = TURN @ V(at); return o

def solid_piece(name, parts, shelf):
    """What to bump into while floating: simple shapes as one mesh. A person is a ball there, so nothing needs to be exact."""
    import bmesh; b = bmesh.new(); bpy.context.view_layer.update()
    for o in parts:
        verts = [b.verts.new(TURN @ (o.matrix_world @ v.co)) for v in o.data.vertices]; [b.faces.new([verts[i] for i in p.vertices]) for p in o.data.polygons]
    me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); me.materials.append(bpy.data.materials.get('Ship solid') or bpy.data.materials.new('Ship solid')); o = bpy.data.objects.new(name, me); shelf.collection.objects.link(o); print('PIECE', name, len(me.polygons)); return o
def ring_wall(r, z0, z1, m, a0=0., a1=360., n=72, thick=.12):
    """Part of a round wall for solid_piece. Its inside is at the radius given."""
    w = n + 1; v = [V((q * math.cos(math.radians(a0 + (a1 - a0) * k / n)), q * math.sin(math.radians(a0 + (a1 - a0) * k / n)), z)) for q, z in ((r, z0), (r, z1), (r + thick, z1), (r + thick, z0)) for k in range(w)]
    return thing('Solid', v, [(j * w + k, j * w + k + 1, (j + 1) % 4 * w + k + 1, (j + 1) % 4 * w + k) for j in range(4) for k in range(n)] + [tuple(j * w for j in range(4)), tuple(j * w + n for j in range(4))], m)

def write(shelf, made, file, paints, lamps, extra=()):
    """Saves the pieces for Unity, and what their paints look like."""
    window = bpy.context.window_manager.windows[0]; window.scene = shelf; bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')
    for o in made:
        o.select_set(True); plain = named(o); had = bpy.data.objects.get(plain)
        # Blender adds a number to a name that's taken, and the game looks pieces up by name.
        if had and had != o: had.name = plain + ' in Blender'
        o.name = plain
    bpy.ops.export_scene.fbx(filepath=ART + file + '.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, colors_type='LINEAR')
    looks = []
    for full in sorted(paints.used):
        lit = full.endswith(' lit'); look = {k: v for k, v in paints.look[full[:-4] if lit else full].items() if k != 'bakes'}; look['name'] = full
        if look['glow']: look['shaded'] = 0
        elif lit: look['lamps'] = lamps
        looks.append(look)
    json.dump(looks + list(extra), open(ART + file + ' materials.json', 'w'), indent=1); print('saved', file, len(looks), 'paints')
