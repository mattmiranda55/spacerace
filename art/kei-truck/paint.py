"""The truck's paint."""
white = paint('body white', '#e9e6dc', .34, edge=.003, coat=.5, wear=.18); red = paint('stripe red', '#b8401f', .36, edge=0, coat=.4); navy = paint('letters navy', '#1f3552', .4, edge=0)
bed_white = paint('bed white', '#dcd8cc', .48, edge=.002, wear=.42); frame_gray = paint('frame gray', '#8f8f8a', .55, .1, edge=.002, wear=.5); under_black = paint('under black', '#1b1c1e', .7, edge=.002, wear=.3)
plastic = paint('bumper plastic', '#34373b', .62, edge=.004, grain=.25, grain_size=700, wear=.2); dark = paint('dark plastic', '#1d1e20', .55, edge=.002, grain=.2, grain_size=900); rubber = paint('rubber', '#121315', .82, edge=.002, grain=.3, grain_size=300)
steel = paint('wheel steel', '#cfccc2', .38, .15, edge=.002, coat=.2, wear=.4); metal = paint('plain metal', '#9a9c9d', .38, .85, edge=.001, wear=.3); mirror = paint('mirror', '#e8eaec', .03, 1., edge=0)
dash = paint('dash gray', '#77756e', .7, edge=.004, grain=.4, grain_size=900); card = paint('door card', '#7d7a72', .75, edge=.004, grain=.3, grain_size=700); cloth = paint('seat cloth', '#5f7078', .92, edge=.006, grain=.8, grain_size=500, mottle='#53636b'); vinyl = paint('seat vinyl', '#3a4247', .6, edge=.004, grain=.3, grain_size=600)
roof_lining = paint('roof lining', '#bdb8aa', .9, edge=.002, grain=.5, grain_size=600); mat_ = paint('floor mat', '#232527', .9, edge=.002, grain=.7, grain_size=220)
amber = paint('amber lens', '#d25f08', .12, edge=0, coat=1.); tail_red = paint('red lens', '#a01212', .12, edge=0, coat=1.); dial = paint('dial', '#0c0d0e', .4, edge=0); dial_white = paint('dial marks', '#e9ede6', .5, glow=.6)
lamp = paint('lamp glow', '#fff1d6', glow=2.2); bright = paint('lamp bowl', '#dfe3e6', .10, 1., edge=0)

def clear(name, color, rough=.0, through=.96):
    """Glass. Light goes straight through, so what's behind it stays sharp and lit."""
    m = paint(name, color, rough, edge=0); t = m.node_tree; n, l = t.nodes, t.links; n.clear(); out_ = n.new('ShaderNodeOutputMaterial'); shine, see = n.new('ShaderNodeBsdfGlossy'), n.new('ShaderNodeBsdfTransparent'); see.inputs[0].default_value = linear(color); shine.inputs['Roughness'].default_value = .02
    f = n.new('ShaderNodeLayerWeight'); p = n.new('ShaderNodeMath'); p.operation = 'POWER'; p.inputs[1].default_value = 5; l.new(f.outputs['Facing'], p.inputs[0]); r = n.new('ShaderNodeMapRange'); r.inputs['To Min'].default_value = .035; r.inputs['To Max'].default_value = .9; l.new(p.outputs[0], r.inputs['Value']); mix_ = n.new('ShaderNodeMixShader'); l.new(r.outputs[0], mix_.inputs[0]); l.new(see.outputs[0], mix_.inputs[1]); l.new(shine.outputs[0], mix_.inputs[2]); l.new(mix_.outputs[0], out_.inputs[0]); return m
glass = clear('window glass', '#eef3f0'); lens = clear('lamp glass', '#f4f7f7')
UP = Matrix.Identity(4); T = Matrix.Translation
def turned(axis, degrees): return Matrix.Rotation(math.radians(degrees), 4, axis)
ALONG_Y = turned('X', -90)  # Lays a lathe on its side, pointing along y.
ALONG_X = turned('Y', 90)
