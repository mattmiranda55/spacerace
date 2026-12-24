"""Under the nose cap: a white collar with four thrusters, the docking ring, and the cap on its arm."""
piece('docking')
Z = 3.47
lathe('Cap line', [(1.137, Z - .030), (1.146, Z - .022), (1.137, Z - .002)], red, 192); lathe('Collar', [(1.13, Z), (1.115, Z + .012), (.735, Z + .115), (.725, Z + .10)], shell_white, 160)
lathe('Collar edge', [(1.120, Z + .006), (1.100, Z + .026), (1.082, Z + .0265), (1.075, Z + .018)], red, 160)
lean = math.atan2(.103, .38)
def on_collar(turn, r): a = math.radians(turn); return Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((r, 0, Z + .012 + (1.115 - r) * .271)) @ Matrix.Rotation(lean, 4, 'Y')
for a in (45, 135, 225, 315): q = on_collar(a, .925); lathe('Nose thruster rim', [(.118, .0), (.112, .010), (.100, .010), (.096, .002)], metal, 48, place=q); lathe('Nose thruster', [(.098, .006), (.05, .003), (.0005, .003)], soot, 48, place=q)
for a, r, s in ((0, .93, .040), (12, .93, .026), (-12, .93, .026), (180, .93, .040), (192, .93, .026), (-78, .92, .034), (-90, .92, .034), (-102, .92, .034)): q = on_collar(a, r); lathe('Sensor', [(s * 1.25, .0), (s * 1.2, .006), (s, .006)], gray, 32, place=q); lathe('Sensor glass', [(s, .005), (.0005, .007)], black, 32, place=q)
lathe('Docking base', [(.735, Z + .10), (.735, Z + .20), (.715, Z + .22), (.60, Z + .22), (.585, Z + .20), (.585, Z - .02)], metal, 144)
for r in (.690, .635): lathe('Docking seal', [(r + .014, Z + .22), (r + .009, Z + .229), (r - .009, Z + .229), (r - .014, Z + .22)], rubber, 144)
for k in range(24): a = math.radians(15 * k); block('Hook', (.050, .030, .030), black if k % 2 else metal, place=Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((.752, 0, Z + .165)), r=.005)
lathe('Soft ring', [(.60, Z + .29), (.61, Z + .30), (.60, Z + .32), (.565, Z + .32), (.555, Z + .30), (.565, Z + .29)], black, 128, closed=True)
for k in range(6): a, b = math.radians(60 * k + 6), math.radians(60 * k + 34); rod('Soft ring strut', (.60 * math.cos(a), .60 * math.sin(a), Z + .20), (.585 * math.cos(b), .585 * math.sin(b), Z + .30), .012, steel, 14)
for k in range(3):
    t = Matrix.Rotation(math.radians(120 * k + 30), 4, 'Z'); prism('Petal', rounded([(-.24, Z + .30), (.24, Z + .30), (.13, Z + .47), (-.13, Z + .47)], [.01, .01, .04, .04], 6), .548, .572, black, place=t)
lathe('Tunnel', [(.585, Z + .10), (.54, Z - .02), (.54, Z - .10)], shell_white, 96); lathe('Way in', [(.54, Z - .07), (.50, Z - .04), (.22, Z - .015), (.0005, Z - .015)], shell_white, 96); lathe('Way in rim', [(.20, Z - .014), (.19, Z + .002), (.165, Z + .002), (.160, Z - .010)], metal, 64); lathe('Way in glass', [(.160, Z - .008), (.0005, Z - .008)], black, 48)
for k in range(8): a = math.radians(45 * k + 22.5); block('Way in latch', (.07, .035, .022), metal, place=Matrix.Rotation(a, 4, 'Z') @ Matrix.Translation((.44, 0, Z - .022)), r=.006)

piece('nose cap')
CAP = [tuple(p) for p in curve([(1.13, Z + .002), (1.00, 3.73), (.83, 4.03), (.61, 4.34), (.37, 4.59), (.17, 4.73), (.0005, 4.78)], 10)]
pin = V((0, 1.19, Z + .03)); swing = Matrix.Translation(pin) @ Matrix.Rotation(math.radians(-104 if CAP_OPEN else 0), 4, 'X') @ Matrix.Translation(-pin)
lathe('Nose cap', CAP + [(max(r - .035, .0005), z - .02) for r, z in reversed(CAP)], shell_white, 224, place=swing, closed=True)
lathe('Cap inside', [(1.085, Z + .010), (1.05, Z + .05), (.86, Z + .10), (.84, Z + .16), (.0005, Z + .20)], gray, 160, place=swing)
for k in range(72): a = math.radians(5 * k); rod('Cap spoke', (.875 * math.cos(a), .875 * math.sin(a), Z + .092), (1.035 * math.cos(a), 1.035 * math.sin(a), Z + .050), .008, metal, 8, place=swing)
lathe('Cap inside ring', [(.60, Z + .172), (.58, Z + .160), (.56, Z + .176)], metal, 128, place=swing)
i = min(range(len(CAP)), key=lambda k: abs(CAP[k][1] - 4.45)); r, z = CAP[i]
for a in (-90, 90): prism('Cap slot', round_rect(.17, .045, .021), -.03, .006, black, place=swing @ frame((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), z), (math.cos(math.radians(a)) * .75, math.sin(math.radians(a)) * .75, .66)))
if CAP_OPEN:
    # The arm: two plates from the collar to the cap, and the motor between them.
    foot = V((0, .90, Z + .06)); tip = swing @ V((0, .86, Z + .10))
    for k in (-1, 1): prism('Cap arm', rounded([(foot.y - .06, foot.z), (foot.y + .10, foot.z), (pin.y + .10, pin.z + .10), (tip.y + .02, tip.z + .06), (tip.y - .06, tip.z - .02), (pin.y - .10, pin.z + .14)], .03, 5), k * .105 - .012, k * .105 + .012, black, place=Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Diagonal((1, -1, 1, 1)))
    rod('Cap motor', pin + V((-.17, -.02, .06)), pin + V((.17, -.02, .06)), .055, metal, 32); rod('Cap ram', foot + V((0, 0, .04)), (foot + tip) / 2 + V((0, .04, .10)), .022, steel, 18)
