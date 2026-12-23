"""A map of the coast, as how far inside the land each spot is, in kilometers. Red is near the pad, green is far, and blue is near without the sandy islands. The game's Earth is a tenth of real size, so a degree is 11 km."""
import numpy as np
HOME, DEGREE = (35.25, -75.53), 637.1 * math.pi / 180
def km(p): return ((p[1] - HOME[1]) * math.cos(math.radians(HOME[0])) * DEGREE, (p[0] - HOME[0]) * DEGREE)
# Rough points, latitude and longitude.
BANKS = [(36.92, -76.0), (36.55, -75.87), (36.07, -75.69), (35.9, -75.59), (35.77, -75.52), (35.59, -75.46), (35.42, -75.48)], [(35.22, -75.63), (35.19, -75.77), (35.07, -75.99), (34.88, -76.27), (34.6, -76.52), (34.69, -76.7), (34.64, -77.1)]
INLETS = [(35.775, -75.525), (35.19, -75.75), (35.07, -76.01), (34.86, -76.31), (34.69, -76.67)]
MAIN = [(60, -64), (52, -55.7), (47, -53), (46.7, -60), (43.6, -65.6), (45.2, -66), (43.8, -69.5), (42.3, -71), (41.75, -70), (41.4, -71.3), (41.2, -73), (40.9, -72.2), (40.55, -74), (39.4, -74.4), (38.95, -74.9), (39.5, -75.5), (38.8, -75.1), (37.9, -75.4), (37.15, -75.95),
    (38.2, -75.8), (39.4, -76.1), (38.3, -76.4), (37, -76.35), (36.9, -76.05), (36.55, -75.95), (36.25, -75.85), (36.05, -76.0), (36.05, -76.5), (35.93, -76.0), (35.65, -75.8), (35.4, -76.1), (35.35, -76.5), (35.1, -76.6), (34.98, -76.4), (34.75, -76.65), (34.62, -77.15), (34.2, -77.8), (33.85, -78), (33.85, -78.6), (33.2, -79.2), (32.6, -80), (32, -80.9), (31, -81.4), (30, -81.3), (28.5, -80.55), (27, -80.05), (25.8, -80.15), (25.15, -80.7), (26, -81.8), (27.8, -82.8), (29.1, -83.1), (30, -84), (29.7, -85.3), (30.4, -87.5), (30.2, -89.4), (29.1, -89.3), (29.6, -91.5), (29.7, -94), (28, -97), (22, -97.7), (18.5, -95), (21, -90), (21, -87), (16, -88), (15.8, -84), (9, -82), (9, -79), (12, -72), (10, -62), (5, -52), (-5, -35), (-23, -42), (-35, -57), (-54, -68), (-18, -71), (-5, -81), (8, -80), (15, -95), (23, -110), (34, -119), (48, -125), (60, -147), (72, -128)]
def away(X, Y, pts, closed):
    pts = np.array(pts); d = np.full(X.shape, 1e9); inside = np.zeros(X.shape, bool); n = len(pts)
    for i in range(n if closed else n - 1):
        a, b = pts[i], pts[(i + 1) % n]; e = b - a; t = np.clip(((X - a[0]) * e[0] + (Y - a[1]) * e[1]) / (e @ e), 0, 1); d = np.minimum(d, np.hypot(X - a[0] - t * e[0], Y - a[1] - t * e[1]))
        if a[1] != b[1]: inside ^= ((a[1] > Y) != (b[1] > Y)) & (X < a[0] + (Y - a[1]) * e[0] / e[1])
    return d, inside
def coast(half, size):
    q = (np.arange(size) + .5) / size * 2 * half - half; X, Y = np.meshgrid(q, q); d, inside = away(X, Y, [km(p) for p in MAIN], True); land = np.where(inside, d, -d)
    # The site is on the ocean side of the banks, on a straight stretch with the waterline 220 m east of the pad.
    line = [km(p) for p in BANKS[0]] + [(-.33, 2.6), (-.33, -1.6)] + [km(p) for p in BANKS[1]]; strip = .55 - away(X, Y, line, False)[0]
    for p in INLETS: x, y = km(p); strip = np.minimum(strip, np.hypot(X - x, Y - y) - .35)
    return np.maximum(land, strip), land
def save_floats(name, rgb):
    """rgb is height x width x 3, bottom row first."""
    h, w = rgb.shape[:2]; im = bpy.data.images.new(name, w, h, float_buffer=True); im.use_half_precision = True; im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.concatenate([rgb, np.ones((h, w, 1))], 2).astype(np.float32).ravel()); im.filepath_raw = SITE + name; im.file_format = 'OPEN_EXR'; im.save(); bpy.data.images.remove(im)
(near, mainland), (wide, _) = coast(32, 512), coast(400, 512)
save_floats('Coast.exr', np.stack([near, wide, mainland], 2))
