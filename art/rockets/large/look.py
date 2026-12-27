"""Scenes and cameras for the large rocket."""
lifter = library('lifter'); copy(lift_down, UP); lifter_ship_at(T((0, 0, LIFT_TOP)))
far = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
mount_gray = paint('mount gray', '#7a7f84', .5, .3, edge=.01, wear=.4)
def pad(name, r):
    """A square table on four thick piers, with clamps that hold the skirt."""
    c = library(name); w = r + 5.2; top, deep = -.5, 2.6; gap = r + .7
    for k in range(4):
        q = turned('Z', 90 * k); block('Pad beam', (w - gap, 2 * (gap if k % 2 else w), deep), concrete, place=q, r=.12, at=((w + gap) / 2, 0, top - deep / 2)); block('Pad edge', (.25, 2 * w + .3, .5), mount_gray, place=q, r=.04, at=(w + .05, 0, top - .3)); block('Pier', (5.0, 5.0, -GROUND - deep), concrete, place=q @ T((w - 2.5, w - 2.5, 0)), r=.15, at=(0, 0, (GROUND + top - deep) / 2))
        for e in [-w + .3 + (2 * w - .6) * j / 14 for j in range(15)]: rod('Rail post', (w - .1, e, top), (w - .1, e, top + 1.1), .035, mount_gray, 8, place=q)
        for z in (.55, 1.1): rod('Rail', (w - .1, -w + .1, top + z), (w - .1, w - .1, top + z), .035, mount_gray, 8, place=q)
    for k in range(8): q = turned('Z', 45 * k + 22.5); block('Clamp', (2.4, 1.1, .8), mount_gray, place=q, r=.08, at=(r + 1.3, 0, top + .1)); prism('Clamp arm', [(r + .05, .1), (r + 1.0, .1), (r + 2.2, .5), (r + .7, 2.3), (r + .05, 2.3)], -.35, .35, mount_gray, place=q)
    return c
lift_pad = pad('lifter pad', 7.15); wide_land = Matrix.Diagonal((1.8, 1.8, 1., 1.))
piece('lifter ready'); copy(land, wide_land); copy(far, UP); copy(lift_pad, UP); copy(lifter, UP)
piece('all'); copy(land, wide_land); copy(far, UP)
for of in (lifter, lift_pad): copy(of, T((28, 0, 0)))
for part in ('cargo rocket', 'stand'): copy(bpy.data.collections['Mid ' + part], T((-9, 0, GROUND + 6.4)))
for part in ('rocket', 'stand'): copy(bpy.data.collections['Small ' + part], T((-34, 0, GROUND + 2.6)))
piece('lifter whole'); copy(lifter, UP)
piece('lifter coming down'); copy(lift_brake, UP)
piece('lifter apart'); copy(lift_down, T((0, 0, -58 - 8))); lifter_ship_at(T((0, 0, 1)))
piece('unloading'); lifter_ship_at(T((0, 0, -11.5)), 1.)
for at, a, b in (((-3.4, -7.6, .6), 14, 8), ((-6.8, -9.4, -1.6), 34, -12)): copy(bpy.data.collections['Satellite plate packed'], T(at) @ turned('Z', a) @ turned('X', b))
VIEWS = {
    'all': (camera('all', (0, -235, -6), (0, 0, 39), 52), 'all', (1800, 1500), None),
    'lifter': (camera('lifter', (-46, -160, -4), (0, 0, 41), 52), 'lifter ready', (1400, 1800), None),
    'lifter engines': (camera('lifter engines', (9, -19, -21), (0, 0, 1.2), 34), 'lifter whole', (1920, 1080), (8, (.35, -.15, .92))),
    'lifter coming down': (camera('lifter coming down', (-34, -72, -18), (0, 0, 27), 38), 'lifter coming down', (1400, 1800), None),
    'catch points': (camera('catch points', (-17, -26, 40), (0, 0, 48.4), 34), 'lifter coming down', (1920, 1080), (4, (.45, .30, .84))),
    'staging': (camera('staging', (-24, -38, -15), (0, 0, -2.2), 32), 'lifter apart', (1920, 1080), (10, (.42, -.35, .83))),
    'cargo': (camera('cargo', (-9, -31, 8.5), (.8, 0, 1.5), 34), 'unloading', (1920, 1080), (10, (-.10, .35, .93))),
}
for v in VIEWS.values(): v[0].data.clip_end = 100000
