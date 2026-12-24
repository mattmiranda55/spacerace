"""A simple mount that holds the rocket down. Only for pictures."""
stand = library('stand')
lathe('Mount', [(2.75, -2.2), (2.75, -1.35), (2.85, -1.25), (4.5, -1.25), (4.7, -1.45), (4.7, -2.2), (4.3, -2.6), (4.3, GROUND), (3.0, GROUND), (2.75, -2.2)], concrete, 96, smooth=30)
for k in range(4): q = turned('Z', 45 + 90 * k); prism('Clamp', rounded([(2.42, .42), (2.42, .86), (2.75, .92), (3.9, -.5), (4.2, -1.26), (3.0, -1.26), (2.95, -.1)], .08, 5), -.24, .24, steel, place=q); rod('Clamp pin', (3.2, -.34, -.45), (3.2, .34, -.45), .12, alu, 24, place=q); block('Clamp foot', (1.5, .9, .16), steel, place=q, r=.02, at=(3.7, 0, -1.18))
for k in range(28): a = math.radians(360 * k / 28); rod('Rail post', (4.55 * math.cos(a), 4.55 * math.sin(a), -1.3), (4.55 * math.cos(a), 4.55 * math.sin(a), -.2), .028, steel, 8)
for z in (-.2, -.72): sweep('Rail', [(4.55 * math.cos(2 * math.pi * k / 96), 4.55 * math.sin(2 * math.pi * k / 96), z) for k in range(96)], circle(.028, 8), steel, closed=True)
