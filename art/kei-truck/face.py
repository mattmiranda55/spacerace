"""The front: bumper, lamps and wipers. Then the paint on the sides."""
INTO = bpy.data.collections[KIND + 'cab']
def around(z, x_end, off=0.):
    """Points on the skin from the right side, round the front, to the left side."""
    r = ring(level(z), -off); return sorted([p for p in r if p.x >= x_end], key=lambda p: math.atan2(p.y, p.x - .2))
def belt(name, z, x_end, prof, m, off=0.): return sweep(name, around(z, x_end, off), prof, m, smooth=50)
def on_band(y, z, off): q = on_front(y, z); q.translation = q @ V((0, off, 0)); return q
def letters(text, size, m, at, spread_=1.05):
    """Flat words. at turns (right, up) in meters into a place."""
    c = bpy.data.curves.new('Words', 'FONT'); c.body = text; c.font = font; c.size = size; c.space_character = spread_; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new('Words', c); scene().collection.objects.link(o); scene().view_layers[0].update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o, do_unlink=True)
    for p in me.vertices: p.co = at(p.co.x, p.co.y)
    me.materials.clear(); me.materials.append(m); o = bpy.data.objects.new('Words', me); o.visible_shadow = False; INTO.objects.link(o); return o

belt('Bumper', .435, .350, [tuple(p) for p in rounded([(-.02, -.125), (.020, -.125), (.052, -.050), (.052, .060), (.036, .105), (-.02, .105)], [0, .03, .05, .05, .02, 0], 5)], plastic)
belt('Bumper line', .435, .352, [(.050, .010), (.0555, .012), (.0555, .020), (.050, .022)], dark)
sweep('Grille', [V((front_x(y, .43) + .046, y, .385)) for y in [-.41 + .82 * i / 24 for i in range(25)]], round_rect(.022, .080, .006), under_black)
for k in range(3): sweep('Grille slat', [V((front_x(y, .43) + .056, y, .362 + .023 * k)) for y in [-.40 + .8 * i / 16 for i in range(17)]], round_rect(.020, .009, .003), plastic)
for y in [-.36 + .09 * k for k in range(9)]: block('Grille post', (.012, .008, .07), plastic, at=(front_x(y, .43) + .055, y, .385))
BAND = .79
band_ = belt('Lamp band', BAND, .405, [(-.01, -.088), (.006, -.088), (.0125, -.080), (.0125, .080), (.006, .088), (-.01, .088)], dark)
LAMPS = [T(on_band(s * .465, BAND, .012).translation) @ turned('Z', s * -7) @ ALONG_X for s in (-1, 1)]  # They face ahead, not along the bend.
wells = [lathe('Well', [(.0005, -.030), (.069, -.030), (.069, .05), (.0005, .05)], dark, 48, caps=True, place=q) for q in LAMPS]; cut(band_, wells); cut(shell, wells); gone(*wells)
for s, q in zip((-1, 1), LAMPS):
    lathe('Lamp ring', [(.080, -.03), (.080, .012), (.076, .018), (.068, .018), (.066, .010)], bright, 64, place=q); lathe('Lamp bowl', [(.066, .012), (.060, -.008), (.040, -.022), (.014, -.027), (.0005, -.027)], bright, 64, place=q); lathe('Bulb', [(.0005, .002), (.009, -.002), (.011, -.010), (.008, -.027)], lamp, 24, place=q)
    lathe('Lamp glass', [(.067, .012), (.055, .021), (.030, .027), (.0005, .029)], lens, 64, place=q)
    for k in range(-3, 4): h = math.sqrt(.060 ** 2 - (.017 * k) ** 2); rod('Lamp rib', q @ V((-h, .017 * k, .0125)), q @ V((h, .017 * k, .0125)), .0014, lens, 6)
    turn = [p for p in around(BAND, .43, .010) if s * p.y > .572]; sweep('Turn lamp', turn, [(-.004, -.052), (.008, -.052), (.013, -.046), (.013, .046), (.008, .052), (-.004, .052)], amber)
    low = [p for p in around(.435, .40, .044) if .47 < s * p.y < .62]; sweep('Low lamp', low, [(-.004, -.022 + .035), (.011, -.020 + .035), (.011, .020 + .035), (-.004, .022 + .035)], amber)
letters('SPACE RACE', .060, white, lambda u, v: on_front(u, BAND + v) @ V((0, .0138, 0)), 1.25)
sweep('Cowl', [on_front(y, 1.128).translation for y in [-.655 + 1.31 * k / 30 for k in range(31)]], [(-.013, -.008), (.013, -.008), (.011, .006), (-.011, .006)], dark, up=[on_front(y, 1.128).col[1].xyz for y in [-.655 + 1.31 * k / 30 for k in range(31)]])
for y0, y1 in ((.52, -.04), (-.06, -.60)):  # Wipers, parked low on the glass.
    lathe('Wiper foot', [(.020, 0), (.018, .018), (.010, .026), (.0005, .026)], dark, 24, place=on_front(y0, 1.128) @ turned('X', -90)); way = [on_front(y0 + (y1 - y0) * t, 1.140 + .085 * math.sin(t * 1.9)) @ V((0, .022, 0)) for t in [k / 14 for k in range(15)]]; sweep('Wiper arm', way[:9], round_rect(.011, .007, .003), dark)
    sweep('Wiper blade', [on_front(y0 + (y1 - y0) * t, 1.205 + .012 * math.sin(3 * t)) @ V((0, .009, 0)) for t in [.10 + .9 * k / 14 for k in range(15)]], round_rect(.007, .012, .002), dark); m0 = on_front(y0 + (y1 - y0) * .55, 1.21); rod('Wiper joint', m0 @ V((0, .010, 0)), way[8], .005, dark, 10)

def strip(name, x0, x1, z0, z1, m, s, lift=.0016):
    n = max(2, round(abs(x1 - x0) / .03)); q = [[on_side(x0 + (x1 - x0) * k / n, z, s) @ V((0, lift, 0)) for k in range(n + 1)] for z in (z0, (z0 + z1) / 2, z1)]; w = n + 1; return thing(name, sum(q, []), [(j * w + k, j * w + k + 1, (j + 1) * w + k + 1, (j + 1) * w + k) for j in range(2) for k in range(n)], m)
STRIPE = (.765, .825)
def planet(at, size, m, gap):
    """The game's own mark. at turns (right, up) in meters into a place."""
    def disc(x, y, r, lift, m): thing('Mark', [at(x + r * math.cos(2 * math.pi * k / 48), y + r * math.sin(2 * math.pi * k / 48), lift) for k in range(48)], [tuple(range(48))], m, smooth=0).visible_shadow = False
    tilt = .42; way = lambda a, r: (size * .60 * r * math.cos(a), size * .19 * r * math.sin(a)); lean = lambda p: (p[0] * math.cos(tilt) - p[1] * math.sin(tilt), p[0] * math.sin(tilt) + p[1] * math.cos(tilt)); disc(0, 0, size * .32, .0018, m)
    for wide, lift, c in ((.17, .0023, gap), (.075, .0028, m)): thing('Mark', [at(*lean(way(math.radians(128 + 284 * k / 90), r)), lift) for k in range(91) for r in (1 - wide, 1 + wide)], [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(90)], c, smooth=0).visible_shadow = False
    disc(*lean(way(-.75, 1)), size * .062, .0033, red)
for s, side in ((1, 'left'), (-1, 'right')):
    INTO = bpy.data.collections[KIND + 'cab']; strip('Stripe', .378, .455, *STRIPE, red, s); strip('Stripe', -.512, -.4835, *STRIPE, red, s)
    INTO = bpy.data.collections[KIND + 'door ' + side]; strip('Stripe', -.4775, .3725, *STRIPE, red, s); planet(lambda u, v, lift, s=s: on_side(.02 - s * u, .985 + v, s) @ V((0, lift, 0)), .20, navy, white)
