"""Small things on the suit: an air port, a leg pocket, patches, a zip pull."""
# Name on the chest, a round patch on the right arm, a flag on the left.
q = stuck((.082, -1, 1.300 + SOLE), (.082, 0, 1.300 + SOLE)); patch_on(q, round_rect(.082, .024, .004), coal, .0016, 'Name patch'); write('CREW', q, .017, thread, .0024)
for k in (-1, 1): c_ = flip(JOINTS['shoulder'] + ARM * .105, k); (moon_patch if k < 0 else flag)(stuck(c_ + V((k * .4, -.10, .30)), c_, flip(-ARM, k)))
# The air and power port on the right thigh.
q = stuck((-.60, -.50, .745 + SOLE), (-.090, -.02, .745 + SOLE)); leg_ = lambda o: rigid(o, 'RightUpperLeg'); r_ = q @ Matrix.Rotation(-math.pi / 2, 4, 'X'); patch_on(q, round_rect(.074, .098, .016), coal, .0022, 'Port base')
for z, r in ((.018, .0205), (-.026, .0130)): t = r_ @ Matrix.Translation((0, -z, 0)); leg_(lathe('Port', [(r + .004, -.004), (r + .004, .006), (r + .002, .008), (r, .008), (r - .002, .004), (.0005, .004)], steel, 40, place=t)); leg_(lathe('Port cap', [(r - .002, .003), (r - .003, .0085), (.0005, .0095)], cord if r > .015 else trimc, 32, place=t))
# A pocket on the left one.
q = stuck((.60, -.50, .730 + SOLE), (.090, -.02, .730 + SOLE)); patch_on(q, round_rect(.092, .125, .012), bone, .0060, 'Pocket'); patch_on(q @ Matrix.Translation((0, 0, .044)), round_rect(.096, .042, .010), stone, .0100, 'Pocket flap'); patch_on(q @ Matrix.Translation((0, 0, .030)), round_rect(.024, .008, .003), cord, .0116, 'Pocket tab')
a, b = ZIP; t = .93; x = a.lerp(b, t); q = stuck((x.x, -1, x.z), (x.x, 0, x.z)); o = block('Zip pull', (.010, .005, .034), cord, place=q @ Matrix.Rotation(math.atan2(a.x - b.x, a.z - b.z) * -1, 4, 'Y'), at=(0, .006, -.016), r=.002); SKIN.wear(o)
