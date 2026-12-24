"""The recess behind the middle seats: six numbered lockers under a strip light."""
door = paint('locker door', '#34383f', .46, grain=.22, grain_size=1300, wear=.3)
plate = paint('number plate', '#e4e1d8', .5, edge=0)
piece('niche')
MIDDLE = 1.645; BACK = frame((0, 2.351 - .439 * MIDDLE, MIDDLE), (0, 1, .439))
def edge_at(z): return .6 + .20 * (z / 1.092 + MIDDLE - 1.30) / .69
ROWS_AT = ((-.335, -.030), (-.018, .305)); number = 2
for low, high in ROWS_AT:
    for left, right in ((None, -.236), (-.224, .224), (.236, None)):
        number += 1
        a, b = (left, left) if left is not None else (.045 - edge_at(low), .045 - edge_at(high)); c, d = (right, right) if right is not None else (edge_at(low) - .045, edge_at(high) - .045)
        shape = rounded([(a, low), (c, low), (d, high), (b, high)], .020, 6); prism('Locker seal', shape, -.004, .004, rubber, place=BACK)
        mid = V(((a + b + c + d) / 4, (low + high) / 2)); inner = [(mid.x + (x - mid.x) * (1 - .010 / abs(d - mid.x)), mid.y + (z - mid.y) * .955) for x, z in shape]; prism('Locker door', inner, -.018, .0, door, place=BACK)
        # A quarter-turn latch, with the number next to it.
        q = BACK @ Matrix.Translation((mid.x + (.10 if mid.x <= .01 else -.10), -.018, high - .060)); lathe('Latch cup', [(.027, .0), (.027, .003), (.023, .004), (.021, -.004), (.0005, -.004)], steel, 40, place=q @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        prism('Latch wing', round_rect(.010, .036, .004), -.012, .002, orange, place=q @ Matrix.Rotation(math.radians(35), 4, 'Y'))
        q = BACK @ Matrix.Translation((mid.x + (-.06 if mid.x <= .01 else .06), -.018, high - .060)); prism('Number plate', round_rect(.058, .046, .006), -.0015, .001, plate, place=q); mark(str(number), q @ Matrix.Translation((0, -.0022, 0)), .040)
        if number == 7:
            q = BACK @ Matrix.Translation((mid.x, -.018, low + .100)); prism('First aid', round_rect(.092, .092, .012), -.0015, .001, orange, place=q)
            for w, h in ((.062, .020), (.020, .062)): prism('First aid cross', round_rect(w, h, .002), -.0024 - w / 100, .0, plate, place=q)
        else:
            sweep('Locker pull', rounded([(-.055, 0, 0), (-.055, -.022, 0), (.055, -.022, 0), (.055, 0, 0)], .010, 5, False), round_rect(.013, .008, .003), steel, up=(0, 0, 1), place=BACK @ Matrix.Translation((mid.x, -.018, low + .055)))
block('Strip light', (1.30, .010, .010), light, place=BACK, at=(0, -.050, .345), r=.002)
block('Strip shade', (1.34, .030, .012), dark, place=BACK, at=(0, -.050, .357), r=.003)
