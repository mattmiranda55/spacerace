"""The crew's way from the red tower into the large ship: the lift's top stop, a landing, and a covered walkway that ends in a round room at the ship's door. It's the small crew tower's walkway, made longer.
Run it with art/on-mini.sh art/satellites/build.py art/ship-cabin/build.py art/tower/walkway.py art/shoot.py. The rocket stands on x = 0, y = 0 with its heat shield toward the tower, which is on +x, so the walkway passes beside the ship to its other side."""
import os
CABIN, ROCKETS, SMALL_TOWER, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/crew-tower/', ROOT + 'art/tower/'
KIT = [CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ROCKETS + 'common', ROCKETS + 'large/steel']
people_ = PEOPLE['stand']; asked_ = globals().get('WIDE', 1000)  # pad.py has a WIDE of its own.
if 'Cabin window glass' not in bpy.data.materials: clear_ = glass_.copy(); clear_.name = 'Cabin window glass'  # The small capsule's outside has it, which isn't built here.

SCENE, KIND, R, GROUND = 'Large rocket', 'Large ', 5.0, -16.0
run_all(KIT + [ROCKETS + 'shapes'] + [ROCKETS + 'large/' + p for p in ('engines', 'gear', 'lifter')])
rocket_ = library('boarding rocket'); copy(lift_down, UP); lifter_ship_at(T((0, 0, LIFT_TOP)), boarding=True)
SCENE, KIND = 'Catch tower', 'Tower '
run_all(KIT + [ROCKETS + 'shapes', ROCKETS + 'ground', HERE + 'steelwork', HERE + 'gantry', HERE + 'grip', HERE + 'pad'])
far_ = library('distance'); lathe('Far field', [(60000, GROUND - .5), (.0005, GROUND - .5)], grass, 96)
tower_ = work_the_tower('tower for the crew', 19, 66, 0); LIFT_X, FACE, COLUMN = shaft[0], -HALF, X - HALF

# The walkway in its own place, like the small one: its floor is z = 0, it runs along x, and the ship's side is where the capsule would be.
SCENE, KIND, HIGHER = 'Boarding', 'Boarding ', 0.
SHIP_R, DOOR_TURN, REACH_ = 4.83, -24.375 - 90, 7.30  # The ship's skin, where its door is seen from the tower, and how far the round room's middle is from the ship's.
POD, POD_R, ROOM_R = 4.75, 2.05, 1.72; HALL0, HALL1, BAYS = 6.85, 6.85 + 9 * 2.0875, 9; TRUSS0, TRUSSES = 5.4, 14
DOOR_AT = DOOR_TURN + 180
ROOM = dict(ports=(149, 208, 270, 312), gaps=((93, 332),), benches=((136, 162), (198, 328)), board=180, gear=117, stripes=((94, 322),), marks=(180, 239))
def skin_x(y, z): return POD - REACH_ + math.sqrt(SHIP_R ** 2 - y * y)
run_all(KIT + [HERE + 'steelwork', SMALL_TOWER + 'paint', SMALL_TOWER + 'hall', SMALL_TOWER + 'pod', SMALL_TOWER + 'lift'])
parts_ = [bpy.data.collections[KIND + n] for n in ('hall outside', 'hall truss', 'hall inside', 'pod', 'pod inside', 'hood')]
for c in parts_: scene().collection.children.unlink(c)
MIDDLE = V((REACH_ * math.cos(math.radians(DOOR_TURN)), REACH_ * math.sin(math.radians(DOOR_TURN)), CREW)); ARM = T(MIDDLE - V((POD, 0, 0)))  # The round room's middle, and where that puts the rest.
END = (ARM @ V((HALL1, 0, 0))).x; SIDE_Y = MIDDLE.y; PIN_AT = V((END + .80, SIDE_Y - 2.62, CREW))

arm_ = library('arm')
for c in parts_: copy(c, ARM)
hx, hy = HALL1 + .80, -2.62
block('Bridge', (1.10, 1.56, .07), mat_black, at=(HALL1 + .51, 0, -.036), place=ARM)
for s in (-1, 1): block('Bridge side', (.98, .05, 1.0), cream, at=(HALL1 + .56, s * .80, .47), r=.02, place=ARM); block('Bridge stripe', (.985, .054, .16), poppy, at=(HALL1 + .56, s * .80, .71), place=ARM); rod('Bridge rail', (HALL1 + .08, s * .80, 1.02), (HALL1 + 1.04, s * .80, 1.02), .026, brass, 12, place=ARM)
def arm_beam(a, b, w): beam(ARM @ V(a), ARM @ V(b), w, poppy)
for z in (-2.75, -.52, 2.55):
    lathe('Hinge ring', [(.24, z - .16), (.24, z + .16), (.15, z + .16), (.15, z - .16)], mount_gray, 40, place=ARM @ T((hx, hy, 0)), closed=True); arm_beam((hx, hy, z), (TRUSS1 if z < 0 else HALL1 - .1, -.74 if z < 0 else -1.15, z), .20)
for s in (-1, 1): arm_beam((TRUSS1, s * .74, DEEP), (TRUSS1, s * .74, -.52), .16)
arm_beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, DEEP), .16); arm_beam((TRUSS1, -.74, DEEP), (TRUSS1, .74, -.52), .10)
lathe('Turning gear', [(.15, -1.72), (.62, -1.72), (.62, -1.52), (.15, -1.52)], chrome, 72, place=ARM @ T((hx, hy, 0)), closed=True); arm_beam((hx, hy, -1.62), (HALL1 - .2, -.74, -1.62), .16)
def swung(by): return T(PIN_AT) @ turned('Z', by) @ T(-PIN_AT)  # It turns away from the ship and out beside the tower.
AWAY = 105

# What stays on the tower: the landing outside its open side, and the lift's top stop. Heights are from the walkway's floor.
stays = library('landing'); L0, L1, Y0, Y1, LANE = END + 1.075, 24.65, SIDE_Y - 1.45, SIDE_Y + 1.45, 21.75; LIFT_FACE = -1.56
def guard(a, b):
    """A cream panel with a stripe and a brass rail between two spots."""
    a, b = V((*a, 0)), V((*b, 0)); d = b - a; q = T((a + b) / 2) @ turned('Z', math.degrees(math.atan2(d.y, d.x))); n = d.length; block('Guard', (n, .05, 1.0), cream, place=q, at=(0, 0, .47), r=.02); block('Guard stripe', (n - .03, .054, .16), poppy, place=q, at=(0, 0, .71)); block('Guard line', (n - .03, .054, .035), navy, place=q, at=(0, 0, .57)); rod('Guard rail', a + V((0, 0, 1.02)), b + V((0, 0, 1.02)), .026, brass, 12)
def slab_(x0, x1, y0, y1, z, tall): return ((x0 + x1) / 2, (y0 + y1) / 2, z, x1 - x0, y1 - y0, tall)
boxes('Landing floor', [slab_(L0, L1, Y0, Y1, -.03, .06), slab_(LANE, L1, Y1, LIFT_FACE + .02, -.03, .06)], mat_black); boxes('Landing inlay', [slab_(L0, L1 - .12, Y0 + .12, Y0 + .14, .002, .006), slab_(L0, LANE + .12, Y1 - .14, Y1 - .12, .002, .006), slab_(LANE + .12, LANE + .14, Y1 - .14, LIFT_FACE, .002, .006), slab_(L1 - .14, L1 - .12, Y0 + .12, LIFT_FACE, .002, .006)], brass)
for a, b in (((L0, Y0), (L1, Y0)), ((L1, Y0), (L1, LIFT_FACE + .1)), ((L0, Y1), (LANE, Y1)), ((LANE, Y1), (LANE, LIFT_FACE + .1))): guard(a, b)
for x in (L0 + .15, LANE + .1, L1 - .15): beam((x, FACE, -.20), (x, Y0, -.20), .20, poppy)
for y in (Y0 + .1, Y1 - .1): beam((L0 + .05, y, -.20), (L1 - .05, y, -.20), .20, poppy)
beam((L0 + .15, FACE - .2, -1.35), (L0 + .15, Y0 + .7, -.30), .16, poppy); beam((X + HALF, FACE, -.20), (L1 - .1, Y0 + .1, -.20), .20, poppy); boxes('Lane beams', [slab_(x - .08, x + .08, FACE, LIFT_FACE, -.16, .20) for x in (LANE + .1, L1 - .1)], poppy)
CAN = (L0 + .06, L1 + .25, Y0 - .20, Y1 + .22); xm, ym = (CAN[0] + CAN[1]) / 2, (CAN[2] + CAN[3]) / 2; roof_ = oval(CAN[1] - CAN[0], CAN[3] - CAN[2], .4, 8); n = len(roof_)
thing('Canopy', [(xm + x, ym + y, z) for z in (2.98, 3.14) for x, y in roof_], [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)], cream, smooth=30); sweep('Canopy band', [V((xm + x * 1.003, ym + y * 1.003, 3.06)) for x, y in roof_], round_rect(.02, .09, .004), poppy, closed=True)
for x, y in ((L0 + .12, Y0), (L1, Y0), (L1, Y1), (LANE, Y1)): rod('Canopy post', (x, y, 0), (x, y, 2.99), .040, cream, 16)
for x, y in ((L0 + 1.4, ym), (L1 - 1.4, ym)): lathe('Canopy lamp rim', [(.31, 2.98), (.30, 2.945), (.28, 2.938), (.26, 2.95), (.26, 2.98)], brass, 64, place=T((x, y, 0))); lathe('Canopy lamp', [(.27, 2.965), (.0005, 2.94)], glow_soft, 64, place=T((x, y, 0)))
stop = T((LIFT_X, LIFT_FACE - (FX - .05), 0)) @ turned('Z', 90); copy(front, stop); copy(cab, stop); sx = 1.45
boxes('Shaft wall', [(LIFT_X, sx - .05, 1.45, 2 * sx, .10, 3.1), (LIFT_X - sx + .05, 0, 1.45, .10, 2 * sx, 3.1), (LIFT_X + sx - .05, 0, 1.45, .10, 2 * sx, 3.1)], cream)
px, py = PIN_AT.x, PIN_AT.y; rod('Hinge', (px, py, -3.2), (px, py, 3.35), .15, chrome, 32)
for z in (-2.75, -.52, 2.55): lathe('Hinge lug', [(.24, z + .18), (.24, z + .40), (.15, z + .40), (.15, z + .18)], mount_gray, 40, place=T((px, py, 0)), closed=True); beam((px, py, z + .29), (COLUMN - .15, FACE - .25, z + .29), .20, mount_gray)
block('Turning motor', (.50, .42, .62), mount_gray, at=(px + .90, py + .25, -1.62), r=.05); beam((px + .90, py + .25, -.23), (px + .90, py + .25, -1.4), .14, mount_gray); beam((px + .90, py + .17, -.23), (px + .06, py + 1.6, -.23), .14, mount_gray)

piece('rocket'); copy(rocket_, turned('Z', -90))
SHUT = ('hull cut side', 'hull cut low', 'hull cut high', 'way in shut')
piece('cabin')
for c in bpy.data.scenes['Ship cabin'].collection.children:
    if c.name.startswith('Ship ') and c.name[5:] not in SHUT: copy(c, turned('Z', -90) @ T((0, 0, CREW)))
bpy.data.collections['Ship way in open'].hide_render = False
piece('tower'); copy(tower_, UP); copy(pad, UP); copy(stays, T((0, 0, CREW)))
piece('ground'); copy(land, Matrix.Diagonal((1.8, 1.8, 1., 1.))); copy(far_, UP)
piece('arm here'); copy(arm_, UP)
piece('arm away'); copy(arm_, swung(AWAY))
piece('people'); saved = ROOT + 'out/crew-tower/people.blend'; walker = people_
if os.path.exists(saved):
    with bpy.data.libraries.load(saved) as (has, wants): wants.collections = [n for n in has.collections if n == 'Person walk']
    walker = wants.collections[0]
copy(people_, T(MIDDLE + V((.62, -.86, 0))) @ turned('Z', 160)); copy(walker, ARM @ T((HALL0 + 5.2, .12, 0)) @ turned('Z', -90)); copy(walker, T((20.6, SIDE_Y + .1, CREW)) @ turned('Z', -90))

s_ = scene(); c_ = s_.cycles; c_.max_bounces = 10; c_.transparent_max_bounces = 24
sky = bpy.data.worlds.new('Boarding day'); sky.use_nodes = True; t = sky.node_tree; t.nodes.clear(); air = t.nodes.new('ShaderNodeTexSky'); air.sky_type = 'MULTIPLE_SCATTERING'; air.sun_disc = False; air.sun_elevation = math.radians(28); air.sun_rotation = math.radians(218)
light_ = t.nodes.new('ShaderNodeBackground'); light_.inputs['Strength'].default_value = .11; t.links.new(air.outputs[0], light_.inputs[0]); t.links.new(light_.outputs[0], t.nodes.new('ShaderNodeOutputWorld').inputs[0]); s_.world = sky
o = bpy.data.objects['Cabin sun']; o.hide_render = False; o.data.energy = 4.2; o.rotation_euler = V((-.50, -.74, .45)).to_track_quat('Z', 'Y').to_euler()
if o.name not in s_.objects: s_.collection.objects.link(o)
way = V((math.cos(math.radians(DOOR_TURN)), math.sin(math.radians(DOOR_TURN)), 0)); across_ = V((-way.y, way.x, 0)); EYE = CREW + 1.64
def beside(out_, side, z): p = way * out_ + across_ * side; return (p.x, p.y, CREW + z)
VIEWS = {  # Where the eye is, what it looks at, the lens, the exposure, the picture's shape, and whether the walkway is swung away.
    'whole': ((-66, -150, 8), (7, 0, 42), 45, .3, (4, 5), 0), 'arm': ((-15, -33, 86), (7, -5, 80.6), 32, .3, (16, 10), 0), 'from above': ((-13, -20, 96), (4.5, -4.5, 79.5), 27, .3, (16, 10), 0), 'away': ((-22, -50, 93), (9, -10, 79), 34, .3, (16, 10), 1),
    'landing': ((24.2, SIDE_Y + .55, EYE), (18.5, SIDE_Y - .15, CREW + 1.35), 19, .5, (16, 10), 0), 'lift': ((19.6, SIDE_Y - .9, EYE), (22.9, -1.6, CREW + 1.35), 18, .5, (16, 10), 0), 'hall': (tuple(ARM @ V((HALL1 + .1, .10, 1.64))), tuple(ARM @ V((HALL0, -.02, 1.36))), 21, .5, (16, 10), 0),
    'room': (tuple(MIDDLE + V((-1.22, -.86, 1.64))), tuple(MIDDLE + V((1.30, .95, 1.20))), 14, 1.0, (16, 10), 0), 'door': (beside(8.35, -.25, 1.62), beside(0, .15, 1.45), 19, 1.0, (16, 10), 0), 'inside': (beside(1.15, 1.05, 1.62), beside(5.2, -.45, 1.20), 15, 1.2, (16, 10), 0),
}
WIDE = asked_
def shoot(view, wide=1400, samples=48):
    global s
    s = s_; os.makedirs(ROOT + 'out/ship-cabin', exist_ok=True); eye, to, lens_, bright, (a, b), away_ = VIEWS[view]; o = s_.camera = camera(view, eye, to, lens_); o.data.clip_start, o.data.clip_end = .03, 100000
    for n, off in (('arm here', away_), ('arm away', not away_), ('people', away_)): bpy.data.collections[KIND + n].hide_render = bool(off)
    c_.samples = samples; s_.render.resolution_x, s_.render.resolution_y, s_.render.resolution_percentage = wide, wide * b // a, 100; s_.view_settings.exposure = bright; s_.render.filepath = ROOT + 'out/ship-cabin/way ' + view + '.png'; bpy.ops.render.render(write_still=True, scene=s_.name); print('rendered', view, flush=True)
