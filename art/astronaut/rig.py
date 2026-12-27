"""The skeleton, and what makes a mesh follow it. Bone names match Unity's humanoid parts."""
BONES = [('Hips', None, 'hips', 'spine'), ('Spine', 'Hips', 'spine', 'chest'), ('Chest', 'Spine', 'chest', 'neck'), ('Neck', 'Chest', 'neck', 'head'), ('Head', 'Neck', 'head', 'top')]
BONES.append(('Visor', globals().get('VISOR_ON') or 'Head', 'hinge', 'brow'))
for s in ('Left', 'Right'):
    BONES += [(s + a, b if b in ('Chest', 'Hips') else s + b, c, d) for a, b, c, d in (('Shoulder', 'Chest', 'collar', 'shoulder'), ('UpperArm', 'Shoulder', 'shoulder', 'elbow'), ('LowerArm', 'UpperArm', 'elbow', 'wrist'), ('Hand', 'LowerArm', 'wrist', 'palm'),
              ('UpperLeg', 'Hips', 'hip', 'knee'), ('LowerLeg', 'UpperLeg', 'knee', 'ankle'), ('Foot', 'LowerLeg', 'ankle', 'ball'), ('Toes', 'Foot', 'ball', 'toe'))]
def side(bone): return -1 if bone.startswith('Right') else 1
def flip(p, k): return V((p[0] * k, p[1], p[2]))

# Fingers, for the left hand: where each starts on the hand (along the arm, forward), its joints and its thickness. The palm faces the leg.
ACROSS = V((0, -1, 0)); DOWN_PALM = ARM.cross(ACROSS).normalized()  # DOWN_PALM is out of the palm.
if DOWN_PALM.x > 0: DOWN_PALM = -DOWN_PALM
FINGERS = {'Index': (.094, .034, (.041, .025, .021), .0110), 'Middle': (.099, .0115, (.045, .028, .022), .0112), 'Ring': (.095, -.0115, (.041, .026, .021), .0108), 'Little': (.085, -.033, (.032, .020, .019), .0098)}
def finger(name):
    """The four points along one finger of the left hand, a little bent."""
    s, a, bits, r = FINGERS[name]; p = JOINTS['wrist'] + ARM * s + ACROSS * a + DOWN_PALM * .002; out = [p]
    for k, b in enumerate(bits): t = math.radians(10 + 13 * k); d = ARM * math.cos(t) + DOWN_PALM * math.sin(t) + ACROSS * a * 3.; out.append(out[-1] + d.normalized() * b)
    return out
THUMB = [JOINTS['wrist'] + ARM * a + ACROSS * b + DOWN_PALM * c for a, b, c in ((.022, .024, .010), (.056, .050, .024), (.086, .063, .032), (.111, .070, .038))]
def digits(): return [('Thumb', THUMB, .0128)] + [(n, finger(n), FINGERS[n][3]) for n in FINGERS]
PARTS = ('Proximal', 'Intermediate', 'Distal')
for s in ('Left', 'Right'):
    for n, p, r in digits():
        for k in range(3): BONES.append((s + n + PARTS[k], s + 'Hand' if not k else s + n + PARTS[k - 1], flip(p[k], side(s)), flip(p[k + 1], side(s))))
NAMES = [b[0] for b in BONES]; INDEX = {n: i for i, n in enumerate(NAMES)}
def end(bone, k):
    q = BONES[INDEX[bone]][2 + k]; return flip(JOINTS[q], side(bone)) if isinstance(q, str) else V(q)

piece('skeleton')
for o in [o for o in bpy.data.objects if o.type == 'ARMATURE' and o.name.startswith(KIND.strip())]: bpy.data.objects.remove(o, do_unlink=True)
RIG = bpy.data.objects.new(KIND.strip(), bpy.data.armatures.new(KIND.strip())); INTO.objects.link(RIG); RIG.show_in_front = True; RIG.data.display_type = 'STICK'
bpy.context.view_layer.objects.active = RIG; bpy.ops.object.mode_set(mode='EDIT')
for n, up, a, b in BONES:
    e = RIG.data.edit_bones.new(n); e.head, e.tail = end(n, 0), end(n, 1)
    # Each joint bends around its x: knees and elbows like hinges, fingers toward the palm.
    fwd = V((0, -1, 0)); hand = any(q in n for q in ('Thumb', 'Index', 'Middle', 'Ring', 'Little')); e.align_roll(flip(DOWN_PALM, side(n)) if hand else V((0, 0, 1)) if n.endswith(('Foot', 'Toes')) else fwd)
    if up: e.parent = RIG.data.edit_bones[up]; e.use_connect = (e.head - e.parent.tail).length < 1e-5
bpy.ops.object.mode_set(mode='OBJECT')

def groups(o, W):
    """Ties each point to its bones. W has a row for each point and a column for each bone."""
    W = np.maximum(W - np.sort(W, 1)[:, -5:-4], 0)  # Four bones at most, and a fifth fades out instead of dropping off.
    top = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, top, 1); w = w / np.maximum(w.sum(1), 1e-9)[:, None]; q = np.round(w * 500).astype(int)
    for b in np.unique(top[q > 0]):
        g = o.vertex_groups.new(name=NAMES[b]); hit = np.where(top == b, q, 0).max(1)
        for level in np.unique(hit[hit > 0]): g.add(np.nonzero(hit == level)[0].tolist(), level / 500, 'REPLACE')
    m = o.modifiers.new('Skeleton', 'ARMATURE'); m.object = RIG; m.use_deform_preserve_volume = False
    while o.modifiers[0] != m: o.modifiers.move(len(o.modifiers) - 1, 0)
    o.parent = RIG; return o
def rigid(o, bone):
    """The whole object follows one bone."""
    bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.matrix_world = Matrix(); W = np.zeros((len(o.data.vertices), len(NAMES))); W[:, INDEX[bone]] = 1; return groups(o, W)
def verts(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)

def heat(v, f, bones):
    """Blender's own guess at which bone moves what, for a closed and plain mesh."""
    o = thing('Weights', v, f.tolist(), [], smooth=0)
    for b in RIG.data.bones: b.use_deform = b.name in bones
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); RIG.select_set(True); bpy.context.view_layer.objects.active = RIG; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    W = np.zeros((len(v), len(NAMES))); names = [g.name for g in o.vertex_groups]
    for p in o.data.vertices:
        for g in p.groups: W[p.index, INDEX[names[g.group]]] = g.weight
    for b in RIG.data.bones: b.use_deform = True
    bpy.data.objects.remove(o, do_unlink=True); return W
class Skin:
    """Weights on a plain mesh, for reading at any point near it."""
    def __init__(self, v, q, W, soft=0):
        self.v, self.f = v, triangles(q); f = self.f
        for _ in range(soft):  # Spreads each bend over a longer stretch.
            t, n = W.copy(), np.ones(len(v))
            for a, b in ((0, 1), (1, 2), (2, 0)): np.add.at(t, f[:, a], W[f[:, b]]); np.add.at(t, f[:, b], W[f[:, a]]); np.add.at(n, f[:, a], 1); np.add.at(n, f[:, b], 1)
            W = t / n[:, None]
        self.W = W; self.tree = BVHTree.FromPolygons(v.tolist(), f.tolist())
    def at(self, points):
        out = np.empty((len(points), self.W.shape[1])); hit = [self.tree.find_nearest(p) for p in points]; i = np.array([h[2] for h in hit]); x = arr([h[0] for h in hit]); a, b, c = (self.v[self.f[i, k]] for k in range(3))
        n = np.cross(b - a, c - a); d = np.maximum((n * n).sum(1), 1e-20); wb = (np.cross(x - a, c - a) * n).sum(1) / d; wc = (np.cross(b - a, x - a) * n).sum(1) / d; w = np.clip(np.stack([1 - wb - wc, wb, wc], 1), 0, 1); w /= w.sum(1)[:, None]
        return sum(w[:, k:k + 1] * self.W[self.f[i, k]] for k in range(3))
    def wear(self, o):
        """Makes an object bend with this skin."""
        bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.matrix_world = Matrix(); return groups(o, self.at(verts(o)))
