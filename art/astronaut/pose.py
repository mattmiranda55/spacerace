"""Poses. A pose gives each bone a turn away from standing; bones it leaves out go along with the bone above them."""
def basis(d, n):
    """Directions as a matrix: along a bone, and the way its joint's pin points."""
    d = V(d).normalized(); n = V(n); n = (n - d * n.dot(d)).normalized(); return Matrix((d, n, d.cross(n))).transposed()
def swing(d0, n0, d1, n1): return basis(d1, n1) @ basis(d0, n0).transposed()
def turn(x=0, y=0, z=0): return (Matrix.Rotation(math.radians(z), 3, 'Z') @ Matrix.Rotation(math.radians(y), 3, 'Y') @ Matrix.Rotation(math.radians(x), 3, 'X'))
class Pose:
    """Works out where every joint goes, without asking Blender."""
    def __init__(self, hips=(0, 0, 0), lean=None): self.Q = {'Hips': lean or Matrix.Identity(3)}; self.move = V(hips)
    def q(self, b):
        while b not in self.Q: b = BONES[INDEX[b]][1]
        return self.Q[b]
    def head(self, b):
        up = BONES[INDEX[b]][1]
        return end(b, 0) + self.move if up is None else self.head(up) + self.q(up) @ (end(b, 0) - end(up, 0))
    def tail(self, b): return self.head(b) + self.q(b) @ (end(b, 1) - end(b, 0))
    def set(self, **turns):
        """Turns bones, on top of what the bone above does."""
        for b, r in turns.items(): self.Q[b] = self.q(BONES[INDEX[b]][1]) @ r
        return self
    def limb(self, upper, lower, target, toward):
        """Bends two bones so the far end reaches target, with the middle joint pushed toward a direction. Gives how far short it falls."""
        a, t = self.head(upper), V(target); u0, l0 = end(upper, 1) - end(upper, 0), end(lower, 1) - end(lower, 0); A, B = u0.length, l0.length; d = t - a; far = min(max(d.length, abs(A - B) + .01), A + B - .0005); e = d.normalized(); w = V(toward); w = (w - e * w.dot(e)).normalized()
        c = (A * A + far * far - B * B) / (2 * A * far); mid = a + e * A * c + w * A * math.sqrt(max(0, 1 - c * c)); tip = a + e * far; n1 = (mid - a).cross(tip - mid); arm = 'Arm' in upper; n0 = u0.cross(V((0, -1, 0)) if arm else V((0, 1, 0)))
        self.Q[upper], self.Q[lower] = swing(u0, n0, mid - a, n1), swing(l0, n0, tip - mid, n1); return d.length - far
    def hand(self, s, along, palm, share=.7):
        """Points a hand. along is where the fingers go, palm is where the palm looks. The forearm twists along."""
        k = side(s); d0, p0 = flip(ARM, k), flip(DOWN_PALM, k); q = swing(d0, p0, along, palm); L = s + 'LowerArm'; f0 = end(L, 1) - end(L, 0); axis = (self.Q[L] @ f0).normalized(); r = (q @ self.Q[L].transposed()).to_quaternion(); twist = 2 * math.atan2(V(r[1:]).dot(axis), r[0]); twist = (twist + math.pi) % (2 * math.pi) - math.pi
        self.Q[L] = Matrix.Rotation(twist * share, 3, axis) @ self.Q[L]; self.Q[s + 'Hand'] = q; return math.degrees(twist)
    def foot(self, s, along, up): self.Q[s + 'Foot'] = swing((0, -1, 0), (0, 0, 1), along, up)
    def curl(self, s, amount, thumb=.5, spread=0):
        """Closes the fingers, from 0 open to 1 a fist, or by degrees at each joint, for each finger."""
        for n in FINGERS:
            how = amount.get(n, amount['Rest']) if isinstance(amount, dict) else amount
            for j, a in enumerate([x * how for x in (70, 85, 55)] if isinstance(how, (int, float)) else how): b = s + n + PARTS[j]; ax = flip(ACROSS, side(s)) * side(s); r = Matrix.Rotation(math.radians(a) * side(s), 3, flip(ARM.cross(DOWN_PALM), side(s))); self.Q[b] = self.q(BONES[INDEX[b]][1]) @ r
        for j, a in enumerate((18, 30, 35)): b = s + 'Thumb' + PARTS[j]; d = THUMB[j + 1] - THUMB[j]; self.Q[b] = self.q(BONES[INDEX[b]][1]) @ Matrix.Rotation(math.radians(a * thumb) * side(s), 3, flip(d.cross(DOWN_PALM * .6 - ACROSS * .8), side(s)))
        return self
    def visor(self, up=1.):
        """Swings the visor, from 0 shut to 1 over the crown."""
        self.lift = up; self.Q['Visor'] = self.q(BONES[INDEX['Visor']][1]) @ Matrix.Rotation(math.radians(-78 * up), 3, 'X'); return self
    def show(self, rig=None):
        rig = rig or RIG
        for n, up, *_ in BONES:
            R = rig.data.bones[n].matrix_local.to_3x3(); p = rig.pose.bones[n]; p.rotation_mode = 'QUATERNION'; p.rotation_quaternion = (R.transposed() @ (self.q(up).transposed() if up else Matrix.Identity(3)) @ self.q(n) @ R).to_quaternion(); p.location = R.transposed() @ self.move if not up else (0, 0, 0)
        bpy.context.view_layer.update(); return self

def stand():
    """At ease."""
    p = Pose(); p.set(Spine=turn(x=2), Chest=turn(x=-2), Head=turn(z=0))
    for s in ('Left', 'Right'):
        k = side(s); a = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', a + V((k * .110, -.060, -.532)), (k * .35, 1, 0)); p.hand(s, (-k * .06, -.16, -1), (-k, .12, 0)); p.curl(s, .20, .3)
        f = V((k * .125, .012 if k > 0 else .035, end(s + 'Foot', 0).z)); p.limb(s + 'UpperLeg', s + 'LowerLeg', f, (k * .15, -1, 0)); p.foot(s, (k * .16, -1, 0), (0, 0, 1))
    return p
def walk():
    p = Pose((0, 0, -.022), turn(x=3)); p.set(Spine=turn(x=3), Chest=turn(z=-6), Neck=turn(x=-3))
    for s, f, up, along, a in (('Left', (.095, -.30, .135), None, (.05, -1, .28), (.09, .20, -.50)), ('Right', (-.095, .34, .185), None, (-.05, -1, -.55), (-.10, -.27, -.46))):
        k = side(s); p.limb(s + 'UpperLeg', s + 'LowerLeg', f, (0, -1, 0)); p.foot(s, along, (0, along[2], 1)); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V(a), (k * .3, 1, 0)); p.hand(s, (0, -.35 if k < 0 else .1, -1), (-k, 0, 0)); p.curl(s, .35, .5)
    p.set(RightToes=turn(x=-26)); return p
def wave():
    p = stand(); s = 'Right'; h = p.head('RightUpperArm'); p.limb('RightUpperArm', 'RightLowerArm', h + V((-.27, -.12, .24)), (-.7, .1, -1)); p.hand(s, (-.12, -.05, 1), (.1, -1, 0)); p.curl(s, .05, .1); return p
def crawl():
    """On hands and knees, the way through a hatch."""
    p = Pose(V((0, 0, .545)) - end('Hips', 0), turn(x=86)); p.set(Neck=turn(x=-14), Head=turn(x=-22))
    for s in ('Left', 'Right'): k = side(s); p.limb(s + 'UpperLeg', s + 'LowerLeg', (k * .10, .43, .135), (0, -.4, -1)); p.foot(s, (0, .25, -1), (0, -1, -.25)); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', (h.x * 1.02, h.y - .02, .075), (0, 1, 0)); p.hand(s, (0, -1, -.1), (0, .1, -1)); p.curl(s, .05, .1)
    return p
POSES = {'crawl': crawl, 'stand': stand, 'walk': walk, 'wave': wave}
def frozen():
    """Every piece as a still mesh in the pose it has now: (name, mesh), with the rig's own place left out."""
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); return [(o.name.split('.')[0], bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in RIG.children]
stand().show()
