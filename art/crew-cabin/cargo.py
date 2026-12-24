"""What's stowed under the seats."""
canvas = paint('canvas', '#d9d3c4', .9, grain=.6, grain_size=900, edge=0)
case = paint('case', '#c3c5c6', .38, .55, grain=.08, grain_size=700)
piece('cargo')
def bag(at, size, turn=0.):
    x, y, z = size; q = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z'); o = block('Bag', size, canvas, place=q, at=(0, 0, z / 2), r=.05)
    for u in (-.27, .27):
        ring = rounded([(u * x, -y / 2 - .002, .0), (u * x, -y / 2 - .002, z + .002), (u * x, y / 2 + .002, z + .002), (u * x, y / 2 + .002, 0)], .05, 8, False); sweep('Bag strap', ring, round_rect(.034, .005, .002, 2), strap, up=[(p - V((u * x, 0, z / 2))).normalized() for p in ring], place=q)
        block('Bag buckle', (.044, .008, .036), steel, place=q, at=(u * x, -y / 2 - .006, z * .55), r=.003)
    ring = rounded([(-x / 2 - .002, 0, 0), (-x / 2 - .002, 0, z + .005), (x / 2 + .002, 0, z + .005), (x / 2 + .002, 0, 0)], .05, 8, False); sweep('Bag strap', ring, round_rect(.034, .005, .002, 2), strap, up=[(p - V((0, 0, z / 2))).normalized() for p in ring], place=q)
bag((-.56, .42, .015), (.46, .52, .27), 6); bag((.56, .42, .015), (.46, .52, .27), -6); bag((-.55, .44, .285), (.38, .42, .13), 2)
q = Matrix.Translation((0, .50, .015)); block('Locker', (.40, .56, .36), case, place=q, at=(0, 0, .18), r=.012)
for z in (.095, .265):
    prism('Locker door', round_rect(.355, .145, .014), -.012, .0, case, place=q @ Matrix.Translation((0, -.28, z)))
    prism('Locker latch', round_rect(.075, .030, .008), -.018, -.004, darker, place=q @ Matrix.Translation((0, -.28, z + .035)))
    prism('Locker label', round_rect(.10, .026, .003), -.0135, -.004, white, place=q @ Matrix.Translation((-.10, -.28, z - .035)))
for x in (-.17, .17):
    for y in (-.2, .2): lathe('Bolt', [(.010, 0), (.010, .005), (.0005, .006)], steel, 16, place=q @ Matrix.Translation((x, y, .36)))
sweep('Locker handle', rounded([(-.07, -.05, .36), (-.07, -.05, .395), (.07, -.05, .395), (.07, -.05, .36)], .016, 6, False), circle(.008, 12), orange, up=(0, 1, 0), place=q)
