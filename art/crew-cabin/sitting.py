"""Where a seat holds someone, and how they sit in it. In a seat's own place the hips are near 0 and the feet point to -y.
seats.py builds round these numbers. sit() needs art/astronaut/pose.py, so crew.py and art/astronaut/moves.py run this with that in place."""
SIDE_AT = .278  # How far out the seat's sides stand. The arm rests are 4 cm farther, because the sides lean out.
ARM_AT = SIDE_AT + .040
FEET = V((0, -.790, -.020)); FOOT_OUT = V((0, .62, .78)).normalized(); FOOT_UP = V((0, -.78, .62)).normalized()  # The ankles, and which way the instep and the toes point.
STICK = V((ARM_AT - .004, -.236, .277))
RECLINE = 49.; HIPS = V((0, -.010, .161))  # How far the back leans, and where the middle of the hips sits.
def sit(stick, grips=True):
    """Seated. stick is the side of the outer hand, 1 for left and -1 for right. It holds the stick, or lies on the arm rest."""
    T = turn; p = Pose(HIPS - end('Hips', 0), T(x=-RECLINE)); p.set(Chest=T(x=0), Neck=T(x=4), Head=T(x=4))
    for s in ('Left', 'Right'):
        k = side(s); p.limb(s + 'UpperLeg', s + 'LowerLeg', FEET + V((k * .125, 0, 0)), (k * .12, 0, 1)); p.foot(s, FOOT_UP + V((k * .10, 0, 0)), FOOT_OUT)
        if k == stick and grips: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * (STICK.x + .0326), STICK.y + .078, STICK.z + .068)), (k * .12, .3, -1)); p.hand(s, (0, -1, 0), (-k, 0, 0)); p.curl(s, {'Rest': (50, 72, 7), 'Little': (35, 62, -3)}, 0)
        elif k == stick: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * (ARM_AT + .006), -.150, .349)), (k * .15, .3, -1)); p.hand(s, (0, -1, .05), (-k * .18, 0, -1)); p.curl(s, .16, .2)
        else: p.limb(s + 'UpperArm', s + 'LowerArm', V((k * .185, -.165, .342)), (k * .55, .3, -.8)); p.hand(s, (-k * .35, -1, .02), (-k * .15, -.05, -1)); p.curl(s, .22, .25)
    return p
