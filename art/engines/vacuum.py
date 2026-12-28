"""The engine for space: a long, wide, completely smooth bell under the same kind of pumps as the ribbed one. Smaller than the large rocket's black engine. Meters, with the mouth at 0, then hung from its joint."""
VAC_MOUTH, VAC_BELL, VAC_TOP = .95, 2.15, .66; VAC_TALL = VAC_BELL + 1.47 * VAC_TOP
thin = mottle(mat('Thin bell', '#5F5A56', .33, .85), '#554F4B', '#6C6661', 1.4, 6, .004); cooled = mottle(mat('Cooled bell', '#A3A19C', .30, .88), '#97958F', '#AFADA8', 2, 6, .006)
def vacuum_engine(b):
    r, h = VAC_MOUTH, VAC_BELL; n = sides(112); throat = .15; join = h * .60
    line = [(r * (throat + (1 - throat) * math.sin(t ** .92 * math.pi / 2) ** .92), h * (1 - t)) for t in (1 - k / 40 for k in range(41))]; f = skin_of(line)
    b.lathe([(r - .012, 0), (r + .012, 0), (r + .016, .012), (r + .016, .034), (f(.05), .05)] + [(q, z) for q, z in line if .06 < z < join] + [(f(join), join)], n, thin, cap=False, sure=True)
    b.lathe([(f(join), join)] + [(q, z) for q, z in line if z > join], n, cooled, cap=False, sure=True)
    b.lathe([(q - .014, z) for q, z in line[::-1]] + [(r - .012, 0)], n, inside, cap=False, sure=True); b.lathe([(r * throat, h - .02), (.001, h - .02)], sides(32), inside, cap=False, sure=True)
    # Where the thin part is bolted on, and the ring that blows the pumps' cool exhaust along its inside.
    band(b, join - .022, join + .022, f(join), .030, silver, n=112); bolts(b, join - .032, f(join) + .020, 44, .006, .064, cast)
    z = join + .115; hoop(b, z, f(z) + .035, .066, silver, n=96, round_=14); hoop(b, h * .985, r * throat * 1.15, .035, silver, n=56)
    s = VAC_TOP; P = lambda a, d, up: out(a, d, up); a = 292
    pipe(b, [P(a + 50, .44 * s, h + .30 * s), P(a + 34, .62 * s, h + .16 * s), P(a + 16, .64 * s, h - .04), P(a + 4, f(h - .30) + .13, h - .30), P(a, f(z + .28) + .10, z + .28), P(a, f(z) + .038, z - .01)], [.060, .064, .068, .070, .066, .050], silver, 24, 8)
    q = P(a + 2, f(h - .38) + .125, h - .38); flange(b, q, P(a + 4, f(h - .30) + .13, h - .30) - P(a, f(z + .28) + .10, z + .28), .092, .014, cast, 10)
    for t in (70, 200): pipe(b, [P(t, f(join + .20) + .01, join + .20), P(t, f(join + .24) + .05, join + .24), P(t, f(h * .80) + .05, h * .80), P(t, f(h * .90) + .05, h * .90), P(t, r * throat + .03, h * .985)], .018, silver, 12, 6)
    powerhead(b, h, s, r * throat); hung(b, VAC_TALL)
