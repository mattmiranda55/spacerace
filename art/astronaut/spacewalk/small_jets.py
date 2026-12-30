"""Small jets on the corners of the suit's own pack, for getting back to the ship without the big jet pack, like NASA's SAFER. They hold 1.4 kg of nitrogen. Run after build.py and jetpack.py."""
piece('small jets')
def small_nozzle(at_, d):
    q = moved(*at_) @ V(d).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    on(lathe('Small nozzle', [(.0125, -.003), (.0125, .0045), (.0108, .0055), (.0098, .0045), (.0045, -.007), (.0005, -.007)], nozzle_, 24, place=q)); on(lathe('Small bore', [(.0048, -.0062), (.0005, -.0062)], bore, 16, place=q))
for k in (-1, 1):
    x, y = k * .183, .292
    for z, up in ((MIDDLE + .235, 1), (MIDDLE - .235, -1)):
        on(block('Small jet block', (.050, .078, .082), white_, at=(x, y, z), r=.010)); on(block('Small jet band', (.0515, .0795, .008), orange_, at=(x, y, z - up * .028), r=.002))
        small_nozzle((x + k * .0245, y, z + up * .012), (k, 0, 0)); small_nozzle((x, y + .0385, z + up * .012), (0, 1, 0)); small_nozzle((x, y - .0385, z + up * .012), (0, -1, 0)); small_nozzle((x, y, z + up * .0405), (0, 0, up))
    on(sweep('Small jet line', rounded([V((x - k * .008, y + .012, MIDDLE - .200)), V((x - k * .014, y + .020, MIDDLE)), V((x - k * .008, y + .012, MIDDLE + .200))], .06, 8, False), circle(.0055, 12), dark_))
SMALL_JETS = list(INTO.objects)
