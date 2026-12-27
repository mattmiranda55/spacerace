"""Puts the seats in the cabin. It comes after crew.py, because the straps go round whoever sits there."""
for i, (x, y, turn, stick) in enumerate(SEATS):
    piece(f'seat {i + 1}'); P = Matrix.Translation((x, y, .74)) @ Matrix.Rotation(math.radians(-turn), 4, 'Z'); one_seat(P, stick, i + 1, BODIES[i], tree_of(STICKS[i], bool(stick)) if i in CREW else None); k = 1 if x > 0 else -1
    back = [(-.13, .43, .30), (.13, .43, .30)]; front = [(-.17, -.16, -.055), (.17, -.16, -.055)]
    if abs(x) < .5: struts(P, [(back, wall(90 - k * 14, .80)), (front, FLOOR(x * 1.05, .02))])
    else: struts(P, [(back, wall(90 - k * 52, .72)), (front, wall(90 - k * 97, .24))])
