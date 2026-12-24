"""Plain ground for pictures in daylight: concrete, then grass out to the horizon. GROUND, how far down it is, comes from build.py."""
concrete = paint('concrete', '#8f8c85', .85, edge=.01, grain=.5, grain_size=30, wear=.35); grass = paint('grass', '#5c5a30', .95, edge=0, mottle='#77713f', grain_size=.05); steel = paint('mount steel', '#5b6066', .55, .3, edge=.01, wear=.4)
land = library('land')
lathe('Field', [(4000, GROUND - .06), (.0005, GROUND - .06)], grass, 96); lathe('Apron', [(60, GROUND - .05), (59.9, GROUND), (.0005, GROUND)], concrete, 128)
for r in (24, 42): lathe('Joint', [(r - .03, GROUND + .004), (r + .03, GROUND + .004)], dark_seam, 160)
for k in range(12): a = turned('Z', 30 * k + 11); block('Joint', (54, .05, .004), dark_seam, place=a, at=(32, 0, GROUND + .003))
