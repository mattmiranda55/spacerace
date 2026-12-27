"""Poses for the bulky suit: arms away from the body, feet apart."""
def both(p, feet=((.150, .012), (.150, .035))):
    for (x, y), s in zip(feet, ('Left', 'Right')): k = side(s); p.limb(s + 'UpperLeg', s + 'LowerLeg', V((k * x, y, end(s + 'Foot', 0).z)), (k * .2, -1, 0)); p.foot(s, (k * .14, -1, 0), (0, 0, 1))
    return p
def stand():
    p = Pose((0, 0, -.006)); p.set(Spine=turn(x=2), Chest=turn(x=-1))
    for s in ('Left', 'Right'): k = side(s); a = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', a + V((k * .250, -.130, -.440)), (k * .7, 1, 0)); p.hand(s, (-k * .10, -.30, -1), (-k, .20, 0)); p.curl(s, .28, .3)
    return both(p)
def walk():
    p = Pose((0, 0, -.034), turn(x=5)); p.set(Spine=turn(x=3), Chest=turn(z=-5))
    for s, f, along, a in (('Left', (.130, -.29, .137), (.05, -1, .22), (.250, .13, -.440)), ('Right', (-.130, .33, .200), (-.05, -1, -.60), (-.250, -.30, -.330))): k = side(s); p.limb(s + 'UpperLeg', s + 'LowerLeg', f, (k * .1, -1, 0)); p.foot(s, along, (0, along[2], 1)); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V(a), (k * .7, 1, -.2)); p.hand(s, (0, -.6 if k < 0 else .0, -1), (-k, 0, 0)); p.curl(s, .35, .4)
    p.set(RightToes=turn(x=-28)); return p
def wave(): p = stand(); h = p.head('RightUpperArm'); p.limb('RightUpperArm', 'RightLowerArm', h + V((-.340, -.14, .240)), (-.7, .1, -1)); p.hand('Right', (-.12, -.05, 1), (.1, -1, 0)); p.curl('Right', .08, .1); return p
def work():
    """Both hands on something in front of the chest."""
    p = Pose((0, 0, -.010), turn(x=4)); p.set(Chest=turn(x=3), Head=turn(x=10))
    for s in ('Left', 'Right'): k = side(s); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V((-k * .045, -.420, -.190)), (k, .3, -.7)); p.hand(s, (-k * .35, -1, .05), (-k, .2, -.4)); p.curl(s, .45, .5)
    return both(p)
def drift():
    """Floating on a tether, the way arms and knees settle without weight."""
    p = Pose((0, 0, .16), turn(x=14)); p.set(Spine=turn(x=4), Head=turn(x=-8))
    for s, y, z in (('Left', -.10, .36), ('Right', .06, .40)): k = side(s); h = p.head(s + 'UpperLeg'); p.limb(s + 'UpperLeg', s + 'LowerLeg', h + V((k * .070, y + .20, -.710 + z * .10)), (k * .3, -1, 0)); p.foot(s, (k * .1, -1, -1.1), (0, -1, .9)); h = p.head(s + 'UpperArm'); p.limb(s + 'UpperArm', s + 'LowerArm', h + V((k * .270, -.330, -.190 + .1 * (k < 0))), (k, .4, -.6)); p.hand(s, (-k * .1, -1, .1), (-k * .5, 0, -1)); p.curl(s, .30, .3)
    return p
POSES = {'stand': stand, 'walk': walk, 'wave': wave, 'work': work, 'drift': drift}; stand().show()
