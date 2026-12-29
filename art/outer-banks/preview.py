"""Renders a design from data/designs.json with the game's own light models. DESIGN picks it, or is a design itself, and VIEWS says from where: name, eye, look, lens. STAND = True puts it on the heavy lifter's pad."""
if 'STAND' not in globals(): STAND = False
if 'DESIGN' not in globals(): DESIGN = 'OR-3'
if 'VIEWS' not in globals(): VIEWS = [('whole', (-58, -190, 40), (0, 0, 49), 50), ('booster', (-24, -46, 12), (0, 0, 22), 30), ('ship', (-10, -58, 78), (0, 0, 80), 40), ('engines', (12, -20, -14), (0, 0, 3), 32), ('ring', (-16, -26, 62), (0, 0, 59), 36)]
exec(open(ROOT + 'art/outer-banks/common.py').read()); redlead = mat('Red lead', '#9C3A22', .5); bell = mat('Bell', '#4B4643', .38, 1)
exec(open(ROOT + 'art/outer-banks/parts.py').read())
OUT = ROOT + 'out/parts/'; import os; os.makedirs(OUT, exist_ok=True)
shelf = bpy.data.scenes.new('Shelf'); made = {o.name.split('.')[0]: o for o in make_parts(shelf)}; s = stage('Preview', 'AgX', VIEWS[0][2], VIEWS[0][1], VIEWS[0][3])
sun(s, (-.45, -.6, .55), '#FFF1DC', 4); sky(s, [(0, '#8d9092'), (.5, '#c9ccce'), (1, '#9fb0c0')], .9)
design = DESIGN if isinstance(DESIGN, dict) else next(d for d in json.load(open(ROOT + 'data/designs.json'))['designs'] if d['id'] == DESIGN); z = 0; total = 0
def put(name, place): global total; o = bpy.data.objects.new(name, made[name].data); o.matrix_world = place; s.collection.objects.link(o); total += sum(len(f.vertices) - 2 for f in o.data.polygons)
def wide(spec, h):
    p = spec.get('shape') or [[0, spec['diameter']], [spec['length'], spec['diameter']]]
    for (z0, d0), (z1, d1) in zip(p, p[1:]):
        if h <= z1: return (d0 + (d1 - d0) * max(h - z0, 0) / (z1 - z0)) / 2
    return p[-1][1] / 2
for entry in design['stack']:
    for _ in range(entry.get('count', 1)):
        spec = SIZES[entry['part']]; put(entry['part'], Matrix.Translation((0, 0, z)))
        engine = spec.get('engine', {})
        for ring in engine.get('rings', []) if 'joint' in engine else []:
            for k in range(ring['count']): a = math.radians(ring.get('turn', 0) + 360 * k / ring['count']); put(entry['part'] + ' bell', Matrix.Translation((ring['out'] * math.cos(a), ring['out'] * math.sin(a), z + engine['joint'])) @ Matrix.Rotation(a + math.radians(200), 4, 'Z'))
        petals = spec.get('gridFin', {}).get('petals')
        for k in range(petals['count'] if petals else 0): a = math.radians(petals['turn'] + 360 * k / petals['count']); r = wide(spec, petals['hinge']); put(entry['part'] + ' petal', Matrix.Translation((r * math.cos(a), r * math.sin(a), z + petals['hinge'])) @ Matrix.Rotation(a + math.pi / 2, 4, 'Z'))
        for ring in entry.get('around', []):
            own = SIZES[ring['part']]; lo, hi = ring.get('up', 0), ring.get('up', 0) + own['length']; r0, r1 = wide(spec, lo), wide(spec, hi); tilt = math.atan2(r0 - r1, own['length'])
            for k in range(ring['count']): a = 2 * math.pi * k / ring['count'] + math.radians(ring.get('turn', 0)); put(ring['part'], Matrix.Rotation(a + math.pi / 2, 4, 'Z') @ Matrix.Translation((0, -(r0 + r1) / 2, z + (lo + hi) / 2)) @ Matrix.Rotation(-tilt, 4, 'X') @ Matrix.Translation((0, -own['diameter'] / 2, -own['length'] / 2)))
        z += spec['length']
print('triangles', total)
if STAND:  # The way HeavyPadModel.cs puts it together.
    conc, dark = mat('Concrete', '#8E8B84', .92), mat('Scorched', '#45423E', .95); exec(open(ROOT + 'art/outer-banks/heavy_pad.py').read()); shed = bpy.data.scenes.new('Shed'); piece = {o.name.split('.')[0]: o for o in make_heavy_pad(shed)}
    root = Matrix.Translation((0, 0, 3.4)) @ Matrix.Rotation(math.pi / 2, 4, 'Z'); T3, turn = Matrix.Translation, lambda a: Matrix.Rotation(math.radians(a), 4, 'Z')
    def stand(name, place=Matrix()): o = bpy.data.objects.new(name, piece[name].data); o.matrix_world = root @ place; s.collection.objects.link(o)
    for name in ('Raised pad', 'Apron', 'Gantry'): stand(name)
    stand('Carriage', T3((0, 0, 72))); stand('Fuel arm', T3((22, -7.2, 60.6)) @ turn(-10.1))
    for k in range(8): stand('Clamp', turn(22.5 + 45 * k) @ T3((9.7, 0, 0)))
    for e in (-1, 1): stand('Catch arm', T3((16, 6 * e, 72)) @ turn(-66 * e))
    big = land(s, 'Field', 3000, 20, lambda x, y: -12.7, mat('Field', '#6B6B3E', 1))
for name, o in sorted(made.items()):
    if '_96' in name or 'bell' in name or 'engine' in name or 'cluster' in name: print(name, sum(len(f.vertices) - 2 for f in o.data.polygons))
for name, eye, look, lens in VIEWS:
    c = s.camera; c.data.lens = lens; c.location = eye; c.rotation_euler = (Vector(look) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler(); s.render.resolution_x, s.render.resolution_y = (1000, 1500) if name in ('whole', 'ship') else (1600, 1000); shoot(s, design['id'] + ' ' + name)
