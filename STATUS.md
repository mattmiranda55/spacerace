# Status

**Now:** `0.2.0-alpha`, a hopper you can fly, done. Matt flew it on an M5 MacBook Pro (2026-12-22) and called it a really good baseline. **Next:** `0.3.0-alpha`, launch to orbit and booster landing.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1` and `0.2.0-alpha`.

## Open to change

Matt had no complaints about flying the hopper, but didn't comment on these one by one:

- Controls: with the assist on, sticks ask for speed (15 m/s sideways, 12 up, 10 down) and letting go hovers. With it off, they lean the rocket up to 20 degrees and move the throttle.
- The engine can't go below 40%. After about 90 s of hovering, HP-1 is too light to come down with the engine on, so the assist cuts and relights it: under once a second at first, four times a second when nearly empty. If that feels bad, give the hopper an engine that goes down to about 15%.
- The jitter test's 0.1 pixel limit.

## Works

- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Hopper by hand, in Unity: keys, mouse, readouts, a flame, and round ground out to the horizon. It takes off, hovers, follows the camera's directions, and lands safely with the assist whether nearly full or nearly empty.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

- No jitter in Unity. OR-1 was drawn with the camera 30 m away, for 300 uneven frames at each place. Numbers are the most anything moved from one frame to the next that it shouldn't have, in pixels at 1080p. The test fails above 0.1.

| Place | Engine | From Earth's center | Moving camera | Real pictures | Old game's way |
| --- | --- | --- | --- | --- | --- |
| On the pad | off | 637 km | 0.0004 | 0.0003 | 3.7 |
| Lifting off | on | 637 km | 0.0035 | 0.0005 | 4.3 |
| At 100 km, falling | on | 737 km | 0.0004 | 0.0007 | 2.9 |
| In orbit at 100 km | on | 737 km | 0.0004 | 0.0007 | 3.9 |
| At Moon distance | on | 38,440 km | 0.0004 | 0.0007 | 103 |

- Speed: over one hop at 1080p, on battery, the slowest 1% of frames took 4.5 ms or more and the slowest single frame took 25.9 ms. 90 fps allows 11.1 ms. The numbers are in `results/`, by version.

## Not in yet

- Booster landing. OR-1's first stage drops with about 30% of its propellant left, but it disappears after separation.
- Side boosters. Parts can go round the side; whole stacks can't.
- Wind, heating, and parts breaking under load.
- Tank prices.

## Known limits

- OR-1 has no fins, so only its engine keeps it straight in thick air. If its first stage lets go too early (path topping out near 50 km or lower), the air flips the second stage. The autopilot lets go at 55 km. Before players fly it by hand in `0.3.0`, it needs fins or a stronger second stage.
- The guidance unit's and satellite's turning thrusters never run out of gas. Their strengths (400 and 20 N m) are first guesses.
- Sideways air forces are for slender rockets below the speed of sound and are only rough above it.
- The fin formulas are in, but no stock rocket has fins and no test covers them.
- Identical flights are only proven on the same computer. A Mac and a Linux machine printed the same numbers for the satellite launch, but only to the digits shown. Co-op will need an exact check, including on a PC.
- Each hop measured so far had a single frame of 12 to 26 ms, and nobody has looked into why.
- The ground is rebuilt after every 500 m of travel, which takes 3 to 4.5 ms of one frame.
- The jitter test drops no stages. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.14.
