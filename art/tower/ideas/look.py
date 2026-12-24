"""Two pictures of each idea: the whole rocket on the pad, and the booster in the tower's grip."""
glare = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
SIDE = turned('Z', 118)  # Turns a tower so its arms meet the booster's pins.
LIFT = 20.  # How far above the pad the booster hangs when it's caught.
VIEWS = {}
for name, make, ready_, open_, turn in (('gantry', gantry, 14, 68, -122), ('blades', blades, 0, 74, -84), ('crescent', crescent, 14, 88, -122)):
    on, caught = make(name + ' at launch', ready_, open_), make(name + ' holding', LIFT, 0); a = math.radians(turn)
    for view, tower_, of, up_ in ((name, on, 'Large lifter', 0), (name + ' catch', caught, 'Large lifter booster braking', LIFT)):
        piece(view); copy(land, Matrix.Diagonal((1.8, 1.8, 1., 1.))); copy(glare, UP); copy(tower_, SIDE); copy(bpy.data.collections[of], T((0, 0, up_)))
        aim = V((-5, 9, 0)) if name != 'blades' else V((0, 0, 0)); VIEWS[view] = (camera(view, (200 * math.cos(a), 200 * math.sin(a), -4), (aim.x, aim.y, 44), 52), view, (1400, 1800), None)
for v in VIEWS.values(): v[0].data.clip_end = 100000
