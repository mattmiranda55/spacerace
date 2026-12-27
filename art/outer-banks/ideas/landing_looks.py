"""Pictures of the landing zones in Blender, one for each paint idea, with a plain stand-in for the medium booster. Set ROOT first. LOOKS picks which pictures, and SIZE how wide they are."""
if 'LOOKS' not in globals(): LOOKS = ['orbit', 'compass', 'lighthouse', 'steps']
if 'SIZE' not in globals(): SIZE = 1600
RENDER_SKY = False; STYLE, PADS = 'plain', 2
exec(compile(open(ROOT + 'art/outer-banks/scene.py').read(), 'scene.py', 'exec'), globals())
import os
OUT = ROOT + 'out/landing/'; os.makedirs(OUT, exist_ok=True)

def spot(east, north, z=0): q = by_compass(east, north); return Vector((q.x, q.y, z))
far_ = Build(s, 'Far ground')  # Past the edge of the modeled site.
shore = 262; q = [eye + away * a + right * b for a, b in ((-9000, -9000), (-9000, 9000), (shore, 9000), (shore, -9000))]; far_.hull([(p.x, p.y, -.62) for p in q], [(0, 1, 2, 3)], sand); far_.done()
w_ = Build(s, 'Sea for looks'); w_.hull([(x, y, -1.25) for x, y in ((-30000, -30000), (30000, -30000), (30000, 30000), (-30000, 30000))], [(0, 1, 2, 3)], sea); w_.done()

def booster(name, middle):
    b = Build(s, name); o = Vector((middle.x, middle.y, drop(middle) + .2)); up = 2.2
    b.lathe([(1.9, up), (2.3, up + .4), (2.3, up + 4.5)], 64, black, o); b.lathe([(2.3, up + 4.5), (2.3, up + 39.5)], 64, white, o, cap=False); b.lathe([(2.31, up + 26), (2.31, up + 27.2)], 64, orange, o, cap=False); b.lathe([(2.3, up + 39.5), (2.6, up + 41), (2.6, up + 45.5), (2.45, up + 45.5), (2.45, up + 42)], 64, black, o)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; d = Vector((math.cos(a), math.sin(a), 0)); b.beam(o + d * 2.3 + Vector((0, 0, up + 2.6)), o + d * 10.2 + Vector((0, 0, .25)), .42, black, 8, .22); b.beam(o + d * 2.2 + Vector((0, 0, up + 9.5)), o + d * 9.4 + Vector((0, 0, .7)), .16, metal, 10); b.lathe([(.5, 0), (.5, .15), (.2, .3)], 20, metal, o + d * 10.2)
        a += math.pi / 4; d = Vector((math.cos(a), math.sin(a), 0)); b.box(o + d * 3.5 + Vector((0, 0, up + 40.2)), (2.0, 1.7, .22), metal, a)
    return b.done()

def restyle(style, pads):
    global STYLE, PADS
    for o in [o for o in s.collection.all_objects if o.name.startswith('Landing pad')]: bpy.data.objects.remove(o, do_unlink=True)
    for k in ('Gravel', 'Pad concrete', 'Pad navy', 'Pad white', 'Pad red', 'Pad black'): MADE.pop(k, None)
    STYLE, PADS = style, pads; exec(compile(open(ROOT + 'art/outer-banks/landing.py').read(), 'landing.py', 'exec'), globals())

s.render.resolution_x, s.render.resolution_y = SIZE, SIZE * 9 // 16; s.eevee.taa_render_samples = 48
def picture(name, eye_, look_, lens):
    c = s.camera; c.location = spot(*eye_); c.data.lens = lens; c.data.clip_end = 60000; c.rotation_euler = (spot(*look_) - c.location).to_track_quat('Z', 'Y').to_euler() if False else (spot(*look_) - c.location).to_track_quat('-Z', 'Y').to_euler(); shoot(s, name)
first, second = booster('Booster A', LANDING[0]), booster('Booster B', LANDING[1])
def show(*which):
    for o in (first, second): o.hide_render = o not in which
for look_name in LOOKS:
    if look_name == 'steps':
        for n, (style, pads) in enumerate((('plain', 1), (STEP_STYLE if 'STEP_STYLE' in globals() else 'compass', 1), (STEP_STYLE if 'STEP_STYLE' in globals() else 'compass', 2))): restyle(style, pads); show(); picture(f'step {n + 1}', (-165, 60, 95), (18, 212, 0), 32)
        continue
    restyle(look_name, 2)
    show(); picture(look_name + ' above', (0, 149.9, 150), (0, 150, 0), 50)
    show(first, second); picture(look_name + ' pair', (-175, 95, 60), (25, 212, 8), 34); show(first); picture(look_name + ' standing', (-52, 100, 8), (4, 152, 12), 24)
