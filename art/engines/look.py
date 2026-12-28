"""The engines side by side on a floor, and shoot(), which renders one of VIEWS."""
import os, json
s = stage('Engines', 'AgX', (0, 0, 2), (0, -10, 2), 50); s.render.engine = 'CYCLES'
def stand(name, make, tall, at, turn=0): b = Build(s, name); make(b); o = crisp(b.done()); o.location = (at[0], at[1], tall); o.rotation_euler.z = math.radians(turn); print(name, sum(len(f.vertices) - 2 for f in o.data.polygons), 'triangles'); return o
stand('Big engine', big_engine, BIG_TALL, (0, 0), 0)
stand('Ribbed engine', lambda b: ribbed_engine(b, .55, 1.27, .56, .30, 8, 84, [(200, .16, .93, 16), (285, .30, .93, -14), (330, .10, .90, 10), (60, .16, .93, 12)]), 1.27 + 1.47 * .56, (2.75, -.4), 0)
stand('Vacuum engine', vacuum_engine, VAC_TALL, (5.0, 0), 0)
# The large ship's: the same engine, bigger.
SHIP_BY = 1.08 / VAC_MOUTH; SHIP_TALL = VAC_TALL * SHIP_BY
o = bpy.data.objects.new('Ship engine', bpy.data.objects['Vacuum engine'].data); o.scale = (SHIP_BY,) * 3; o.location = (8.1, 0, SHIP_TALL); s.collection.objects.link(o)
# All sixteen, under a plain skirt.
rings = next(p for p in json.load(open(ROOT + 'data/parts.json'))['parts'] if p['id'] == 'cluster_sl_96')['engine']['rings']; FAR, UP_ = 60, 14
for ring in rings:
    for k in range(ring['count']): a = 360 * k / ring['count'] + ring.get('turn', 0); o = bpy.data.objects.new('Sixteen', bpy.data.objects['Big engine'].data); o.location = Vector((FAR, 0, UP_ + BIG_TALL)) + out(a, ring['out'], 0); o.rotation_euler.z = math.radians(a + 200); s.collection.objects.link(o)
b = Build(s, 'Skirt'); b.lathe([(6.95, UP_ + BIG_TALL), (6.95, UP_ + 3.4), (7.17, UP_ + 3.4), (7.17, UP_ + 7), (7.03, UP_ + 12)], 160, mat('Plain steel skirt', '#B4B6B8', .38, .6), cap=False, sure=True, smooth=False); b.lathe([(6.95, UP_ + BIG_TALL), (.01, UP_ + BIG_TALL)], 96, burnt, cap=False); o = crisp(b.done()); o.location.x = FAR
for m in bpy.data.materials:  # What the open Blender shows without rendering.
    if m.name in MADE: m.diffuse_color = linear(MADE[m.name]['a']); m.metallic, m.roughness = MADE[m.name]['metal'] * .6, max(MADE[m.name]['rough'], .35)
# Nine ribbed ones, a little smaller, under a plain 4.6 m skirt.
NINE, SMALL, plain = 90, .92, mat('Plain skirt', '#B4B6B8', .38, .6)
for k in range(9): o = bpy.data.objects.new('Nine', bpy.data.objects['Ribbed engine'].data); o.location = Vector((NINE, 0, UP_ + 2.093 * SMALL)) + (out(45 * k, 1.60, 0) if k else Vector()); o.scale = (SMALL,) * 3; o.rotation_euler.z = math.radians(45 * k + 200); s.collection.objects.link(o)
b = Build(s, 'Nine skirt'); b.lathe([(2.22, UP_ + 1.93), (2.22, UP_ + .95), (2.30, UP_ + .95), (2.30, UP_ + 6)], 128, plain, cap=False, sure=True, smooth=False); b.lathe([(2.22, UP_ + 1.93), (.01, UP_ + 1.93)], 96, burnt, cap=False); o = crisp(b.done()); o.location.x = NINE
# The large ship's four, in the bay they hang in. The skirt ends .3 m below their mouths.
SHIP, R = 125, 4.8; low, roof, w = UP_ - .3, UP_ + SHIP_TALL, R - .14; dark = mat('Dark bay', '#4A4B4D', .5, .7); cream = mat('Cream skin', '#E4DCC8', .45)
for k in range(4): a = 45 + 90 * k; o = bpy.data.objects.new('Ship four', bpy.data.objects['Vacuum engine'].data); o.location = Vector((SHIP, 0, roof)) + out(a, 2.45, 0); o.scale = (SHIP_BY,) * 3; o.rotation_euler.z = math.radians(a + 200); s.collection.objects.link(o)
b = Build(s, 'Ship bay'); b.lathe([(w, roof), (w, low), (R, low), (R, low + 2.6)], 160, plain, cap=False, sure=True, smooth=False); b.lathe([(R, low + 2.6), (R, low + 5.8)], 160, cream, cap=False); b.lathe([(w, roof), (.01, roof)], 128, dark, cap=False)
for k in range(48): a = 7.5 * k; b.beam(out(a, w - .03, low + .12), out(a, w - .03, roof), .07, dark, 4)
for z in (low + 1.0, low + 2.2): b.lathe([(w, z - .05), (w - .16, z - .04), (w - .16, z + .04), (w, z + .05)], 128, dark, cap=False, sure=True)
o = crisp(b.done()); o.location.x = SHIP
floor = mottle(mat('Floor', '#8F8F8C', .42), '#858582', '#9A9A97', .6, 8, .004); b = Build(s, 'Floor'); b.lathe([(60, -.2), (60, 0), (.01, 0)], 64, floor, cap=False); b.done()
def lamp(name, at, look, size, power, color='#FFFFFF'): d = bpy.data.lights.new(name, 'AREA'); d.shape, d.size, d.size_y, d.energy, d.color = 'RECTANGLE', *size, power, linear(color)[:3]; o = bpy.data.objects.new(name, d); o.location = at; o.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); s.collection.objects.link(o)
sky(s, [(0, '#55585c'), (.5, '#8d9297'), (1, '#c3c8cd')], .45)
for k, x in enumerate((-5, 1, 7, 13)): lamp(f'Strip {k}', (x, -3.5, 9), (x, 0, 2), (1.1, 8), 700, '#F4F8FF')
lamp('Under', (FAR - 12, -16, 4), (FAR, 0, UP_ + 2), (9, 9), 9000, '#FFF4E6'); lamp('Under 2', (FAR + 14, -6, 8), (FAR, 0, UP_ + 2), (5, 9), 4500, '#DDE9FF')
lamp('Nine under', (NINE - 6, -8, 9), (NINE, 0, UP_ + 1), (5, 5), 2200, '#FFF4E6'); lamp('Nine under 2', (NINE + 7, -3, 11), (NINE, 0, UP_ + 1), (3, 5), 1100, '#DDE9FF')
lamp('Ship under', (SHIP - 5, -9, 3), (SHIP, 0, UP_ + 2), (7, 7), 9000, '#FFF4E6'); lamp('Ship below', (SHIP + 3, 3, 4), (SHIP, 0, UP_ + 3), (5, 5), 3500, '#F4F8FF'); lamp('Ship under 2', (SHIP + 12, -5, 9), (SHIP, 0, UP_ + 2), (4, 8), 3000, '#DDE9FF')
lamp('Side', (-9, -6, 4), (0, 0, 2.5), (3, 6), 900, '#FFF1DE'); lamp('Back', (4, 9, 6), (3, 0, 2.5), (10, 3), 900, '#DDE9FF')
VIEWS = {'ship': ((SHIP - 6.5, -13.5, UP_ - 7.5), (SHIP, 0, UP_ + 1.2), 44, (16, 10)), 'ship close': ((SHIP - 1.2, -6.2, UP_ - 2.6), (SHIP, .4, UP_ + 1.9), 28, (16, 10)), 'sixteen': ((FAR - 9, -19, 4.5), (FAR, 0, UP_ + 2.6), 42, (16, 10)), 'all': ((4.1, -15.5, 2.3), (4.1, 0, 2.5), 45, (16, 9)), 'big': ((-1.6, -8.6, 1.9), (.12, 0, 2.72), 50, (4, 5)), 'big top': ((1.2, -4.1, 5.1), (.28, 0, 3.75), 50, (16, 10)), 'big back': ((-5.2, 6.6, 3.0), (0, 0, 2.72), 50, (4, 5)),
    'ribbed': ((1.55, -3.9, 1.35), (2.78, -.4, 1.04), 50, (4, 5)), 'ribbed top': ((2.3, -2.4, 2.3), (2.76, -.4, 1.62), 50, (16, 10)), 'vacuum': ((3.4, -7.0, 2.0), (5.0, 0, 1.58), 58, (4, 5)), 'vacuum top': ((4.4, -3.1, 3.3), (5.0, 0, 2.35), 48, (16, 10)), 'nine': ((NINE - 3.6, -7.6, UP_ - 4.1), (NINE, 0, UP_ + .75), 46, (16, 10))}
def shoot(view, wide=1000, samples=48):
    eye, at, lens, (a, c) = VIEWS[view]; cam = s.camera; cam.location, cam.data.lens = eye, lens; cam.rotation_euler = (Vector(at) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', d.type == 'METAL') for d in p.devices]
    s.cycles.device = 'GPU'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = wide, wide * c // a, 100; s.view_settings.exposure = .1
    os.makedirs(ROOT + PICTURES, exist_ok=True); s.render.filepath = ROOT + PICTURES + view + '.png'; bpy.ops.render.render(write_still=True, scene=s.name); print('rendered', view)
