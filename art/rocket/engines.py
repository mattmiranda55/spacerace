"""One booster engine, hanging from a plate at z = 0 and firing down, and the big nozzle for the upper stage."""
def bell_of(name, prof, thick, place=UP, m=None):
    """prof runs from the throat to the mouth, on the outside."""
    r, z = prof[-1]; lathe(name, prof + [(r + thick, z - thick * .3), (r + thick, z - thick * 2.2), (r - thick, z - thick * 2.2)], m or engine_metal, 96, place=place)
    lathe(name + ' inside', [(max(q - thick, .01), y) for q, y in prof] + [(r - thick, z - thick * 2.2)], engine_inside, 96, place=place); lathe(name + ' throat', [(prof[0][0], prof[0][1]), (.0005, prof[0][1] + .02)], dark_seam, 48, place=place)
def ring_pipe(z, r, thick, m, place=UP): sweep('Ring pipe', [(r * math.cos(2 * math.pi * k / 72), r * math.sin(2 * math.pi * k / 72), z) for k in range(72)], circle(thick, 14), m, closed=True, place=place)

engine = library('engine')
contour = curve([(.185, -.30), (.215, -.40), (.300, -.56), (.395, -.82), (.470, -1.12), (.530, -1.44), (.575, -1.78)], 6)
bell_of('Bell', [(p.x, p.y) for p in contour], .012)
lathe('Chamber', [(.21, .02), (.21, -.20), (.185, -.30), (.195, -.36)], engine_metal, 56)
lathe('Boot', [(.47, .02), (.47, -.02)] + [(.44 - .018 * k + (.022 if k % 2 else 0), -.03 - .026 * k) for k in range(9)] + [(.27, -.27), (.20, -.28)], boot, 56)
lathe('Boot ring', [(.50, .0), (.50, -.035), (.455, -.045), (.455, .0)], alu, 56); heads([(.478 * math.cos(math.pi * k / 10), .478 * math.sin(math.pi * k / 10)) for k in range(20)], T((0, 0, -.034)) @ turned('X', 180), .010)
ring_pipe(-.60, .345, .048, engine_metal); ring_pipe(-1.12, .474, .010, engine_metal)
sweep('Feed pipe', curve([(.345, .06, -.62), (.44, .10, -.56), (.47, .13, -.38), (.40, .15, -.16), (.36, .15, .02)], 10), circle(.045, 16), engine_metal, up=(.2, .9, .1))
sweep('Turbine exhaust', curve([(-.36, .30, .02), (-.41, .34, -.25), (-.43, .37, -.55), (-.445, .385, -.78)], 10), circle(.062, 20), engine_metal, up=(.2, .9, .1)); lathe('Turbine exhaust mouth', [(.066, .06), (.074, .0), (.058, .0), (.052, .05), (.0005, .05)], engine_inside, 24, place=T((-.445, .385, -.80)))
for a in (35, 215): q = turned('Z', a); rod('Steering arm', (.30, 0, .02), (.235, 0, -.36), .022, alu, 12, place=q); block('Steering lug', (.07, .07, .05), alu, place=q, r=.008, at=(.225, 0, -.37))

vacuum_engine = library('vacuum engine')
wide = curve([(.21, -.62), (.27, -.74), (.52, -1.10), (.86, -1.72), (1.20, -2.60), (1.46, -3.55), (1.62, -4.45)], 8)
bell_of('Wide bell', [(p.x, p.y) for p in wide if p.y < -1.30], .010, m=niobium); bell_of('Short bell', [(p.x + .012, p.y) for p in wide if p.y > -1.38], .014)
for z, r in ((-1.34, .665), (-2.20, 1.065), (-3.10, 1.352), (-3.85, 1.525)): ring_pipe(z, r, .014 if z < -1.5 else .035, alu)
lathe('Chamber', [(.0005, .02), (.17, .02), (.25, -.03), (.25, -.44), (.21, -.62)], engine_metal, 56); ring_pipe(-.86, .40, .060, engine_metal)
block('Pump', (.30, .34, .62), engine_metal, r=.07, at=(.52, .06, -.30)); lathe('Pump drum', [(.0005, .10), (.17, .10), (.20, .04), (.20, -.34), (.14, -.42), (.0005, -.42)], engine_metal, 40, place=T((.60, -.22, -.08)))
sweep('Feed pipe', curve([(.55, .10, .55), (.56, .10, .20), (.54, .08, -.02)], 8), circle(.085, 20), engine_metal, up=(.1, .9, .1)); sweep('Feed pipe', curve([(.62, -.22, -.50), (.60, -.18, -.74), (.44, -.08, -.86)], 8), circle(.055, 18), engine_metal, up=(.1, .9, .1))
sweep('Exhaust pipe', curve([(.62, .16, -.55), (.80, .24, -.85), (.96, .28, -1.35), (1.06, .30, -1.72)], 8), circle(.080, 20), engine_metal, up=(.1, .9, .1))
for a in (100, 190, 280): q = turned('Z', a); rod('Steering arm', (.95, 0, .45), (.27, 0, -.40), .035, alu, 14, place=q); rod('Steering arm sleeve', (.80, 0, .325), (.52, 0, -.09), .055, titanium, 16, place=q)
for k in range(5): a = 60 * k + 95; cable([(.28 * math.cos(math.radians(a)), .28 * math.sin(math.radians(a)), -.12 - .05 * k), (.42 * math.cos(math.radians(a + 14)), .42 * math.sin(math.radians(a + 14)), .10), (.55 * math.cos(math.radians(a + 20)), .55 * math.sin(math.radians(a + 20)), .55)], .014)
