"""An airlock for the large ship, in the tank space between the crew cabin and the cargo bay: a round room with a hatch in its ceiling and one in its floor.
z = 0 is the bay's roof and the cabin's floor is at 2.9. Pictures: SET="SHOW = 'cut,inside'" art/on-mini.sh art/ship-bay/airlock.py art/shoot.py."""
exec(compile(open(ROOT + 'art/astronaut/spacewalk/build.py').read(), 'build.py', 'exec'), globals())
class Still:
    def __init__(self, seconds, how): self.how = how
STYLES = ('shell',)
for f_ in (HERE + 'float.py', OUT + 'jetpack.py'): exec(compile(open(f_).read(), f_, 'exec'), globals())
def still(keep):
    bpy.context.view_layer.update(); g = bpy.context.evaluated_depsgraph_get(); return [(o.name, bpy.data.meshes.new_from_object(o.evaluated_get(g), depsgraph=g)) for o in RIG.children if o.type == 'MESH' and keep(o)]
drift().show(); FLOATING = still(lambda o: o not in JET); work().show(); WORKING = still(lambda o: o not in JET); Pose().show(); PACKS = still(lambda o: o in JET)

exec(compile(open(ROOT + 'art/ship-bay/room.py').read(), 'room.py', 'exec'), globals())
exec(compile(open(CABIN + 'space.py').read(), 'space', 'exec'), globals())
T = Matrix.Translation
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
def copy(of, place): o = bpy.data.objects.new(of.name + ' copy', None); o.instance_type = 'COLLECTION'; o.instance_collection = of; INTO.objects.link(o); o.matrix_world = place; return o
def person(name, parts):
    c = library(name); [c.objects.link(bpy.data.objects.new(n, m)) for n, m in parts]; return c
FLOATER, WORKER, JETS = person('floater', FLOATING), person('worker', WORKING), person('jets', PACKS)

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
