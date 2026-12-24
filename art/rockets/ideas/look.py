"""One picture of each idea, and one of all four beside the mid-size rocket."""
distance = library('distance'); lathe('Far field', [(60000, -.5), (.0005, -.5)], grass, 96)
far = Matrix.Diagonal((1.8, 1.8, 1., 1.))
for name, of in (('1', lifter), ('2', winged), ('3', cone), ('4', bundle)): piece('view ' + name); copy(land, UP); copy(distance, UP); copy(of, UP)
piece('all'); copy(land, far); copy(distance, UP)
for of, x in ((lifter, -66), (winged, -28), (cone, 13), (bundle, 53)): copy(of, T((x, 0, 0)))
for part in ('cargo rocket', 'stand'): copy(bpy.data.collections['Mid ' + part], T((80, 0, 6.4)))
VIEWS = {'all': (camera('all', (0, -262, 14), (4, 0, 50), 46), 'all', (2200, 1400), None)}
for name, at, aim, lens_ in (('1', (46, -150, 14), 53, 43), ('2', (46, -150, 14), 53, 43), ('3', (30, -98, 14), 26, 44), ('4', (46, -150, 14), 50, 45)): VIEWS[name] = (camera('view ' + name, at, (0, 0, aim), lens_), 'view ' + name, (1400, 1800), None)
for v in VIEWS.values(): v[0].data.clip_end = 100000
