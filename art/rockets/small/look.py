"""Scenes and cameras for the small rocket."""
JOINTS = [0, PACK, PACK + FIRST, PACK + FIRST + SECOND]
def nose_on(at, apart=0., lean=0., split=-90):
    """Both halves of the fairing. apart is how far each has moved out, lean how far it has tipped, and split which way they part, in degrees."""
    for a, h in ((split, marked), (split + 180, half)): copy(h, at @ turned('Z', a) @ T((apart, 0, 0)) @ turned('Y', lean))
rocket = library('rocket')
for part, z in zip((pack, first, second, kick), JOINTS): copy(part, T((0, 0, z)))
copy(pair, T((0, 0, JOINTS[3] + KICK))); nose_on(T((0, 0, JOINTS[3])))

stand = library('stand')
lathe('Mount', [(1.02, -.95), (1.02, -.62), (1.06, -.58), (2.05, -.58), (2.10, -.63), (2.10, -.80), (1.80, -.95), (1.80, GROUND), (1.25, GROUND), (1.02, -.95)], hull, 96, smooth=30)
for k in range(4): q = turned('Z', 45 + 90 * k); prism('Clamp', rounded([(R + .035, .10), (R + .035, .30), (.98, .34), (1.62, -.30), (1.75, -.585), (1.15, -.585), (1.10, -.12)], .03, 5), -.09, .09, steel, place=q); rod('Clamp pin', (1.32, -.13, -.28), (1.32, .13, -.28), .045, alu, 20, place=q)
for k in range(20): a = math.radians(18 * k); rod('Rail post', (2.0 * math.cos(a), 2.0 * math.sin(a), -.6), (2.0 * math.cos(a), 2.0 * math.sin(a), .42), .018, steel, 8)
for z in (.42, -.05): sweep('Rail', [(2.0 * math.cos(2 * math.pi * k / 72), 2.0 * math.sin(2 * math.pi * k / 72), z) for k in range(72)], circle(.018, 8), steel, closed=True)

piece('ready'); copy(land, UP); copy(stand, UP); copy(rocket, UP)
MID_DOWN = GROUND + 6.4  # The mid-size rocket's ground is 6.4 m below its base.
piece('sizes'); copy(land, UP); copy(stand, T((-7.5, 0, 0))); copy(rocket, T((-7.5, 0, 0)))
for name in ('Mid stand', 'Mid cargo rocket'): copy(bpy.data.collections[name], T((6.5, 0, MID_DOWN)))
piece('apart'); z = 0.
for part, gap in ((pack, 1.2), (first, 3.1), (second, .55), (kick, .35)):
    copy(part, T((0, 0, z))); z += {pack: PACK, first: FIRST, second: SECOND, kick: KICK}[part] + gap
copy(pair, T((0, 0, z))); nose_on(T((0, 0, z - .5)), 1.35, 0, 200)
piece('fairing off'); copy(second, T((0, 0, -SECOND))); copy(kick, UP); copy(pair, T((0, 0, KICK))); nose_on(turned('Z', 62), 1.9, 24)
piece('whole'); copy(rocket, UP)
piece('second flying'); copy(second, T((0, 0, -SECOND))); copy(kick, UP); copy(pair, T((0, 0, KICK)))

VIEWS = {
    'ready': (camera('ready', (9.5, -34, -1.0), (0, 0, 11.3), 42), 'ready', (1400, 1800), None),
    'sizes': (camera('sizes', (12, -104, -.6), (0, 0, 31.5), 47), 'sizes', (1400, 1800), None),
    'apart': (camera('apart', (3.0, -44, 27.0), (0, 0, 15.6), 49), 'apart', (1200, 1800), 'studio'),
    'fairing off': (camera('fairing off', (4.2, -12.0, 5.6), (0, 0, .95), 32), 'fairing off', (1920, 1080), (12, (.45, .42, .79))),
    'second flying': (camera('second flying', (6.4, -10.6, -7.6), (0, 0, -2.4), 31), 'second flying', (1920, 1080), (8, (.45, .20, .87))),
    'engines': (camera('engines', (1.7, -2.5, -2.0), (0, 0, .22), 34), 'whole', (1920, 1080), (8, (.40, .15, .90))),
    'base': (camera('base', (2.6, -5.2, -.2), (0, 0, 1.35), 30), 'ready', (1920, 1080), None),
    'nose': (camera('nose', (4.2, -10.0, 13.6), (0, 0, 22.4), 36), 'ready', (1200, 1500), None),
}
