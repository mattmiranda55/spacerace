"""An airlock for the large ship, in the tank space between the crew cabin and the cargo bay: a round room with a hatch in its ceiling and one in its floor.
z = 0 is the bay's roof and the cabin's floor is at 2.9. Pictures: SET="SHOW = 'cut,inside'" art/on-mini.sh art/ship-bay/airlock.py art/shoot.py."""
exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), globals())
class Still:
    def __init__(self, seconds, how): self.how = how
STYLES = ('slim',)
for f_ in (HERE + 'float.py', OUT + 'jetpack.py'): exec(compile(open(f_).read(), f_, 'exec'), globals())
def still(keep):
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); return [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in RIG.children if o.type == 'MESH' and keep(o)]
drift().show(); FLOATING = still(lambda o: o not in JET); work().show(); WORKING = still(lambda o: o not in JET); Pose().show(); PACKS = still(lambda o: o in JET)

SCENE, KIND = 'Airlock', 'Airlock '
for f_ in ('kit', 'space'): exec(compile(open(CABIN + f_ + '.py').read(), f_, 'exec'), globals())
T, UP = Matrix.Translation, Matrix.Identity(4)
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
def library(name):
    global INTO
    INTO = bpy.data.collections.new(KIND + name); return INTO
def copy(of, place): o = bpy.data.objects.new(of.name + ' copy', None); o.instance_type = 'COLLECTION'; o.instance_collection = of; INTO.objects.link(o); o.matrix_world = place; return o
def person(name, parts):
    c = library(name); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in parts]; return c
FLOATER, WORKER, JETS = person('floater', FLOATING), person('worker', WORKING), person('jets', PACKS)

white = paint('panel', '#e6e4de', .5, grain=.12, grain_size=700, edge=.006, wear=.25); cutc = paint('cut wall', '#8d887e', .9, edge=0); quilt = paint('quilt', '#d0c9ba', .85, grain=.5, grain_size=1100, edge=0, wear=.25); rib = paint('rib', '#b4b7b6', .42, .35, grain=.1, grain_size=800, wear=.3); tread = paint('floor', '#4d5155', .7, .2, grain=.3, grain_size=900, edge=.006, wear=.3)
dark = paint('dark', '#1d1f23', .5); metal = paint('metal', '#a9a59d', .32, .9); gun = paint('dark metal', '#565b62', .45, .7); poppy = paint('poppy', '#d9481f', .45); hose = paint('hose', '#2a2c30', .6, edge=0); dial = paint('dial', '#efece4', .5, edge=0); glow = paint('lamp', '#fff6ea', glow=11.); low = paint('low lamp', '#fff1de', glow=4.); go = paint('green lamp', '#4fd07a', glow=5.); stop = paint('red lamp', '#ff3b20', glow=6.); clear = paint('glass', '#0b0e12', .05, edge=0)
R, LOW, HIGH, HOLE, CABIN_FLOOR = 1.25, .22, 2.30, .56, 2.90
def at(a, r, z=0.): return V((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z))
def on_wall(a, z, r=R): return frame(at(a, r, z), at(a, 1))
def arc(a0, a1, r, z, n=48): return [at(a0 + (a1 - a0) * k / n, r, z) for k in range(n + 1)]

def shell(cut):
    """The room's wall, the bay's roof and the cabin's floor. cut takes the near half away."""
    c = .16; bend = lambda cx, cz, a0: [(cx + c * math.cos(math.radians(a0 + 90 * k / 8)), cz + c * math.sin(math.radians(a0 + 90 * k / 8))) for k in range(9)]
    inner = [(HOLE, LOW)] + bend(R - c, LOW + c, -90) + bend(R - c, HIGH - c, 0) + [(HOLE, HIGH)]; outer = [(HOLE, HIGH + .09), (R + .09, HIGH + .09), (R + .09, LOW - .09), (HOLE, LOW - .09)]
    made = [lathe('Room', inner + outer, white, 128, closed=True), lathe('Bay roof', [(HOLE, 0), (4.62, 0), (4.62, .06), (HOLE + .05, .06), (HOLE + .05, LOW), (HOLE, LOW)], white, 128, closed=True),
        lathe('Cabin floor', [(HOLE, CABIN_FLOOR), (4.42, CABIN_FLOOR), (4.42, CABIN_FLOOR - .32), (HOLE + .05, CABIN_FLOOR - .32), (HOLE + .05, HIGH + .05), (HOLE, HIGH + .05)], tread, 128, closed=True), lathe('Room floor', [(HOLE + .03, LOW), (HOLE + .03, LOW + .015), (R - c - .02, LOW + .015), (R - c - .02, LOW)], tread, 128, closed=True),
        lathe('Bay wall', [(4.62, 0), (4.62, -5.5), (4.80, -5.5), (4.80, CABIN_FLOOR + 1), (4.62, CABIN_FLOOR + 1)], white, 128, closed=True)]
    if cut:
        for o in made: carve(o, [block('Cut', (12, 24, 24), cutc, at=(6.0, 0, 0))])
piece('shell'); shell(False)
piece('shell cut'); shell(True)

def pad(a, half, z0, z1, r=R, thick=.055, inward=1):
    """A stitched cushion on the wall."""
    nx, nz = max(12, int(half * 3)), max(10, int((z1 - z0) / .018)); wide = math.radians(2 * half) * r; tall = z1 - z0; cx, cz = max(1, round(wide / .19)), max(1, round(tall / .21)); v = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            q, t = i / nx, j / nz; e = min(1, min(q, 1 - q) * wide / .05, min(t, 1 - t) * tall / .05); u, w = q * cx % 1, t * cz % 1; d = min(min(u, 1 - u) * wide / cx, min(w, 1 - w) * tall / cz); v.append(at(a - half + 2 * half * q, r - .003 - thick * math.sqrt(1 - (1 - e) ** 2) * (.45 + .55 * min(1, d / .07) ** .6), z0 + tall * t))
    o = thing('Cushion', v, [(j * (nx + 1) + i, (j + 1) * (nx + 1) + i, (j + 1) * (nx + 1) + i + 1, j * (nx + 1) + i + 1) for j in range(nz) for i in range(nx)], quilt, smooth=80)
    if o.data.polygons[0].normal.dot(at(a, 1)) > 0: o.data.flip_normals()
def handhold(p, long):
    sweep('Handhold', rounded([(-long / 2, 0, 0), (-long / 2, -.085, 0), (long / 2, -.085, 0), (long / 2, 0, 0)], .03, 6, False), round_rect(.036, .022, .008), poppy, place=p)
    for x in (-long / 2, long / 2): block('Handhold foot', (.06, .012, .06), metal, place=p, at=(x, -.004, 0), r=.004)
def gauge(p, r, turn, red=()):
    """A dial facing the room. turn is where its hand points, in degrees from straight up."""
    q = p @ turned('X', 90); lathe('Gauge', [(r * 1.14, 0), (r * 1.14, .020), (r, .026), (r, .012), (.0005, .012)], gun, 48, place=q); lathe('Gauge face', [(r * .99, .0135), (.0005, .0135)], dial, 48, place=q)
    for i in range(11): block('Gauge tick', (.004, r * (.20 if i % 5 == 0 else .12), .002), poppy if i in red else dark, place=q @ turned('Z', 135 - 27 * i), at=(0, r * .82, .0145))
    block('Gauge hand', (r * .07, r * .80, .003), poppy, place=q @ turned('Z', -turn), at=(0, r * .30, .018)); lathe('Gauge hub', [(r * .10, .014), (r * .10, .022), (.0005, .023)], dark, 20, place=q)

piece('room'); LAMPS = []
for k in range(12):
    a = 30 * k + 15
    if a in (165, 195): continue
    pad(a, 13.2, LOW + .20, 1.24); pad(a, 13.2, 1.28, HIGH - .20)
for k in range(12):
    if k != 6: sweep('Room rib', [at(30 * k, R - .025, LOW + .16), at(30 * k, R - .025, HIGH - .16)], round_rect(.055, .055, .012, 3), rib, up=at(30 * k, 1))
sweep('Room lamp', arc(0, 360, .92, HIGH - .012)[:-1], round_rect(.055, .02, .006), glow, closed=True); sweep('Room lamp box', arc(0, 360, .92, HIGH - .002)[:-1], round_rect(.105, .03, .008), dark, closed=True); sweep('Floor lamp', arc(0, 360, R - .125, LOW + .036)[:-1], round_rect(.02, .015, .005), low, closed=True)
for a in (30, 150, 210, 330): handhold(on_wall(a, 1.25, R - .045) @ turned('Y', 90), .95)
for z, c in ((HIGH, -1), (LOW, 1)):  # A thick ring round each hatch, with its seal and its bolts.
    lathe('Hatch ring', [(HOLE - .002, z + c * .002), (HOLE - .002, z + c * .03), (HOLE + .02, z + c * .04), (HOLE + .12, z + c * .04), (HOLE + .14, z + c * .025), (HOLE + .14, z)], gun, 96)
    for k in range(24): q = T(at(15 * k + 7.5, HOLE + .095, z + c * .04)); lathe('Ring bolt', [(.010, 0), (.010, .007), (.0005, .009)], metal, 6, place=q if c > 0 else q @ turned('X', 180))
lathe('Collar', [(HOLE - .004, HIGH), (HOLE - .004, CABIN_FLOOR)], white, 96); lathe('Collar', [(HOLE - .004, 0), (HOLE - .004, LOW)], white, 96); lathe('Bay lip', [(HOLE, 0), (HOLE, -.04), (HOLE + .02, -.05), (HOLE + .10, -.05), (HOLE + .12, 0)], poppy, 96)
for y in (-.10, -.34): block('Cabin step', (.42, .09, .025), gun, at=(0, .46, CABIN_FLOOR + y), r=.006)

# The panel: how much air there is, and the valves that let it out and back in.
P = on_wall(180, 1.36, R - .10); block('Panel', (.66, .10, .80), white, place=P, r=.02); block('Panel face', (.60, .012, .74), dark, place=P, r=.004, at=(0, -.052, 0)); q = P @ T((0, -.058, 0))
gauge(q @ T((0, 0, .185)), .125, -128, (0, 1)); gauge(q @ T((-.215, 0, -.03)), .052, 60, (0, 1)); gauge(q @ T((.215, 0, -.03)), .052, 25, (0, 1))
for x, m in ((-.215, go), (.215, stop)): lathe('Lamp bezel', [(.034, 0), (.034, .010), (.026, .014), (.026, .008)], gun, 32, place=q @ T((x, 0, .235)) @ turned('X', 90)); lathe('Signal', [(.026, .009), (.018, .016), (.0005, .019)], m, 32, place=q @ T((x, 0, .235)) @ turned('X', 90))
lathe('Valve plate', [(.095, 0), (.095, .008), (.0005, .008)], metal, 48, place=q @ T((0, 0, -.115)) @ turned('X', 90)); lathe('Valve hub', [(.034, .008), (.030, .035), (.0005, .037)], gun, 32, place=q @ T((0, 0, -.115)) @ turned('X', 90)); sweep('Valve lever', [q @ V((0, -.03, -.115)), q @ V((.055, -.045, -.060)), q @ V((.100, -.050, -.015))], round_rect(.026, .016, .006), poppy, up=(1, 0, 0))
for i in range(5): x = -.20 + .10 * i; block('Switch plate', (.055, .006, .085), gun, place=q, at=(x, -.001, -.285), r=.003); rod('Switch', q @ V((x, -.003, -.285)), q @ V((x, -.040, -.285 + (.018 if i % 2 else -.018))), .007, metal if i else poppy, 12)
for x in (-.36, .36):
    y_ = -.015; rod('Air pipe', P @ V((x, y_, .72)), P @ V((x, y_, -.92)), .024, metal, 20); [block('Pipe clamp', (.075, .06, .035), gun, place=P, at=(x, y_, z), r=.006) for z in (.50, 0, -.60)]
    lathe('Pipe valve', [(.036, -.05), (.036, .05), (.0005, .05)], gun, 24, place=P @ T((x, y_, .27))); w = P @ T((x, -.095, .27)) @ turned('X', 90); lathe('Pipe wheel hub', [(.012, -.07), (.012, .010), (.0005, .012)], metal, 16, place=w); sweep('Pipe wheel', [(.052 * math.cos(2 * math.pi * k / 32), .052 * math.sin(2 * math.pi * k / 32), 0) for k in range(32)], circle(.009, 12), poppy, closed=True, place=w); [rod('Pipe spoke', (0, 0, 0), (.052 * math.cos(c), .052 * math.sin(c), 0), .005, metal, 8, place=w) for c in (0, 2.09, 4.19)]
for a in (135, 225):  # A coiled hose for each suit, for air and power while it waits.
    q = on_wall(a, 1.42, R - .065); block('Hose hook', (.09, .075, .05), gun, place=q, at=(0, -.03, .115), r=.008); turns_ = [q @ V((.125 * math.cos(t), -.030 - .012 * t / 2.1, -.03 + .150 * math.sin(t))) for t in [2 * math.pi * k / 40 + math.pi / 2 for k in range(141)]]; sweep('Suit hose', turns_, circle(.0145, 12), hose, up=at(a, 1)); e = turns_[-1]; lathe('Hose end', [(.018, -.03), (.022, -.028), (.022, .03), (.017, .034), (.0005, .034)], metal, 24, place=T(e) @ turned('X', 90))

# The two hatches are the same. Air pushes them shut: each opens into the side that has it.
HATCH_ = library('hatch'); r_ = .625
lathe('Hatch body', [(.13, .012), (.50, .012), (.545, .030), (r_, .030), (r_ + .004, .040), (r_ + .004, .085), (r_ - .008, .098), (.545, .098), (.505, .055), (.20, .055), (.18, .095), (.13, .095)], white, 128, closed=True); lathe('Hatch seal', [(.575, .006), (.600, .006), (.605, .032), (.570, .032)], dark, 128, closed=True)
for k in range(8): a = 45 * k + 22.5; sweep('Hatch rib', [at(a, .19, .073), at(a, .55, .073)], round_rect(.030, .050, .006), white)
lathe('Hatch port', [(.128, .0), (.150, .0), (.150, .110), (.140, .118), (.120, .118), (.112, .108), (.112, .010)], gun, 64, closed=True); lathe('Hatch glass', [(.116, .060), (.0005, .060)], clear, 48)
sweep('Hatch wheel', arc(0, 360, .235, .175, 64)[:-1], circle(.0155, 14), poppy, closed=True)
for k in range(4): a = 90 * k; sweep('Hatch spoke', [at(a, .150, .100), at(a, .172, .130), at(a, .222, .170)], circle(.010, 10), metal)
lathe('Hatch gear', [(.153, .098), (.178, .098), (.178, .125), (.153, .125)], gun, 64, closed=True)
for k in range(8): a = 45 * k; rod('Hatch rod', at(a, .175, .112), at(a, .585, .112), .0095, metal, 12); block('Hatch guide', (.050, .060, .045), gun, place=turned('Z', a), at=(.535, 0, .108), r=.007); block('Hatch dog', (.062, .042, .026), metal, place=turned('Z', a), at=(.612, 0, .112), r=.006)
for a in (112.5, 292.5): sweep('Hatch pull', [turned('Z', a) @ V(p) for p in rounded([(.36, -.09, .06), (.36, -.09, .125), (.36, .09, .125), (.36, .09, .06)], .025, 6, False)], circle(.0105, 12), poppy, up=at(a, 1))
lathe('Hatch plate', [(.20, .012), (.20, .002), (.215, -.002), (.43, -.002), (.445, .002), (.445, .012)], tread, 96)
for k in range(16): lathe('Plate bolt', [(.009, -.002), (.009, -.007), (.0005, -.009)], metal, 6, place=T(at(22.5 * k + 11.25, .475, .014)))
lathe('Crank hub', [(.044, 0), (.044, -.022), (.034, -.030), (.0005, -.030)], gun, 32, place=T((0, -.315, 0))); sweep('Crank', [(0, -.315, -.034), (.075, -.300, -.038), (.150, -.285, -.038)], round_rect(.034, .016, .006), poppy); rod('Crank knob', (.150, -.285, -.036), (.150, -.285, -.085), .015, dark, 20)
for k in (-1, 1): sweep('Hatch rail', rounded([V((k * .335, -.14, .0)), V((k * .335, -.14, -.065)), V((k * .335, .14, -.065)), V((k * .335, .14, .0))], .025, 6, False), circle(.0105, 12), poppy, up=(1, 0, 0))
block('Hinge leaf', (.11, .13, .030), gun, at=(0, r_ + .055, .062), r=.006); PIN = V((0, r_ + .115, .062)); rod('Hinge pin', PIN + V((-.13, 0, 0)), PIN + V((.13, 0, 0)), .017, metal)
def hatch(z, open_): return T((0, 0, z)) @ T(PIN) @ turned('X', -open_) @ T(-PIN)
piece('hatches'); copy(HATCH_, hatch(LOW + .035, 97)); copy(HATCH_, hatch(CABIN_FLOOR + .01, 0))
for x in (-.095, .095): block('Hinge foot', (.045, .09, .10), gun, at=(x, PIN.y, LOW + .06), r=.008); block('Hinge foot', (.045, .09, .06), gun, at=(x, PIN.y, CABIN_FLOOR + .05), r=.008)

# In the bay: a ladder's end, and a jet pack hanging on each side, ready to back into.
piece('bay')
for a in range(0, 360, 30): pad(a + 15, 13.6, -2.4, -.12, 4.62, .05); pad(a + 15, 13.6, -4.9, -2.55, 4.62, .05); sweep('Bay rib', [at(a, 4.57, 0), at(a, 4.57, -5.5)], round_rect(.10, .10, .02, 3), rib, up=at(a, 1))
sweep('Bay lamp', arc(0, 360, 2.9, -.05, 96)[:-1], round_rect(.12, .04, .01), glow, closed=True); sweep('Bay lamp box', arc(0, 360, 2.9, -.02, 96)[:-1], round_rect(.22, .05, .01), dark, closed=True)
HANG = -2.02
for x in (-1.32, 1.32):
    q = T((x, .30, HANG)); copy(JETS, q)
    for k in (-1, 1): block('Hanger', (.034, .05, 1.10), gun, place=q, at=(k * .262, .462, 1.47), r=.006); block('Hanger foot', (.10, .14, .025), metal, place=q, at=(k * .262, .462, -HANG - .012), r=.004); [block('Hanger clamp', (.050, .075, .060), poppy, place=q, at=(k * .262, .470, z), r=.008) for z in (1.42, 1.18)]
piece('ladder')
for x in (-.24, .24): rod('Ladder side', (x, .40, -5.5), (x, .40, -.02), .028, poppy, 16)
for k in range(18): rod('Ladder step', (-.24, .40, -.30 * (k + 1)), (.24, .40, -.30 * (k + 1)), .017, rib, 10)
piece('people inside'); copy(WORKER, T((-.12, -.62, .30)) @ turned('Z', -112))
piece('people cut'); copy(FLOATER, T((.10, -.18, .22)) @ turned('Z', 52))
piece('people leaving'); copy(FLOATER, T((.02, -.05, -1.05)) @ turned('Z', 18))

plain_ = bpy.data.worlds.new('Airlock plain'); plain_.use_nodes = True; b_ = next(n for n in plain_.node_tree.nodes if n.type == 'BACKGROUND'); b_.inputs[0].default_value = linear('#c9d3da'); b_.inputs[1].default_value = .75
VIEWS = {  # Eye, target, lens, exposure, shape, whether it's cut open, and who is there.
    'cut': ((9.5, -1.6, 1.15), (0, 0, .98), 72, .6, (5, 4), True, 'cut'), 'inside': ((1.02, -.50, 1.86), (-.75, .16, 1.00), 15, .55, (16, 11), False, 'inside'), 'panel': ((.55, -.62, 1.55), (-1.2, .06, 1.30), 19, .5, (16, 11), False, None),
    'from the bay': ((.75, -2.9, -2.75), (0, .15, -.45), 21, .65, (16, 11), False, 'leaving')}
def shoot(view, wide=1200, samples=48):
    import os
    os.makedirs(ROOT + 'out/airlock', exist_ok=True); eye, to, lens_, bright, (a, b), cut, who = VIEWS[view]; s.camera = camera(view, eye, to, lens_)
    bpy.data.collections[KIND + 'shell'].hide_render = cut; bpy.data.collections[KIND + 'shell cut'].hide_render = not cut; s.world = plain_; bpy.data.objects['Cabin sun'].hide_render = True
    for n in ('inside', 'cut', 'leaving'): bpy.data.collections[KIND + 'people ' + n].hide_render = n != who
    for n in ('room',):  # What hangs on the near side of the wall goes too.
        for o in bpy.data.collections[KIND + n].objects: q = [o.matrix_world @ V(k) for k in o.bound_box]; o.hide_render = cut and sum(p.x for p in q) / 8 > .12
    for o in bpy.data.collections[KIND + 'bay'].objects: q = [o.matrix_world @ V(k) for k in o.bound_box]; o.hide_render = cut and o.type == 'MESH' and max(p.x for p in q) > .05
    if cut:
        for o in bpy.data.collections[KIND + 'bay'].objects:
            if o.location.x > .5: o.hide_render = True
    s.view_settings.exposure = bright; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * b // a, 100; s.cycles.samples = samples; s.render.filepath = ROOT + 'out/airlock/' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view, flush=True)
