"""Scenes and cameras for the catch tower."""
s = scene()  # camera() reads this, and the loops in the other files reuse the name.
far = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
SIDE = turned('Z', 90)  # Turns the tower so its arms meet the booster's pins.
CATCH, SET_DOWN = 22., 0.  # How far off the pad the booster hangs, just caught and once it's lowered.
# The brake panels fold flat before the arms close. Open, they come within 20 cm of them.
waiting, ready_, closing, holding, lowered = work_the_tower('tower at launch', 19, 66, 0), work_the_tower('tower ready', CATCH, 66, 105), work_the_tower('tower closing', CATCH, 26, 105), work_the_tower('tower holding', CATCH, 0, 105), work_the_tower('tower lowered', SET_DOWN, 0, 105)
for view, tower_, of, up_ in (('launch', waiting, 'Large lifter', 0), ('coming down', ready_, 'Large lifter booster braking', CATCH + 9), ('closing', closing, 'Large lifter booster', CATCH + .8), ('catch', holding, 'Large lifter booster', CATCH), ('set down', lowered, 'Large lifter booster', 0)):
    piece(view); copy(land, Matrix.Diagonal((1.8, 1.8, 1., 1.))); copy(far, UP); copy(pad, SIDE); copy(tower_, SIDE); copy(bpy.data.collections[of], T((0, 0, up_)))
def seen(turn, away, z): a = math.radians(turn); return (away * math.cos(a), away * math.sin(a), z)
VIEWS = {
    'launch': (camera('launch', seen(-150, 200, -4), (-0.2, 10.3, 42), 54), 'launch', (1400, 1800), None),
    'catch': (camera('catch', seen(-150, 200, -4), (-0.2, 10.3, 42), 54), 'catch', (1400, 1800), None),
    'grip': (camera('grip', seen(-120, 42, 83), (-1.2, 5.2, 73.5), 32), 'catch', (1920, 1080), None),
    'from below': (camera('from below', seen(-180, 46, -12), (0.2, 8.9, 52), 24), 'catch', (1400, 1800), None),
    'pad': (camera('pad', seen(-146, 74, 9), (0.9, 1.8, -4), 34), 'set down', (1920, 1080), None),
    'pad empty': (camera('pad empty', seen(-168, 58, 26), (0.0, 0.0, -7), 34), 'catch', (1920, 1080), None),
    'step 1': (camera('step 1', seen(-103, 46, 99), (-0.3, 5.8, 73.5), 28), 'coming down', (1920, 1080), None),
    'step 2': (camera('step 2', seen(-103, 46, 99), (-0.3, 5.8, 73.5), 28), 'closing', (1920, 1080), None),
    'step 3': (camera('step 3', seen(-103, 46, 99), (-0.3, 5.8, 73.5), 28), 'catch', (1920, 1080), None),
    'pin': (camera('pin', seen(-98, 17, 79), (-1.7, -4.2, 74.5), 40), 'catch', (1920, 1080), None),
    'underside': (camera('underside', seen(-188, 30, 62), (0.1, 2.2, 72), 34), 'catch', (1920, 1080), None),
    'side': (camera('side', seen(-48, 190, 10), (0.2, 8.9, 42), 54), 'launch', (1400, 1800), None),
}
for v in VIEWS.values(): v[0].data.clip_end = 100000
