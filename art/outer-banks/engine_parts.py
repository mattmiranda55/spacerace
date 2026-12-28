"""The engines from art/engines, light enough for the game. Each hangs from the joint it swings on, which is the middle of its model, so the game can swing them. Where they hang is in data/parts.json. parts.py runs this."""
E = dict(globals(), FINE=.30)
for step in ('kit', 'big', 'ribbed', 'vacuum'): exec(compile(open(ROOT + f'art/engines/{step}.py').read(), step + '.py', 'exec'), E)
# Too small to see from outside, and fewer paints are quicker to draw.
E.update(bolts=lambda *a, **k: None, gold_pipe=E['bright'], blued=E['burnt'], cast=E['hoop_'], cooled=E['silver'])
plain_flange = E['flange']; E['flange'] = lambda b, at, towards, r, thick, m, count=0: plain_flange(b, at, towards, r, thick, m)
def ribs_of(b, r, h, throat, hoops, count):
    """The ribbed bell with a wavy skin of far fewer points."""
    line = E['bell_line'](r, h, throat, 8); f = E['skin_of'](line); i, n = len(b.v), count * 2; first = len(b.f)
    for q, z in line:
        for k in range(n): a = 2 * math.pi * k / n; w = q + .022 * r * (k % 2); b.v.append((w * math.cos(a), w * math.sin(a), z))
    for j in range(len(line) - 1):
        for k in range(n): w = (k + 1) % n; b.face((i + j * n + k, i + j * n + w, i + (j + 1) * n + w, i + (j + 1) * n + k), E['tubes_'])
    b.sure.update(range(first, len(b.f)))
    b.lathe([(q - .03 * r, z) for q, z in line[::-2]] + [(r * .97, 0)], 32, inside, cap=False, sure=True); b.lathe([(r * throat, h * .97), (.001, h * .97)], 12, inside, cap=False, sure=True)
    for k in range(hoops): z = h * (.12 + .80 * (k / (hoops - 1)) ** .92); w = f(z); t = .017 * r; up = w + .022 * r + t * 1.7; b.lathe([(w, z - t * 1.4), (up, z - t), (up, z + t * .7), (w, z + t * 1.6)], 32, E['hoop_'], cap=False, sure=True)
    E['hoop'](b, .035 * r, r * 1.012, .038 * r, E['hoop_'], n=110, round_=16); E['hoop'](b, h * .985, r * throat * 1.12, .055 * r, E['silver'], n=48)
    return f
E['ribbed_bell'] = ribs_of
def hangs(id, tall): e = SIZES[id]['engine']; assert abs(e['joint'] - e.get('mouthUp', 0) - tall) < .003, f'{id}: the engine is {tall:.4f} m tall, and data/parts.json hangs it {e["joint"] - e.get("mouthUp", 0):.4f} m above its mouth'
def scaled(b, by): b.v = [(x * by, y * by, z * by) for x, y, z in b.v]
def black_bell(b, L): E['big_engine'](b); hangs(L, E['BIG_TALL'])
def ribbed_bell_of(b, L): by = SIZES[L]['engine']['mouth'] / .55; E['ribbed_engine'](b, .55, 1.27, .56, .30, 8, 48, [(200, .16, .93, 16), (285, .30, .93, -14), (60, .16, .93, 12)]); scaled(b, by); hangs(L, (1.27 + 1.47 * .56) * by)
def smooth_bell(b, L): by = SIZES[L]['engine']['mouth'] / E['VAC_MOUTH']; E['vacuum_engine'](b); scaled(b, by); hangs(L, E['VAC_TALL'] * by)
BELLS = [(id + ' bell', make, id) for id, make in dict(cluster_sl_96=black_bell, cluster_sl_46=ribbed_bell_of, cluster_sl_16=ribbed_bell_of, engine_sl_16=ribbed_bell_of, engine_vac_46=smooth_bell, engine_vac_16=smooth_bell, engine_vac_96=smooth_bell).items()]
def bay(b, id, foot, wide, m, segs=96, wall=.05):
    """The inside of the skirt the engines hang in, and the plate they hang from."""
    z = SIZES[id]['engine']['joint']; b.lathe([(wide - wall, z), (wide - wall, foot), (wide, foot)], segs, metal, cap=False, sure=True, smooth=False); b.lathe([(.001, z), (wide - wall, z)], segs, m, cap=False, sure=True, smooth=False)
