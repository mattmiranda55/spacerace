"""The upper stage, and what rides on it: a ring of satellites, or the crew capsule."""
upper = library('upper stage')
lathe('Upper tanks', [(R - .10, .16), (R - .10, .0), (R - .012, .0), (R, .012), (R, UPPER - .02), (R - .02, UPPER), (R - .14, UPPER), (R - .14, UPPER - .30)], paint_white, 256)
lathe('Upper dome', [(R - .12, .20), (1.9, .10), (1.3, .02), (.6, -.01), (.0005, -.02)], silver, 128); lathe('Upper lid', [(R - .13, UPPER - .28), (1.7, UPPER - .16), (.9, UPPER - .09), (.0005, UPPER - .07)], silver, 128)
copy(vacuum_engine, T((0, 0, -.02)))
for k in range(4): a = math.radians(90 * k + 32); lathe('Gas bottle', [(.0005, -.56), (.17, -.52), (.25, -.40), (.27, -.22), (.27, .04), (.25, .20)], copv, 40, place=T((1.55 * math.cos(a), 1.55 * math.sin(a), -.10))); lathe('Bottle band', [(.275, -.14), (.278, -.10), (.275, -.06)], alu, 40, place=T((1.55 * math.cos(a), 1.55 * math.sin(a), -.10)))
for a in (60, 150, 330): cable([(1.7 * math.cos(math.radians(a + e)), 1.7 * math.sin(math.radians(a + e)), .02 - .10 * abs(math.sin(e / 14))) for e in (0, 12, 26, 40)], .03, alu)
band(.02, .22, shade_white, .012); band(UPPER - .28, .22, shade_white, .012); studs([body(5 * k, z) @ T((0, .012, 0)) for z in (.13, UPPER - .17) for k in range(72)], .017)
for z in (2.35, 4.7, 7.05): weld(z)
raceway(-146, .7, UPPER - .6, bumps=(2.7, 5.4)); raceway(34, .7, UPPER - .6)
stacked('RACE', 60, 7.6, 1.2, 1.4); flag(-68, 7.3, .95, body); words('SPACE RACE', -90, 4.4, .62, letter, body, spread=1.1, cut=.08)
for a in (-20, 160): lathe('Vent', [(.10, -.01), (.10, .05), (.085, .055), (.07, .05), (.07, .0), (.0005, .0)], alu, 32, place=body(a, .75) @ LAID)

SLABS, LEVELS, SEAT = 14, 5, .62
cargo = library('cargo')
lathe('Payload cone', [(2.12, .0), (2.16, .0), (2.16, .05), (2.10, .06), (1.10, SEAT - .10), (1.10, SEAT - .02)], gold, 128); lathe('Payload ring', [(2.17, .0), (2.17, .055), (2.09, .07), (2.08, .0)], alu, 128); lathe('Payload deck', [(1.16, SEAT - .06), (1.16, SEAT - .02), (.0005, SEAT - .02)], alu, 96)
top = SEAT + 1.56 * LEVELS; lathe('Column', [(1.05, SEAT - .02), (1.05, top - .02), (1.0, top + .02), (.0005, top + .02)], hull, 128)
for level in range(LEVELS):
    for y in (.16, 1.34): z = SEAT + 1.56 * level + y; lathe('Column ring', [(1.05, z - .045), (1.12, z - .038), (1.12, z + .038), (1.05, z + .045)], alu, 128)
    for k in range(SLABS):
        arm = turned('Z', 360 / SLABS * (k + .5 * (level % 2)))
        for y in (.16, 1.34):
            z = SEAT + 1.56 * level + y
            for j in (-1, 1): block('Arm', (.72, .045, .050), alu, place=arm, r=.005, at=(1.42, j * .24, z))
            block('Arm plate', (.030, .70, .075), alu, place=arm, r=.006, at=(1.785, 0, z))
        copy(bpy.data.collections['Satellite slab packed'], arm @ frame((1.98, 0, SEAT + 1.56 * level + .76), (1, 0, 0)) @ turned('X', -90))

crew = library('crew top')
lathe('Trunk adapter', [(R, .0), (R, .10), (2.14, .52), (2.14, .60), (2.02, .60)], shade_white, 192); studs([frame(((R + .002) * math.cos(math.radians(6 * k)), (R + .002) * math.sin(math.radians(6 * k)), .05), (math.cos(math.radians(6 * k)), math.sin(math.radians(6 * k)), 0)) for k in range(60)], .015)
for c_ in [x for x in bpy.data.collections if x.name.startswith('Cabin ')]: copy(c_, T((0, 0, .58 + 4.55)))
