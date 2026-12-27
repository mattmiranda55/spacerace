"""Moving without weight, for the spacewalk suit: drifting free, and flying the jet pack with a hand on each control.
The jet pack pushes at the back, so arms and legs lag behind the way it pushes. Run after gait.py."""
def slow(t, times, late=0.): return math.sin(2 * math.pi * (times * t + late))  # Whole numbers of times, so a cycle joins up.
def loose(hands, bend=(42, 36), knees=(56, 64), apart=9., back=10., toes=32., grip=.30, head=-6., tilt=0., twist=0., rise=0., wander=1., t=0.):
    """A body at rest without weight. hands is each hand's place from its shoulder: out, ahead, up. Angles are how far joints bend, left then right."""
    a = lambda size, times, late: wander * size * slow(t, times, late); p = Pose((0, 0, .02 + rise), turn(x=6 + a(1.2, 1, .1), y=tilt * .5 + a(1.0, 1, .4), z=twist * .4))
    p.set(Spine=turn(x=back * .55 + a(1.2, 2, 0), y=tilt * .3, z=twist * .3), Chest=turn(x=back * .45 - a(1.5, 2, .05), z=twist * .3 + a(1.5, 1, .6)), Neck=turn(x=head * .5), Head=turn(x=head * .5 + a(2.0, 1, .3), y=a(1.5, 1, .8), z=a(3.0, 1, .2)))
    for i, s in enumerate(('Left', 'Right')):
        k = side(s); o = .37 * i; p.set(**{s + 'UpperLeg': turn(x=-bend[i] - a(4, 1, .15 + o), y=-k * (apart + a(2.5, 1, .5 + o)), z=k * 6), s + 'LowerLeg': turn(x=knees[i] + a(6, 1, .30 + o)), s + 'Foot': turn(x=toes + a(5, 2, .1 + o)), s + 'Toes': turn(x=6)})
        out, ahead, up = hands[i]; h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V((k * (out + a(.022, 1, .7 + o)), -(ahead + a(.022, 1, .25 + o)), up + a(.030, 1, .05 + o))), (k, .45, -.6))
        if grip > .5: p.hand(s, (0, -1, .10), (-k, .05, -.35))
        else: p.hand(s, (-k * .20, -1, -.12 + a(.12, 1, .4 + o)), (-k * .55, 0, -1))
        p.curl(s, grip + a(.04, 1, .9 + o), .35 if grip < .5 else .75)
    return p
def drift_free(t): return loose([(.25, .34, -.17), (.27, .31, -.13)], t=t)
def flying(ahead=0, left=0, up=0):
    """On the jet pack, pushing one way or holding still."""
    def how(t):
        legs = 30 - 26 * ahead - 9 * up; knees = 44 + 10 * ahead * (ahead < 0) + 14 * ahead * (ahead > 0) - 18 * up; reach = lambda k: (.125, .335 + .018 * ahead * (k > 0), -.215 + .012 * up * (k > 0))  # The left hand pushes, the right one turns.
        return loose([reach(1), reach(-1)], bend=(legs + 3, legs - 3), knees=(knees, knees + 6), apart=6, back=7 + 5 * ahead, toes=30 + 8 * up, grip=.62, head=-5 - 5 * ahead + 5 * up, tilt=7 * left, wander=.45, t=t)
    return how
def sideways(how, left):
    """Both legs swing to the side the push comes from."""
    def moved(t):
        p = how(t)
        for s in ('Left', 'Right'):
            r = turn(y=left * 11)
            for b in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes'): p.Q[s + b] = r @ p.Q[s + b]
        return p
    return moved
FLOATS = {'Float': Still(12., drift_free), 'Fly': Still(8., flying()), 'Fly forward': Still(8., flying(ahead=1)), 'Fly back': Still(8., flying(ahead=-1)), 'Fly left': Still(8., sideways(flying(left=1), 1)), 'Fly right': Still(8., sideways(flying(left=-1), -1)), 'Fly up': Still(8., flying(up=1)), 'Fly down': Still(8., flying(up=-1))}
