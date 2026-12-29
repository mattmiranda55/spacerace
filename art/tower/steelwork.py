"""Paint and girders for the tower and the pad."""
mount_gray = paint('mount gray', '#7a7f84', .5, .3, edge=.01, wear=.4); pale = paint('pale concrete', '#b9b5aa', .82, edge=.01, grain=.4, grain_size=30, wear=.3); scorch = paint('trench dark', '#2b2a28', .9, edge=0)
grate = paint('deck grating', '#5a5f64', .6, .4, edge=0, grain=.5, grain_size=60, wear=.3); pipe_blue = paint('water pipe', '#4d7f96', .45, edge=.004, wear=.25); rubber = paint('rubber', '#17181a', .75, edge=0); lamp_white = paint('flood lamp', '#fff3df', glow=6.); lamp_red = paint('warning lamp', '#ff3322', glow=5.)
def beam(a, b, w, m, h=None):
    """A square girder. h is its height when that differs from its width."""
    a, b = V(a), V(b); d = (b - a).normalized(); return sweep('Beam', [a, b], round_rect(w, h or w, min(w, h or w) * .12), m, up=(0, 0, 1) if abs(d.z) < .9 else (1, 0, 0))
def boxes(name, items, m, place=None):
    """Many plain boxes in one mesh, each as its middle and its size."""
    v, f = [], []
    for x, y, z, a, b, c in items:
        n = len(v); v += [(x + i * a / 2, y + j * b / 2, z + k * c / 2) for k in (-1, 1) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f += [tuple(n + e for e in q) for q in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
    return thing(name, v, f, m, smooth=0, place=place)
def railing(a, b, m, place=UP, tall=1.15):
    """Posts and two bars between two points on a floor."""
    a, b = V(a), V(b); n = max(1, round((b - a).length / 1.5))
    for k in range(n + 1): p = a.lerp(b, k / n); rod('Rail post', p, p + V((0, 0, tall)), .035, m, 8, place=place)
    for e in (tall * .5, tall): rod('Rail', a + V((0, 0, e)), b + V((0, 0, e)), .035, m, 8, place=place)
cut_ = carve
def carve(o, tools):
    """Cuts also in a library, which has to be in the scene while that happens."""
    own = scene().collection; out_of = INTO.name not in own.children
    if out_of: own.children.link(INTO); scene().view_layers[0].update()
    cut_(o, tools)
    if out_of: own.children.unlink(INTO)
