"""Saves the whole heavy lifter, booster and ship, as a Blender file to look round in: out/rockets/large/heavy lifter.blend. Set ROOT first. Run it with art/on-mini.sh art/satellites/build.py art/rockets/large/open.py."""
import bpy
SCENE, KIND = 'Large rocket', 'Large '
CABIN, ALL, HERE = ROOT + 'art/crew-cabin/', ROOT + 'art/rockets/', ROOT + 'art/rockets/large/'
R, GROUND = 5.0, -13.0
for step in (CABIN + 'kit', CABIN + 'space', CABIN + 'skin', ROOT + 'art/satellites/common', ALL + 'common', HERE + 'steel', ALL + 'shapes', HERE + 'engines', HERE + 'gear', HERE + 'lifter'):
    exec(compile(open(step + '.py').read(), step + '.py', 'exec'), globals()); print(step.split('/')[-1], 'built', flush=True)
piece('booster'); copy(lift_down, UP)
piece('ship'); lifter_ship_at(T((0, 0, LIFT_TOP)))
# Only what the rocket is made of goes in the file.
for other in list(bpy.data.scenes):
    if other != scene(): bpy.data.scenes.remove(other)
for _ in range(4): bpy.data.orphans_purge(do_recursive=True)
# Light on a slow computer: plain shading, in the paint's own colors.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D': v = area.spaces.active; v.shading.type = 'SOLID'; v.shading.color_type = 'MATERIAL'; v.clip_start, v.clip_end = .1, 2000; v.overlay.show_extras = False
import os
os.makedirs(ROOT + 'out/rockets/large', exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=ROOT + 'out/rockets/large/heavy lifter.blend', compress=True)
print('OBJECTS', [(c.name, len(c.objects)) for c in scene().collection.children])
