"""Walking and running, worked out from where the feet are on the ground. A gait gives a pose for any part of a cycle, from 0 to 1.
The left foot comes down at 0 and the right one half a cycle later. Turns are in degrees, to the left. Run after pose.py."""
LEG = (end('LeftUpperLeg', 1) - end('LeftUpperLeg', 0)).length + (end('LeftLowerLeg', 1) - end('LeftLowerLeg', 0)).length
ANKLE = end('LeftFoot', 0).z  # How high the ankle is while the foot is flat.
HEEL, BALL = .070, .128  # Behind and in front of the ankle.
def about(deg, axis='Z'): return Matrix.Rotation(math.radians(deg), 3, axis)
def way(deg): return about(deg) @ V((0, -1, 0))
def leaning(deg, direction): return Matrix.Rotation(math.radians(deg), 3, way(direction).cross(V((0, 0, -1))))
def round_trip(keys):
    """A smooth curve through (part of the cycle, value) that joins up with itself and never overshoots."""
    x, y = arr([k[0] for k in keys]), arr([k[1] for k in keys]); x, y = np.concatenate([x[-3:] - 1, x, x[:3] + 1]), np.concatenate([y[-3:], y, y[:3]]); h, d = np.diff(x), np.diff(y) / np.diff(x)
    a, b = d[:-1], d[1:]; w1, w2 = 2 * h[1:] + h[:-1], h[1:] + 2 * h[:-1]; m = np.where(a * b > 0, (w1 + w2) / np.where(a * b > 0, w1 / np.where(a == 0, 1, a) + w2 / np.where(b == 0, 1, b), 1), 0); m = np.concatenate([[0], m, [0]])
    def read(t):
        t = t % 1; i = int(np.clip(np.searchsorted(x, t, 'right') - 1, 0, len(h) - 1)); u = (t - x[i]) / h[i]; return float((2 * u**3 - 3 * u**2 + 1) * y[i] + (u**3 - 2 * u**2 + u) * h[i] * m[i] + (3 * u**2 - 2 * u**3) * y[i + 1] + (u**3 - u**2) * h[i] * m[i + 1])
    return read
def wave_of(t, late=0.): return math.cos(2 * math.pi * (t - late))

class Gait:
    """speed is in m/s and seconds is one cycle, two steps. down is the part of it that a foot is on the ground, reach how far ahead it lands.
    heading is where it goes and hips where the hips turn, both away from where the face looks. roll is the foot's angle through the cycle, heel up.
    early is how far the foot swings past where it lands. aside is how much wider a foot swings past the other. nod is how much the chest and head give with each landing."""
    def __init__(self, speed, seconds, down, reach, roll, lift, lift_at, high, bob, bob_at, lean, twist, arms, elbows, heading=0, hips=0, sway=.02, drop=3., track=.075, out=6., trail=.3, early=1., aside=0., nod=0., fists=.35, abduct=9.):
        self.__dict__.update({k: v for k, v in locals().items() if k != 'self'}); self.stride = speed * seconds; self.roll = round_trip(roll); self.elbows = round_trip(elbows); self.heights = None; n = 96
        # The hips ride as high as the curve says, but never so high that a leg can't reach.
        want = arr([high - bob * wave_of(2 * (i / n - bob_at)) for i in range(n)]); room = arr([self.room(i / n) for i in range(n)]); z = want
        for _ in range(12): z = np.minimum(z, room); f = np.fft.rfft(z); f[7:] = 0; z = np.fft.irfft(f, n)
        self.heights = z - max(0, (z - room).max())
    def foot(self, s, t):
        """The ankle's place, which way the foot points and how far its heel is up."""
        t = (t + (.5 if s == 'Right' else 0)) % 1; k = side(s); D = self.down; q = self.roll(t); front = self.reach; back = front - self.stride * D
        if t <= D: along, up, u, wide = front - self.stride * t, 0, 0, 0
        else:
            u = (t - D) / (1 - D); v = -self.stride * (1 - D); along = (2 * u**3 - 3 * u**2 + 1) * back + (u**3 - 2 * u**2 + u) * v * self.trail + (3 * u**2 - 2 * u**3) * front + (u**3 - u**2) * v * self.early
            a = math.log(.5) / math.log(self.lift_at); up = self.lift * math.sin(math.pi * u ** a) ** 2; wide = self.aside * math.sin(math.pi * u) ** 2
        turned = self.hips + (self.heading - self.hips) * .5 + k * self.out; a = math.radians(q); pivot = -BALL if q > 0 else HEEL  # Rolls over the ball going up, and over the heel coming down.
        y, z = -pivot, ANKLE; place = V((0, pivot + y * math.cos(a) - z * math.sin(a), z * math.cos(a) + y * math.sin(a)))
        return about(self.hips) @ V((k * (self.track + wide), 0, 0)) + way(self.heading) * along + about(turned) @ place + V((0, 0, up)), turned, q, max(0, 1 - u / .3) if q > 0 else 0
    def middle(self, t):
        """Where the hips are and how they turn, all but their height."""
        yaw = self.twist * wave_of(t, .02) * -1; roll = -self.drop * wave_of(t, .28); R = leaning(self.lean, self.heading) @ about(self.hips + yaw) @ about(roll, 'Y')
        return about(self.hips) @ V((self.sway * wave_of(t, self.down / 2), 0, 0)), R, yaw
    def pose(self, t):
        at_, R, yaw = self.middle(t); h = float(np.interp(t % 1 * 96, np.arange(97), np.append(self.heights, self.heights[0]))) if self.heights is not None else 0
        p = Pose(V((at_.x, at_.y, h)) - V((0, 0, end('Hips', 0).z)), R); chest = self.hips * .22 - yaw * 1.15
        p.Q['Spine'] = leaning(self.lean * .95, self.heading) @ about((self.hips + yaw) * .5 + chest * .5); p.Q['Chest'] = leaning(self.lean * .9, self.heading) @ about(chest); p.Q['Neck'] = leaning(self.lean * .5, self.heading) @ about(chest * .35); p.Q['Head'] = leaning(self.lean * .12, self.heading)
        if self.nod:
            give = self.nod * wave_of(2 * (t - self.bob_at) - .12); tip = self.nod * .8 * wave_of(t - self.bob_at)  # A little after the foot lands, and over the leg that carries.
            p.Q['Chest'] = p.Q['Chest'] @ about(give * .45, 'X') @ about(tip * .6, 'Y'); p.Q['Neck'] = leaning(self.lean * .75 + give * .7, self.heading) @ about(chest * .45) @ about(tip * .5, 'Y'); p.Q['Head'] = leaning(self.lean * .4 + give, self.heading) @ about(chest * .28) @ about(-tip * .5, 'Y')
        for s in ('Left', 'Right'):
            k = side(s); place, turned, q, flat = self.foot(s, t); knee = way(turned) + V((0, 0, .15)); self.short = p.limb(s + 'UpperLeg', s + 'LowerLeg', place, knee)
            f = about(turned) @ about(q, 'X'); p.foot(s, f @ V((0, -1, 0)), f @ V((0, 0, 1))); p.Q[s + 'Toes'] = p.Q[s + 'Foot'] @ about(-min(q, 58) * flat, 'X') if flat else p.Q[s + 'Foot']
            u = t + (.5 if s == 'Left' else 0); swing_ = self.arms[0] + self.arms[1] * wave_of(u, .03); bend = self.elbows(u)  # An arm goes with the other side's leg.
            C = p.Q['Chest']; upper = C @ (about(-k * self.abduct, 'Y') @ (about(-swing_, 'X') @ V((0, 0, -1))))
            hinge = C @ (about(-k * 14 * min(1, bend / 60)) @ V((1, 0, 0))); fore = Matrix.Rotation(math.radians(-bend), 3, hinge) @ upper; a = p.head(s + 'UpperArm'); elbow = a + upper * UPPER; p.limb(s + 'UpperArm', s + 'LowerArm', elbow + fore * FORE, elbow - (a + elbow + fore * FORE) / 2 + upper * .02 - fore * .02)
            p.hand(s, fore + C @ V((0, 0, -.05)), C @ V((-k, .1, -.15))); p.curl(s, self.fists, .5)
        return p
    def room(self, t):
        """The highest the hips can be with both feet where they are."""
        at_, R, _ = self.middle(t); out = 9
        for s in ('Left', 'Right'):
            hip = at_ + R @ (end(s + 'UpperLeg', 0) - end('Hips', 0)); a = self.foot(s, t)[0]; flat = math.hypot(hip.x - a.x, hip.y - a.y); out = min(out, a.z + math.sqrt(max(.01, (LEG * .997) ** 2 - flat * flat)) - (hip.z - at_.z))
        return out

WALK_ROLL = [(0, -19), (.07, -3), (.12, 0), (.27, 1), (.40, 14), (.50, 36), (.585, 64), (.68, 50), (.81, 6), (.92, -16)]
RUN_ROLL = [(0, -4), (.04, 0), (.10, 4), (.16, 26), (.225, 60), (.32, 84), (.50, 78), (.72, 18), (.88, -8)]
class Back:
    """Going backward is going forward with time turned round."""
    def __init__(self, gait): self.gait = gait; self.speed, self.seconds, self.stride = gait.speed, gait.seconds, gait.stride; self.down = gait.down
    def pose(self, t): p = self.gait.pose(self.down - t); self.short = self.gait.short; return p
    def foot(self, s, t): return self.gait.foot(s, self.down - t)
def walking(speed=1.7, seconds=58 / 60, **more): return Gait(**{**dict(speed=speed, seconds=seconds, down=.58, reach=.41 * speed * seconds / 1.643, roll=WALK_ROLL, lift=.06, lift_at=.36, high=.965, bob=.018, bob_at=.03, lean=3.5, twist=6.5, arms=(-3, 21), elbows=[(0, 34), (.25, 24), (.5, 15), (.75, 21)]), **more})
def running(speed=4.8, seconds=42 / 60, **more): return Gait(**{**dict(speed=speed, seconds=seconds, down=.22, reach=.26 * speed * seconds / 3.36, roll=RUN_ROLL, lift=.33, lift_at=.44, high=.965, bob=.040, bob_at=.12, lean=8, twist=9, arms=(-14, 34), elbows=[(0, 104), (.25, 92), (.5, 82), (.75, 94)], sway=.012, drop=4., track=.055, out=4, trail=.5, early=.2, nod=3.5, aside=.02, fists=.72, abduct=13), **more})
