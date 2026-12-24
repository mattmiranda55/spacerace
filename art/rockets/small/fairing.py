"""The fairing: two halves that let go and fall away."""
SHOULDER, WALL = 1.75, .028
def nose(z):
    """How wide the fairing is at a height above its joint."""
    return R if z <= SHOULDER else R * max(0, 1 - ((z - SHOULDER) / (FAIRING - SHOULDER)) ** 1.75) ** .86
half = library('fairing half')
zs = [SHOULDER * k / 12 for k in range(13)] + [SHOULDER + (FAIRING - SHOULDER) * (1 - (1 - k / 60) ** 2) for k in range(1, 61)]; half_shell('Fairing', nose, zs, WALL, SHOULDER, skin_black, gridded('fairing lining', '#232427', '#0b0b0c', ((.404, .36, .010),), .6, vary=.2))
for y in (-1, 1):
    line = [z for z in zs if z < FAIRING - .02]; sweep('Fairing edge', [V((0, y * (nose(z) + .001), z)) for z in line], [(-.004, -.010), (.018, -.010), (.018, .004), (-.004, .004)] if y > 0 else [(-.018, -.010), (.004, -.010), (.004, .004), (-.018, .004)], hull, up=[V((0, y, 0))] * len(line)); sweep('Fairing seal', [V((.002, y * max(nose(z) - .014, 0), z - .006)) for z in zs if z < FAIRING - .12], circle(.005, 8), titanium, up=(1, 0, 0))
    for z in (.35, 1.05, 1.75, 2.5, 3.2): lean = math.degrees(math.atan2(nose(z - .05) - nose(z + .05), .10)); block('Fairing latch', (.05, .016, .075), titanium, place=T((.028, y * (nose(z) + .002), z)) @ turned('X', y * lean), r=.005)
studs([body(-86 + 5.73 * k, .05) for k in range(31)], .0075)
for a in (-55, 0, 55): latch(a, .07)
for a in (-30, 30): prism('Vent', round_rect(.07, .11, .02), -.005, .003, dark_seam, place=body(a, .42))
for z in (.9, 1.72): sweep('Fairing ring', [((R - WALL - .012) * math.cos(math.radians(-88 + 176 * k / 48)), (R - WALL - .012) * math.sin(math.radians(-88 + 176 * k / 48)), z) for k in range(49)], [(-.014, -.02), (.012, -.02), (.012, .02), (-.014, .02)], hull)
marked = library('fairing half marked'); copy(half, UP); emblem(0, 1.18, .55, chalk, skin_black)
