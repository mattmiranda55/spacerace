"""Scenes and cameras for the catch tower."""
s = scene()  # camera() reads this, and the loops in the other files reuse the name.
far = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
SIDE = turned('Z', 118)  # Turns the tower so its arms meet the booster's pins.
CATCH, SET_DOWN = 22., 0.  # How far off the pad the booster hangs, just caught and once it's lowered.
waiting, holding, lowered = work_the_tower('tower at launch', 19, 66, 0), work_the_tower('tower holding', CATCH, 0, 105), work_the_tower('tower lowered', SET_DOWN, 0, 105)
for view, tower_, of, up_ in (('launch', waiting, 'Large lifter', 0), ('catch', holding, 'Large lifter booster braking', CATCH), ('set down', lowered, 'Large lifter booster', 0)):
    piece(view); copy(land, Matrix.Diagonal((1.8, 1.8, 1., 1.))); copy(far, UP); copy(pad, SIDE); copy(tower_, SIDE); copy(bpy.data.collections[of], T((0, 0, up_)))
def seen(turn, away, z): a = math.radians(turn); return (away * math.cos(a), away * math.sin(a), z)
VIEWS = {
    'launch': (camera('launch', seen(-122, 200, -4), (-5, 9, 42), 54), 'launch', (1400, 1800), None),
    'catch': (camera('catch', seen(-122, 200, -4), (-5, 9, 42), 54), 'catch', (1400, 1800), None),
    'grip': (camera('grip', seen(-92, 42, 83), (-3.5, 4, 73.5), 32), 'catch', (1920, 1080), None),
    'from below': (camera('from below', seen(-152, 46, -12), (-4, 8, 52), 24), 'catch', (1400, 1800), None),
    'pad': (camera('pad', seen(-118, 74, 9), (0, 2, -4), 34), 'set down', (1920, 1080), None),
    'pad empty': (camera('pad empty', seen(-140, 58, 26), (0, 0, -7), 34), 'catch', (1920, 1080), None),
    'pin': (camera('pin', seen(-70, 17, 79), (.5, -4.5, 74.5), 40), 'catch', (1920, 1080), None),
    'underside': (camera('underside', seen(-160, 30, 62), (-1, 2, 72), 34), 'catch', (1920, 1080), None),
    'side': (camera('side', seen(-20, 190, 10), (-4, 8, 42), 54), 'launch', (1400, 1800), None),
}
for v in VIEWS.values(): v[0].data.clip_end = 100000
