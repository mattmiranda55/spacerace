"""The station in parts that each go up on one rocket, packed and open. Run after parts.py.
A part stands on its first port, at z = 0, and leaves along z. PORTS has every place another part can join, each with z pointing out of it. Every port is the same, and the small capsule's fits it."""
import bmesh
PORTS, PARTS = {}, {}
SIDE, TRUSS_SIDE, BAY = 2.40, 1.00, 5.10  # How far a middle room's and a truss's side ports are from its middle, and how far apart two are along a truss, so wings fit next to each other.

def mouth(q, deep=.36, r=.94):
    """A port, with its hatch shut. It faces -z and the part is behind it."""
    lathe('Port ring', [(.53, .34), (.53, .06), (.56, .0), (.74, .0), (.76, .02), (.76, .16), (.72, .20), (.72, .34)], steel, 128, place=q); ring('Port seal', .60, -.006, .012, .05, wire, q); ring('Port band', .715, .215, .05, .02, poppy, q)
    lathe('Port flange', [(.53, .28), (r - .03, .28), (r, .31), (r, deep), (.53, deep)], frame_, 128, place=q)
    lathe('Port hatch', [(.53, .25), (.50, .24), (.46, .27), (.18, .25), (.165, .235), (.14, .235), (.135, .26)], white, 96, place=q); lathe('Port hatch glass', [(.135, .255), (.0005, .255)], lens, 40, place=q)
    for k in range(12): block('Port hook', (.05, .05, .05), frame_, place=q @ turned('Z', 30 * k), at=(.775, 0, .08), r=.006)
    for k in range(6): block('Port latch', (.09, .045, .03), gray, place=q @ turned('Z', 60 * k + 30), at=(.42, 0, .245), r=.008)
def grip(q):
    """A post for the robot arm to hold, facing z."""
    lathe('Grip foot', [(.15, 0), (.15, .03), (.12, .045), (.05, .05)], poppy, 40, place=q); lathe('Grip', [(.04, .04), (.04, .17), (.075, .19), (.075, .235), (.06, .25), (.0005, .25)], steel, 32, place=q)
def out_of(z, a, r): return T((0, 0, z)) @ turned('Z', a) @ turned('Y', 90) @ T((0, 0, r))  # A side port's place.
FLIP = turned('X', 180)
def part(name, ports, build):
    """Packed the way it's launched, and open if that's different."""
    PORTS[name] = [FLIP] + ports; PARTS[name] = {}
    for state in ('packed', 'open'):
        PARTS[name][state] = library(name + ' ' + state); build(state == 'open')
        for p in PORTS[name]: mouth(p @ FLIP, .80 if name == 'node' and p not in (FLIP, ports[0]) else .36)
def same(name, ports, build):
    """A part that doesn't fold."""
    PORTS[name] = [FLIP] + ports; c = library(name); build(); PARTS[name] = {'packed': c, 'open': c}
    for k, p in enumerate(PORTS[name]): mouth(p @ FLIP, .80 if name == 'node' and k > 1 else .36)

def open_up(ways):
    """Cuts ways through everything that's there so far. Each is a place, how wide the way is, and from where to where along z."""
    own = bpy.context.scene.collection; own.children.link(INTO)  # Blender only cuts what's in the scene.
    for p, wide, a, b in ways:
        for o in list(INTO.objects):
            if o.type != 'MESH': continue
            at = [p.inverted() @ o.matrix_basis @ V(c) for c in o.bound_box]; low, high = ([f(c[i] for c in at) for i in range(3)] for f in (min, max))
            if max(low[0], low[1]) < wide and min(high[0], high[1]) > -wide and low[2] < b and high[2] > a: carve(o, [lathe('Hole', [(wide, a), (wide, b)], frame_, 64, place=p, caps=True)])
            else: continue
            # A wall that's only a sheet keeps the ends of what it was cut with.
            to = p.inverted() @ o.matrix_basis; b_ = bmesh.new(); b_.from_mesh(o.data); bmesh.ops.delete(b_, geom=[f for f in b_.faces if any(all(abs((to @ v.co).z - e) < 1e-4 for v in f.verts) for e in (a, b))], context='FACES'); b_.to_mesh(o.data); b_.free()
    own.children.unlink(INTO)
def node():
    room(T((0, 0, .30)), 4.4, 2.1, 2, rails=(45, 135, 225, 315), band=False, cones=(.7, .7), skip=[(9, c) for c in (0, 2, 3, 5, 6, 8, 9, 11)])  # There's no row 9. It only keeps boxes away from the ports.
    for a in (22, 202): grip(on(UP, a, 2.1, 4.0))
    open_up([(p, .55, -1.9, -.28) for p in PORTS['node'][2:]])  # The way in through the sides, behind each port's cover.
def lab(long, seed, spots):
    room(T((0, 0, .30)), long - .60, seed=seed, windows=[(z, a) for z in spots for a in (0, 180)]); grip(on(UP, 90, 2.1, long / 2)); grip(on(UP, 270, 2.1, long / 2))
def side_room():
    """The airlock. Its wide hatch to space is at z = 2.05."""
    room(T((0, 0, .30)), 5.4, 1.75, 5, (.6, .6), 10, windows=((2.6, 270),), skip=[(9, c) for c in (1, 2, 3)]); grip(on(UP, 0, 1.75, 3.0)); q = on(UP, 90, 0, 2.05)  # There's no row 9 here either.
    open_up([(q, .81, 1.30, 1.85)])
    lathe('Way out', [(.95, 1.40), (.95, 1.79), (.92, 1.83), (.83, 1.83), (.80, 1.80), (.80, 1.475)], frame_, 128, place=q); ring('Way out band', .945, 1.70, .05, .02, poppy, q)
    # The other side of the hatch in the floor. It slides away with it.
    lathe('Way out hatch', [(.82, 1.405), (.82, 1.425), (.72, 1.445), (.26, 1.45), (.24, 1.464), (.17, 1.464), (.16, 1.44)], white, 96, place=q); lathe('Way out glass', [(.16, 1.445), (.0005, 1.445)], lens, 40, place=q)
    for k in range(6): u = q @ turned('Z', 60 * k); block('Way out rib', (.40, .04, .02), gray, place=u, at=(.49, 0, 1.452), r=.006); block('Way out latch', (.09, .06, .02), steel, place=u @ turned('Z', 30), at=(.68, 0, 1.452), r=.006)
    # The foot plate for riding the robot arm hangs in this by its post. Its place is in data/parts.json.
    lathe('Plate socket', [(.15, -.01), (.15, .05), (.12, .065), (.105, .07), (.105, .21), (.085, .21), (.085, .02), (.0005, .02)], gray, 40, place=on(UP, 134, 1.75, 2.05))
    for a in (0, 180): sweep('Handrail', [q @ turned('Z', a) @ V(x) for x in rounded([(1.02, -.35, 1.45), (1.02, -.35, 1.92), (1.02, .35, 1.92), (1.02, .35, 1.45)], .05, 6, False)], circle(.017, 10), poppy, up=(0, 0, 1))
def living_room(open_):
    q, long = T((0, 0, .30)), 6.2
    if open_:
        soft_room(q, long, 3.0)
        for a in (189, 351): u = on(q, a, 3.02, long / 2); lathe('Window collar', [(.56, -.24), (.56, .01), (.53, .035), (.38, .04)], dark_cloth, 64, place=u); porthole(u, .30)
        return
    nz, nx = 80, 480; v = []  # The same cloth, in deep folds round the middle with belts over them.
    for j in range(nz + 1):
        z = long * j / nz; full = min(1, min(z, long - z) / .45); full = math.sqrt(1 - (1 - full) ** 2)
        for i in range(nx): a = 2 * math.pi * i / nx; e = abs(math.sin(a * 14 + .5 * math.sin(z * 1.7 + 3 * a))) ** .6; k = .95 + (.55 + .12 * e + .03 * math.sin(z * 5 + 9 * a)) * full; v.append((k * math.cos(a), k * math.sin(a), z))
    facing(thing('Packed cloth', v, [(j * nx + i, j * nx + (i + 1) % nx, (j + 1) * nx + (i + 1) % nx, (j + 1) * nx + i) for j in range(nz) for i in range(nx)], soft_cloth, place=q, smooth=80))
    for z in (.9, 2.0, 3.1, 4.2, 5.3): ring('Belt', 1.625, z - .06, .12, .025, dark_cloth, q); [block('Belt buckle', (.05, .16, .17), poppy, place=q @ turned('Z', a), at=(1.665, 0, z), r=.01) for a in (70, 250)]
    grip(on(UP, 0, 1.665, 3.4))
    for z in (0, long): ring('Soft room ring', .90, z - .12, .24, .10, steel, q)
def window():
    lathe('Window drum', [(.90, .30), (1.36, .72), (1.36, 1.40)], frame_, 96); [slab('Cloth', UP, (1.38, .76), (1.38, 1.30), 45 * k + .6, 45 * k + 44.4, .05, cloth[k % 3 == 1]) for k in range(8)]; [slab('Cone cloth', UP, (.96, .33), (1.37, .71), 45 * k + .6, 45 * k + 44.4, .03, silver, 4) for k in range(8)]
    dome(T((0, 0, 1.62)), 1.25, 1.05); grip(on(UP, 22, 1.42, 1.05))
def drum(r, top, seed=0):
    """A short round foot that turns what's on it."""
    lathe('Foot', [(.90, .33), (r, .42), (r, top - .22), (r - .05, top - .18), (.0005, top - .18)], frame_, 96); [slab('Cloth', UP, (r, .44), (r, top - .24), 60 * k + 1, 60 * k + 59, .03, cloth[pick(k, seed) % 3]) for k in range(6)]; lathe('Turning joint', [(r - .12, top - .18), (r - .12, top - .05), (r - .16, top), (.0005, top)], steel, 96); ring('Foot band', r - .125, top - .13, .04, .02, poppy, UP)
CELLS, START = 2.2, 3.75
def solar(open_):
    drum(.84, 1.10, 1); lathe('Mast can', [(.38, 1.10), (.38, 3.58), (.34, 3.62), (.0005, 3.62)], white, 64); [ring('Can hoop', .375, z, .05, .025, steel, UP) for z in (1.25, 2.3, 3.45)]; grip(on(UP, 90, .84, .70))
    if open_: wing(T((0, 0, START)), 13.5, CELLS)
    for s_ in (-1, 1):  # The boxes the cells come out of. Packed, they hang down beside the can.
        q = T((s_ * (.21 + CELLS / 2), 0, START + .02)) if open_ else T((s_ * .60, 0, START - .08 - CELLS / 2)) @ turned('Y', 90 * s_)
        block('Cell box', (CELLS, .86, .20), white, place=q, r=.03); [block('Cell box rib', (.05, .89, .23), alu, place=q, at=(x * CELLS, 0, 0), r=.01) for x in (-.42, 0, .42)]
        rod('Box hinge', (s_ * .40, -.32, START - .06), (s_ * .40, .32, START - .06), .06, steel); block('Hinge arm', (.34, .40, .07), gray, at=(s_ * .28, 0, START - .10), r=.015)
def cooler(open_): drum(.84, .90, 2); grip(on(UP, 90, .84, .62)); radiator(T((0, 0, 1.02)), 5, 2.4, 1.05, .06 if open_ else .5245)
def beam():
    truss(T((0, 0, .55)), 2 * BAY - 1.10, 1.25, 1.5, True, 4)
    for z0, z1 in ((.34, .55), (2 * BAY - .34, 2 * BAY - .55)):
        for a in (45, 135, 225, 315): c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); [rod('End strut', (.82 * math.cos(math.radians(a + e)), .82 * math.sin(math.radians(a + e)), z0), (.884 * c, .884 * s_, z1), .04, alu, 12) for e in (-24, 24)]
    grip(on(UP, 90, .66, 1.3)); grip(on(UP, 270, .66, 8.9))
# The robot arm: two long booms and seven joints, with a hand at both ends, so it can walk from post to post. Its shape is the one in src/SpaceRace.Flight/Docking/ArmJoints.cs.
WRIST, NECK, BOOM, BESIDE, ACROSS = .70, .40, 5.2, .35, .48
SHUT, REACHING = (0, 0, 0, 180, 0, 0, 0), (0, 0, 34, 82, 58, 0, 0)
OVER = turned('Y', 180)  # A hand that holds a post faces it.
yaw_ = lambda a: turned('Y', -a)
def arm_hand(foot, a):
    """Where the free hand is, for the seven angles in degrees. z points out of it."""
    return foot @ turned('Z', a[0]) @ T((0, 0, WRIST)) @ yaw_(a[1]) @ T((0, 0, NECK)) @ turned('X', a[2]) @ T((BESIDE, 0, BOOM)) @ turned('X', a[3]) @ T((ACROSS, 0, BOOM)) @ turned('X', a[4]) @ T((BESIDE, 0, NECK)) @ yaw_(a[5]) @ T((0, 0, WRIST)) @ turned('Z', a[6])
def barrel(q, a, b, r):
    """Half of a joint, round z: from where it turns, a, to its closed end, b."""
    d = 1 if b > a else -1; lathe('Arm joint', [(.0005, a), (r - .012, a), (r - .012, a + .045 * d), (r, a + .05 * d), (r, b - .035 * d), (r - .010, b - .012 * d), (r - .035, b)], white, 64, place=q); ring('Arm joint edge', r - .013, min(a, a + .034 * d), .034, .022, frame_, q, 64)
    lathe('Arm joint cap', [(r - .034, b - .002 * d), (r - .040, b + .010 * d), (r * .50, b + .010 * d), (r * .44, b + .024 * d), (.0005, b + .024 * d)], gray, 48, place=q)
    for k in range(10): lathe('Arm bolt', [(.008, b + .010 * d), (.008, b + .017 * d), (.0005, b + .018 * d)], steel, 6, place=q @ turned('Z', 36 * k) @ T((r * .64, 0, 0)))
def camera_box(q):
    """A small camera with its lamps, looking along z."""
    block('Camera', (.115, .100, .17), white, place=q, r=.014); lathe('Camera hood', [(.040, .08), (.046, .08), (.046, .135), (.040, .135), (.036, .09)], frame_, 28, place=q, closed=True); lathe('Camera lens', [(.038, .095), (.02, .103), (.0005, .105)], lens, 24, place=q)
    for x in (-.088, .088): lathe('Camera lamp', [(.0005, -.02), (.030, -.02), (.034, .0), (.034, .07), (.028, .07)], gray, 20, place=q @ T((x, 0, 0))); lathe('Camera light', [(.029, .064), (.0005, .064)], warm, 20, place=q @ T((x, 0, 0)))
def hand(q):
    """Closes round the post at q. It doesn't turn: the joint above it does."""
    lathe('Hand', [(.150, .435), (.198, .425), (.205, .41), (.205, .15)], white, 64, place=q); lathe('Hand mouth', [(.205, .155), (.226, .145), (.230, .135), (.230, .082), (.220, .066), (.160, .066), (.148, .085), (.128, .20), (.120, .30), (.0005, .30)], frame_, 64, place=q); ring('Hand band', .204, .325, .045, .010, poppy, q, 64)
    for k in range(3): u = q @ turned('Z', 120 * k + 30); block('Hand claw', (.048, .040, .085), steel, place=u, at=(.112, 0, .165), r=.010); block('Hand latch', (.034, .070, .150), gray, place=u @ turned('Z', 60), at=(.226, 0, .165), r=.008); block('Hand latch tip', (.046, .044, .035), steel, place=u @ turned('Z', 60), at=(.224, 0, .083), r=.006)
    u = q @ turned('Z', 90); block('Camera arm', (.13, .045, .05), gray, place=u, at=(.255, 0, .40), r=.010); camera_box(u @ T((.345, 0, .37)) @ turned('Z', 90) @ turned('X', 180))
# What lies between two joints, each in its own place: where the joint before it turns. The game has the same four pieces, for both ends.
along_y, along_x = turned('X', -90), turned('Y', 90)
def arm_wrist(q):
    """From the joint that turns round the post to the yaw joint."""
    lathe('Arm neck', [(.14, .428), (.165, .436), (.165, .500), (.13, .512), (.0005, .512)], gray, 48, place=q); block('Arm knuckle', (.25, .19, .26), white, place=q, at=(0, -.125, .605), r=.035); barrel(q @ T((0, 0, WRIST)) @ along_y, -.008, -.235, .185)
def arm_neck(q):
    """From the yaw joint to the pitch joint."""
    barrel(q @ along_y, .008, .235, .185); block('Arm knuckle', (.19, .25, .30), white, place=q, at=(-.125, .06, .25), r=.035); barrel(q @ T((0, 0, NECK)) @ along_x, -.008, -.235, .195)
def arm_boom(q):
    """From the pitch joint to half of the elbow."""
    barrel(q @ along_x, .008, .535, .195); q = q @ T((BESIDE, 0, 0)); r = .168
    lathe('Arm', [(r, .10), (r, BOOM - .10)], cloth[0], 64, place=q)
    for k in range(9): z = .46 + (BOOM - .92) * k / 8; ring('Arm seam', r - .004, z - .010, .020, .010, cloth[2], q, 64)
    for z in (.24, BOOM - .24): ring('Arm collar', r - .002, z - .06, .12, .020, gray, q, 64); [block('Arm collar lug', (.03, .05, .09), steel, place=q @ turned('Z', 60 * k), at=(r + .018, 0, z), r=.006) for k in range(6)]
    ring('Arm band', r - .002, BOOM * .5 - .09, .18, .010, poppy, q, 64)
    for a_ in (128, 140): c, s_ = math.cos(math.radians(a_)), math.sin(math.radians(a_)); sweep('Arm wire', [((r + .016) * c, (r + .016) * s_, .28 + (BOOM - .56) * k / 12) for k in range(13)], circle(.013, 8), wire, up=(c, s_, 0), place=q)
    for k in range(8): u = q @ turned('Z', 134) @ T((r + .012, 0, .73 + (BOOM - .92) * k / 8)); block('Wire clip', (.040, .085, .035), steel, place=u, r=.006)
    rail(q, 232, r, .95, 2.15); rail(q, 232, r, 3.05, 4.25); u = on(q, 180, r, BOOM - .62); lathe('Camera foot', [(.055, -.01), (.055, .03), (.030, .04), (.030, .11), (.0005, .11)], gray, 28, place=u); camera_box(u @ T((0, 0, .155)) @ turned('Y', -70))
    barrel(q @ T((0, 0, BOOM)) @ along_x, ACROSS / 2 - .008, -.205, .215)
def arm_end(q, a):
    """A hand, its three joints and the boom as far as the elbow. The arm is two of these, held together there."""
    hand(q); q = q @ turned('Z', a[0]); arm_wrist(q); q = q @ T((0, 0, WRIST)) @ yaw_(a[1]); arm_neck(q); arm_boom(q @ T((0, 0, NECK)) @ turned('X', a[2]))
def robot_arm(foot, a):
    """Holds on to the post at foot. a is how far each of its seven joints is turned, in degrees."""
    arm_end(foot, a[:3]); arm_end(arm_hand(foot, a) @ OVER, (a[6], -a[5], a[4]))
def reach(foot, post):
    """The seven angles that put the free hand on a post, with the elbow as far from the station as it can be."""
    import numpy as np
    goal = post @ OVER; found = []
    def off(x): m = arm_hand(foot, x); return np.array([*(goal.translation - m.translation), *(V(goal.col[2][:3]) - V(m.col[2][:3])) * 2.])
    for roll in range(0, 360, 30):
        for side in (-1, 1):
            a = np.array((roll, 0, 30 * side, 90 * side, 50 * side, 0, 0), float)
            for _ in range(80): e = off(a); j = np.array([(off(a + d) - e) / .01 for d in np.eye(7) * .01]).T; a += np.clip(-j.T @ np.linalg.solve(j @ j.T + 1e-4 * np.eye(6), e), -8, 8)
            if np.linalg.norm(off(a)) < .002 and abs(a[3]) < 178 and max(abs(a[k]) for k in (1, 2, 4, 5)) < 130: found.append(((turned('Z', a[0]) @ T((0, 0, WRIST)) @ yaw_(a[1]) @ T((0, 0, NECK)) @ turned('X', a[2]) @ V((BESIDE, 0, BOOM))).z - .02 * max(abs(a[1]), abs(a[5])), a))
    best = max(found, key=lambda f: f[0]); print('arm', [round(float(x)) for x in best[1]], 'elbow', round(best[0], 2), 'of', len(found), flush=True); return [float(x) for x in best[1]]
def foot_plate(q):
    """What someone rides on. The hand holds it by the post underneath."""
    grip(q); u = q @ OVER; prism('Foot plate', round_rect(.62, .46, .07), 0, .035, gray, place=u @ turned('X', 90) @ T((0, -.035, 0)))
    for x in (-.14, .14): block('Foot pad', (.15, .34, .012), frame_, place=u, at=(x, 0, .040), r=.005); sweep('Foot strap', rounded([(x - .085, -.05, .03), (x - .085, -.05, .17), (x + .085, -.05, .17), (x + .085, -.05, .03)], .05, 6, False), round_rect(.05, .010, .004, 2), poppy, up=(0, 1, 0), place=u)
ARM_POSTS = [T((0, y, 1.0)) @ turned('Z', 90) for y in (-.59, .59)]
def arm_foot():
    """What the arm goes up on. It can walk away from it."""
    lathe('Foot', [(.90, .33), (.84, .42), (.84, .78), (.86, .84), (.86, .97), (.83, 1.0), (.0005, 1.0)], frame_, 96); [slab('Cloth', UP, (.84, .44), (.84, .76), 60 * k + 1, 60 * k + 59, .03, cloth[pick(k, 3) % 3]) for k in range(6)]; ring('Foot band', .855, .885, .04, .016, poppy, UP)
    [grip(p) for p in ARM_POSTS]; grip(on(UP, 0, .84, .70)); unit(.34, .26, .10, white, T((.38, 0, 1.0))); unit(.30, .22, .07, gray, T((-.38, 0, 1.0)))
def arm_part(open_): arm_foot(); robot_arm(ARM_POSTS[0], REACHING if open_ else SHUT)

far_end = lambda long: T((0, 0, long))
same('node', [far_end(5.0)] + [out_of(2.5, a, SIDE) for a in (0, 90, 180, 270)], node)
same('short lab', [far_end(7.0)], lambda: lab(7.0, 11, (1.655, 4.745))); same('long lab', [far_end(9.6)], lambda: lab(9.6, 3, (3.47, 5.53)))
same('side room', [far_end(6.0)], side_room); part('living room', [far_end(6.8)], living_room); same('window', [], window)
same('truss', [far_end(2 * BAY)] + [out_of(z, a, TRUSS_SIDE) for z in (BAY / 2, BAY * 1.5) for a in (0, 180)] + [out_of(BAY, a, TRUSS_SIDE) for a in (90, 270)], beam)
part('wing', [], solar); part('radiator', [], cooler); part('arm', [], arm_part)
BARE = library('arm foot'); arm_foot(); mouth(UP)  # What the arm stands on, without it.

def joined(name, to, by=0, spin=0, state='open'):
    """Puts a part's port, by, on another port, to. Gives back where its own ports are now."""
    m = to @ turned('Z', spin) @ FLIP @ PORTS[name][by].inverted(); copy(PARTS[name][state], m); return [m @ p for p in PORTS[name]]

# Does it fit? The room inside the medium rocket's nose and the large ship's bay, from data/parts.json, art/outer-banks/wide_parts.py and art/rockets/large/bay.py.
CONE, SPARE = .70, .10  # The stand a part is launched on, and the least space there has to be round it.
def stand(q, r):
    """The cone a part rides up on."""
    for z, e in ((.04, r), (CONE - .06, .86)): lathe('Stand ring', [(e - .08, z - .04), (e, z - .04), (e, z + .05), (e - .08, z + .05)], alu, 96, place=q, closed=True)
    for k in range(24): a, b = math.radians(15 * k), math.radians(15 * (k + (1 if k % 2 else -1))); rod('Stand strut', ((r - .04) * math.cos(a), (r - .04) * math.sin(a), .06), (.82 * math.cos(b), .82 * math.sin(b), CONE - .07), .028, alu, 10, q)
def nose_room(z):
    """How wide the medium nose is inside, z above the release ring."""
    u = max(0, (z - 6.90) / 5.70); w = 2.95 * max(0, 1 - min(u, 1) ** 1.9) ** .70; return w - .11 * (w / 2.95) ** .3
BAY_WALL, BAY_LADDER, DOOR_HALF, DOOR_TOP, TURNS = 4.45, .36, 2.69, 11.15, {'node': 45, 'short lab': 45, 'long lab': 45}  # Inside the ribs, in front of the ladder, and the door, all from the bay's floor. TURNS keeps what sticks out off the ladder.
def points(name): return [o.matrix_basis @ v.co for o in PARTS[name]['packed'].objects if o.type == 'MESH' for v in o.data.vertices]
def fits(name):
    p = points(name); high = max(v.z for v in p); wide = max(math.hypot(v.x, v.y) for v in p); nose = min(nose_room(v.z + CONE) - math.hypot(v.x, v.y) for v in p)
    q = [turned('Z', TURNS.get(name, 0)) @ v for v in p]; back_ = max(v.y for v in q); y = BAY_LADDER - SPARE - back_  # As far back as the ladder lets it go.
    bay = min(BAY_WALL - max(math.hypot(v.x, v.y + y) for v in q), DOOR_HALF - max(abs(v.x) for v in q), DOOR_TOP - CONE - high); return high, 2 * wide, nose, bay, y
if globals().get('CHECK'):
    for n in PARTS: high, wide, nose, bay, y = fits(n); tris = sum(len(f.vertices) - 2 for o in PARTS[n]['packed'].objects if o.type == 'MESH' for f in o.data.polygons); print(f"FIT {n:12} {high:5.2f} m long {wide:5.2f} m wide   medium nose {'yes' if nose >= SPARE else 'NO '} {nose:5.2f}   large bay {'yes' if bay >= SPARE - 1e-6 else 'NO '} {bay:5.2f}   at y {y:5.2f}   {tris} triangles")
