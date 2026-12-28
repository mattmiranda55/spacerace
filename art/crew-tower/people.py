"""Two astronauts for the pictures, to judge the size by. Set ROOT first. It saves them to a file under out/, as they take longer to build than the tower."""
import bpy, os
A = {'ROOT': ROOT, '__name__': 'astronaut'}; exec(compile(open(ROOT + 'art/astronaut/build.py').read(), 'build.py', 'exec'), A)
bpy.context.window_manager.windows[0].scene = A['scene'](); keep = []
for name in ('stand', 'walk'):
    p = A[name]()
    if p: p.show()
    c = bpy.data.collections.new('Person ' + name); keep.append(c)
    for n, m in A['frozen'](): c.objects.link(bpy.data.objects.new(f'Person {name} {n}', m))
os.makedirs(ROOT + 'out/crew-tower', exist_ok=True); bpy.data.libraries.write(ROOT + 'out/crew-tower/people.blend', set(keep), compress=True); print('people built')
