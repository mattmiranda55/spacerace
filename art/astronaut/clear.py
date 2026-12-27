"""Keeps arms out of the suit. Each suit has its own thickness, so each gets its own set of moves. Run after gait.py."""
SUITS = {  # Half thicknesses in meters. Cloth may touch, so they're a little under what the suits measure. step is how much wider the feet pass.
    'Launch': dict(forearm=.050, hand=.052, thigh=.092, body=(.165, .118), pack=None, step=0., arms=0.),
    'Spacewalk': dict(forearm=.086, hand=.064, thigh=.124, body=(.215, .172), pack=(.205, .205, .175), step=.034, arms=6.)}
def lower(s): return [b for b in INDEX if b.startswith(s) and not any(b[len(s):].startswith(x) for x in ('Shoulder', 'UpperLeg', 'LowerLeg', 'Foot', 'Toes'))]
ARMS = {s: lower(s) for s in ('Left', 'Right')}
def oval(p, c, half):
    k = math.hypot((p.x - c[0]) / half[0], (p.y - c[1]) / half[1]); return (k - 1) * (p.xy - V(c)).length / max(k, 1e-6) if k else -min(half)
def gap(p, s, suit):
    """How far the forearm and hand stay from the body and legs. Less than 0 cuts in."""
    e, w, m = p.head(s + 'LowerArm'), p.head(s + 'Hand'), p.head(s + 'MiddleIntermediate'); spots = [(e.lerp(w, u), suit['forearm']) for u in (.35, .6, .85, 1)] + [(w.lerp(m, u), suit['hand']) for u in (.5, 1.)]; out = 9
    legs = [(p.head(x + 'UpperLeg'), p.head(x + 'LowerLeg')) for x in ('Left', 'Right')]
    for spot, r in spots:
        for a, b in legs: d = b - a; u = min(max((spot - a).dot(d) / d.length_squared, 0), 1); out = min(out, (spot - a - d * u).length - suit['thigh'] - r)
        for b, low, high in (('Hips', -.10, .105), ('Spine', 0, .14), ('Chest', 0, .16)):
            q = p.q(b).transposed() @ (spot - p.head(b))
            if low <= q.z <= high:
                out = min(out, oval(q, (0, .005), suit['body']) - r)
                if suit['pack']: a, c, b_ = suit['pack']; out = min(out, max(abs(q.x) - a, abs(q.y - c) - b_) - r)
    return out
def swung(p, s, deg):
    """The whole arm turned out from the shoulder."""
    if deg:
        C = p.q('Chest'); r = C @ about(-side(s) * deg, 'Y') @ C.transposed(); back = about(side(s) * deg * .45, 'Y')
        for b in ARMS[s]:
            if b in p.Q: p.Q[b] = r @ p.Q[b] if b == s + 'UpperArm' else r @ p.Q[b]
    return p
class Kept:
    """A move with its arms kept clear. The arms swing out smoothly, and only as far as they have to."""
    def __init__(self, move, suit, once=False, n=48):
        self.move, self.seconds, self.speed, self.once = move, move.seconds, move.speed, once; self.n = n; self.out = {}
        for s in ('Left', 'Right'):
            need = np.zeros(n + 1)
            for i in range(n + 1):
                for deg in range(0, 61, 2):
                    if gap(swung(move.pose(i / n), s, deg), s, suit) > 0: break
                need[i] = deg
            need = np.maximum(need, suit['arms']); e = need.copy()
            for _ in range(60):
                x = np.concatenate([e[:1].repeat(4), e, e[-1:].repeat(4)]) if once else np.concatenate([e[-5:-1], e, e[1:5]]); e = np.maximum(need, np.convolve(x, [1, 2, 3, 4, 5, 4, 3, 2, 1], 'valid') / 25)
            x = np.concatenate([e[:1].repeat(4), e, e[-1:].repeat(4)]) if once else np.concatenate([e[-5:-1], e, e[1:5]]); e = np.convolve(x, [1, 2, 3, 4, 5, 4, 3, 2, 1], 'valid') / 25; self.out[s] = e + max(0, (need - e).max())
    def pose(self, t):
        p = self.move.pose(t); u = min(t, 1) * self.n if self.once else t % 1 * self.n
        for s in ('Left', 'Right'): swung(p, s, float(np.interp(u, np.arange(self.n + 1), self.out[s])))
        return p
    def foot(self, s, t): return self.move.foot(s, t)
