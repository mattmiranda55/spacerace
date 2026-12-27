"""Thick gloves on a large metal wrist ring, on the launch suit's hands."""
FAT = .0024
def cuff(s_):
    k = side(s_); a = flip(JOINTS['wrist'], k); q = Matrix.Translation(a) @ flip(ARM, k).to_track_quat('Z', 'Y').to_matrix().to_4x4(); arm = lambda o: rigid(o, s_ + 'LowerArm')
    arm(lathe('Cuff', [(.0660, -.112), (.0745, -.112), (.0775, -.107), (.0750, -.074), (.0690, -.048), (.0600, -.046)], bone, 72, place=q)); arm(lathe('Cuff band', [(.0755, -.094), (.0785, -.093), (.0780, -.083), (.0750, -.082)], cord, 72, place=q)); arm(lathe('Wrist ring', [(.0560, -.050), (.0655, -.050), (.0680, -.047), (.0680, -.031), (.0655, -.028), (.0500, -.027)], steel, 72, place=q))
    arm(lathe('Wrist seal', [(.0560, -.029), (.0600, -.024), (.0560, -.018), (.0580, -.012), (.0500, -.004), (.0430, .002)], ribs, 64, place=q)); arm(block('Wrist latch', (.018, .012, .015), stripe, place=q @ Matrix.Rotation(math.radians(200 if k > 0 else -20), 4, 'Z'), at=(.0685, 0, -.039), r=.003))
exec(compile(open(HERE + 'gloves.py').read(), 'gloves.py', 'exec'), globals())
