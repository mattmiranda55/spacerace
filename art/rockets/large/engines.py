"""The booster engine, hanging from a plate at z = 0 and firing down, and the ship's engine with a wide nozzle for space."""
def powerhead():
    """The pumps and pipes above a bell."""
    lathe('Chamber', [(.0005, .02), (.20, .02), (.24, -.02), (.24, -.34), (.17, -.52), (.165, -.60)], engine_metal, 48)
    for a, long, r in ((25, .62, .155), (205, .50, .175)):
        q = turned('Z', a); lathe('Pump', [(.0005, .06), (r * .8, .06), (r, .0), (r, -long * .45), (r * .72, -long * .55), (r * .72, -long * .85), (r * .5, -long), (.0005, -long)], engine_metal, 36, place=q @ T((.43, 0, .02))); ring_pipe(-long * .22, r * 1.03, .022, alu, q @ T((.43, 0, .02)))
        sweep('Pump pipe', curve([(.43, 0, -long), (.42, .04, -long - .16), (.33, .08, -long - .22), (.24, .06, -.58)], 8), circle(.055, 14), engine_metal, up=(.1, .9, .1), place=q); sweep('Pump pipe', curve([(.50, .10, .0), (.55, .22, -.10), (.44, .33, -.26), (.24, .30, -.32), (.10, .20, -.30)], 8), circle(.045, 14), engine_metal, up=(.1, .2, .9), place=q)
    for k in range(6): a = math.radians(60 * k + 12); cable([(.24 * math.cos(a), .24 * math.sin(a), -.10), (.38 * math.cos(a + .5), .38 * math.sin(a + .5), -.24 - .03 * k), (.30 * math.cos(a + .9), .30 * math.sin(a + .9), -.52)], .016, dark_steel if k % 2 else alu)
engine_inside = paint('bell inside', '#7d848c', .36, .75, edge=0); big_bell = paint('big bell', '#77787a', .34, .8, edge=0, grain=.05, grain_size=30, wear=.25)
engine = library('engine'); powerhead()
contour = curve([(.165, -.60), (.235, -.72), (.365, -.98), (.490, -1.36), (.580, -1.80), (.620, -2.15)], 8)
def bell_wide(z): return min(contour, key=lambda p: abs(p.y - z)).x
bell_of('Bell', [(p.x, p.y) for p in contour], .012, m=big_bell); ring_pipe(-1.22, bell_wide(-1.22) + .045, .060, engine_metal); sweep('Exhaust pipe', curve([(.43, 0, -.50), (.52, .10, -.80), (.52, .16, -1.08), (.47, .18, -1.22)], 8), circle(.060, 14), engine_metal, up=(.1, .9, .1))
for z in (-.80, -.90, -1.0, -1.42, -1.56, -1.70, -1.84, -1.98): ring_pipe(z, bell_wide(z) + .006, .013, big_bell)
ring_pipe(-2.13, .628, .020, engine_metal)
for k in range(48): a = 2 * math.pi * k / 48; sweep('Bell rib', [((p.x + .004) * math.cos(a), (p.x + .004) * math.sin(a), p.y) for p in contour[::3] if p.y < -.75], circle(.007, 5), big_bell, up=(-math.sin(a), math.cos(a), 0))
space_engine = library('space engine'); powerhead()
wide = curve([(.165, -.60), (.230, -.70), (.430, -.95), (.700, -1.40), (.920, -2.00), (1.060, -2.62), (1.140, -3.25)], 8); wide_bell = paint('ribbed bell', '#8d8983', .38, .7, edge=0, wear=.15)
bell_of('Wide bell', [(p.x, p.y) for p in wide], .014, m=wide_bell); ring_pipe(-.90, .400, .045, engine_metal)
for z in [-1.15 - .165 * k for k in range(13)]: near = min(wide, key=lambda p: abs(p.y - z)); ring_pipe(z, near.x + .010, .013, wide_bell)
for k in range(40): a = 2 * math.pi * k / 40; sweep('Bell rib', [((p.x + .008) * math.cos(a), (p.x + .008) * math.sin(a), p.y) for p in wide if p.y < -1.0], circle(.010, 5), wide_bell, up=(-math.sin(a), math.cos(a), 0))
