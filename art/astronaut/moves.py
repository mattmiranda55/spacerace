"""Everything a person does on foot and in space, as animations on the bare skeleton: no suit, so nothing has to be baked again.
Set ROOT first. Writes a file of moves for each suit to game/Assets/Art/Astronaut, and a list of speeds here. LOOK = True only sets them up."""
import json
SCENE, KIND, RATE = 'Moves', 'Moves ', 60
CABIN, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/astronaut/'
for step_ in (CABIN + 'kit', HERE + 'figure', HERE + 'rig', HERE + 'pose', HERE + 'gait'):
    exec(compile(open(step_ + '.py').read(), step_ + '.py', 'exec'), globals())

def ease(u): u = min(max(u, 0), 1); return u * u * (3 - 2 * u)
def settle(down=0., lean=0., arms=0., spread=0., tuck=(0, 0), breath=0., shift=0., toes=0., bend=0.):
    """Standing, with the knees bent by down and the feet pulled up by tuck. Feet stay put unless they're tucked."""
    p = Pose((shift, .010 * breath - lean * .0016, -down), turn(x=lean)); p.set(Spine=turn(x=2 + lean * .3 - breath * .5, y=-shift * 60), Chest=turn(x=-2 - breath * 1.3, y=-shift * 30), Neck=turn(x=-lean * .5 + breath * .8), Head=turn(x=-lean * .6 + breath * .6))
    for s, y in (('Left', .012), ('Right', .035)):
        k = side(s); a = p.head(s + 'UpperArm') + V((0, 0, .003 * breath)); p.limb(s + 'UpperArm', s + 'LowerArm', a + V((k * (.110 + spread), -.060 - .25 * arms - .10 * bend, -.532 + .16 * arms + spread * .45 + .10 * bend)), (k * (.35 + spread), 1, 0)); p.hand(s, (-k * .06, -.16 - arms - bend, -1), (-k, .12, 0)); p.curl(s, .20 + .1 * arms, .3)
        up = tuck[0 if k > 0 else 1]; place = V((k * .125, y + up * .35, end(s + 'Foot', 0).z + up)) if not toes else V((k * .115, y - .02, end(s + 'Foot', 0).z + up)); p.limb(s + 'UpperLeg', s + 'LowerLeg', place, (k * .15, -1, 0)); f = turn(x=toes + up * 90); p.foot(s, f @ V((k * .16, -1, 0)), f @ V((0, 0, 1)))
    return p
class Still:
    def __init__(self, seconds, how): self.seconds, self.how, self.speed = seconds, how, 0
    def pose(self, t): return self.how(t)
def idle(t): a = 2 * math.pi * t; return settle(.004 + .003 * math.sin(a), breath=math.sin(2 * a), shift=.012 * math.sin(a))
AIR = dict(down=-.02, lean=5, arms=.35, spread=.10, tuck=(.10, .17), toes=18)  # Hanging in the air, one knee higher.
def mix(a, b, u): get = lambda d, k: d.get(k, 0); return {k: tuple(x + (y - x) * u for x, y in zip(get(a, k) or (0, 0), get(b, k) or (0, 0))) if k == 'tuck' else get(a, k) + (get(b, k) - get(a, k)) * u for k in {**a, **b}}
def jump(t): return settle(**mix(dict(down=.02, lean=8, arms=-.3, toes=30), AIR, ease(t)))
def fall(t): a = 2 * math.pi * t; return settle(**{**AIR, 'arms': .35 + .05 * math.sin(a), 'spread': .12 + .02 * math.cos(a), 'tuck': (.10 + .012 * math.sin(a), .17 - .012 * math.sin(a))})
def land(t): return settle(**mix(dict(down=.02, lean=6, arms=.3, spread=.08), dict(down=.17, lean=17, arms=.45, spread=.10), ease(t / .28)) if t < .28 else mix(dict(down=.17, lean=17, arms=.45, spread=.10), dict(down=.004), ease((t - .28) / .72)))

SIDE = dict(speed=1.5, seconds=54 / 60, reach=.33, twist=2, arms=(-3, 9), lean=2, roll=[(0, -8), (.10, 0), (.35, 2), (.50, 16), (.585, 34), (.70, 22), (.85, 2), (.93, -6)], lift=.05)
def on_foot(w):
    """w is how much wider the feet go, for a bulkier suit."""
    beside = dict(SIDE, track=.120 + w, aside=.050 + w * .8); run = dict(track=.060 + w, aside=.02 + w * .4)
    return {'Idle': Still(4., idle), 'Walk': walking(track=.075 + w * .5), 'Walk back': Back(walking(1.4, 56 / 60, arms=(-3, 13), lean=-1.5, track=.080 + w, aside=w)),
        'Walk left': walking(heading=90, hips=38, **beside), 'Walk right': walking(heading=-90, hips=-38, **beside),
        'Run': running(**run), 'Run left': running(heading=45, hips=38, speed=4.4, **run), 'Run right': running(heading=-45, hips=-38, speed=4.4, **run),
        'Jump': Still(18 / 60, jump), 'Fall': Still(1.6, fall), 'Land': Still(26 / 60, land)}
ONCE = ('Jump', 'Land')
exec(compile(open(ROOT + 'art/crew-cabin/sitting.py').read(), 'sitting.py', 'exec'), globals())
SEATED = {'Seat': Still(4 / 60, lambda t: sit(-1))}  # In the crew capsule, with the right hand on the stick. The arms belong right there, so nothing moves them out of the way.
for step_ in ('clear', 'float'): exec(compile(open(HERE + step_ + '.py').read(), step_ + '.py', 'exec'), globals())
def dress(suit):
    """Every move, fitted to one suit."""
    global MOVES; how = SUITS[suit]; MOVES = {n: Kept(m, how, n in ONCE) for n, m in {**on_foot(how['step']), **FLOATS}.items()}; MOVES.update(SEATED); return MOVES

def film(name):
    """One move as an action of its own. The last frame of a cycle is the first one again."""
    m = MOVES[name]; n = round(m.seconds * RATE); RIG.animation_data_clear(); bpy.context.view_layer.update(); last = None
    for f in range(n + 1):
        m.pose(f / n if name in ONCE else f / n % 1).show(RIG)
        for p in RIG.pose.bones:
            if last and p.rotation_quaternion.dot(last[p.name]) < 0: p.rotation_quaternion.negate()
            p.keyframe_insert('rotation_quaternion', frame=f)
        RIG.pose.bones['Hips'].keyframe_insert('location', frame=f); last = {p.name: p.rotation_quaternion.copy() for p in RIG.pose.bones}
    a = RIG.animation_data.action; a.name = name; a.use_fake_user = True; s = scene(); s.render.fps = RATE; s.frame_start, s.frame_end = 0, n; return a

def export(suit, names, title, every):
    """every is how many frames go between two saved ones. Unity fills in the rest."""
    dress(suit); acts = [film(n) for n in names]; RIG.animation_data.action = None; name, RIG.name = RIG.name, {'Launch': 'Astronaut'}.get(suit, suit); settle().show(RIG)
    for a in list(bpy.data.actions):
        if a not in acts: raise RuntimeError('Only run this in a Blender of its own: ' + a.name)
    bpy.ops.object.select_all(action='DESELECT'); RIG.hide_set(False); RIG.select_set(True); bpy.context.view_layer.objects.active = RIG
    bpy.ops.export_scene.fbx(filepath=ROOT + 'game/Assets/Art/Astronaut/' + title + '.fbx', use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL', bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_step=every, bake_anim_simplify_factor=0, use_armature_deform_only=False)
    RIG.name = name; RIG.animation_data_clear(); [bpy.data.actions.remove(a) for a in acts]
def export_all():
    foot = list(on_foot(0)); export('Launch', foot + ['Seat'], 'Launch moves', 2); export('Launch', ['Float'], 'Launch floats', 6); export('Spacewalk', foot, 'Spacewalk moves', 2); export('Spacewalk', list(FLOATS), 'Spacewalk floats', 6)
    json.dump({n: dict(speed=m.speed, seconds=m.seconds) for n, m in MOVES.items()}, open(ROOT + 'art/astronaut/moves.json', 'w'), indent=1)
if bpy.app.background and not globals().get('LOOK'): export_all(); print('moves written', flush=True)
