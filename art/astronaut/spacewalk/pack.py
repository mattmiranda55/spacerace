"""The life-support pack: two tanks under a soft cover with cooling fins between them, and a grab rail down each side."""
fin = paint('pack fins', '#8f949a', .38, .9, edge=0); MIDDLE = 1.300 + SOLE
def pack(p):
    q = np.stack([np.abs(p[..., 0]), p[..., 1], p[..., 2] - MIDDLE], -1); z = q[..., 2]; wide = .176 - .030 * step(-.10, -.30, z) - .022 * step(.16, .30, z); d = np.stack([q[..., 0] - wide + .05, np.abs(q[..., 1] - .238) - .078 + .05, np.abs(z) - .300 + .05], -1); box = np.linalg.norm(np.maximum(d, 0), axis=-1) + np.minimum(d.max(-1), 0) - .05
    return grow(box * .97, capsule(q, (.096, .282, -.185), (.092, .272, .190), .082, .076), .035)
def flanks(p): return np.abs(p[..., 0]) - .150 + .35 * np.maximum(p[..., 1] - .27, 0) 
def foot_(p): return 1.060 + SOLE - p[..., 2]
def puff(p): z = p[:, 2]; return .0030 * noise(np.stack([p[:, 0] / .06, p[:, 1] / .09, z / .09], -1)) + .0012 * noise(p / .025) - .0022 * np.exp(-(flanks(p) / .005) ** 2) - .0022 * np.exp(-(foot_(p) / .005) ** 2)
piece('pack'); on_suit = lambda o: rigid(o, 'Chest'); v, f, rest = solid(pack, (-.23, .12, .96), (.23, .40, 1.68), .0062, (foot_, flanks), detail=puff); m = rest[f].mean(1); kind = np.where((flanks(m) > 0) | (foot_(m) > 0), 1, 0); PACK = skinned('Pack', v, f, [bone, coal], kind); on_suit(PACK); a_, _ = borders(f, kind); cords('Pack seam', v, normals(v, f), a_, circle(.0022, 8), black, on_suit, .0004)
# Cooling fins in the groove between the tanks.
on_suit(block('Fin plate', (.104, .040, .330), trimc, place=Matrix.Translation((0, .337, MIDDLE + .010)), r=.006))
for i in range(11): on_suit(block('Fin', (.090, .016, .0100), fin, place=Matrix.Translation((0, .3595, MIDDLE - .130 + i * .028)), r=.0018))
for k in (-1, 1):
    x = k * .176; on_suit(sweep('Grab rail', rounded([V((x - k * .020, .245, MIDDLE + .150)), V((x + k * .040, .245, MIDDLE + .150)), V((x + k * .040, .245, MIDDLE - .110)), V((x - k * .020, .245, MIDDLE - .110))], .022, 8, False), circle(.0085, 14), cord, up=(0, 1, 0)))
    for z in (.150, -.110): on_suit(lathe('Rail foot', [(.0005, .010), (.0150, .010), (.0165, .006), (.0165, -.006)], steel, 32, place=Matrix.Translation((x, .245, MIDDLE + z)) @ Matrix.Rotation(k * math.pi / 2, 4, 'Y')))
    on_suit(lathe('Tank valve', [(.0190, -.02), (.0190, .010), (.0165, .013), (.0165, .026), (.0145, .029), (.0005, .029)], steel if k > 0 else trimc, 40, place=Matrix.Translation((k * .092, .262, MIDDLE + .292))))
on_suit(rod('Antenna', (.120, .215, MIDDLE + .27), (.128, .222, MIDDLE + .455), .0028, trimc, 12)); on_suit(lathe('Antenna foot', [(.0095, -.01), (.0095, .012), (.0050, .022), (.0005, .022)], trimc, 24, place=Matrix.Translation((.120, .215, MIDDLE + .285))))
