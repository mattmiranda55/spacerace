# Status

**Now:** `0.2.0-alpha.1`, the jitter test, built and measured on an M5 MacBook Pro (2026-12-22). **Next:** `0.2.0-alpha`, a hopper you can fly.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1`.

## Works

- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

- No jitter in Unity. The same rocket was drawn at four distances with the camera 30 m away, for 300 uneven frames each. Numbers are the most anything moved from one frame to the next that it shouldn't have, in pixels at 1080p. The test fails above 0.1.

| Place | From Earth's center | Moving camera | Real pictures | Old game's way |
| --- | --- | --- | --- | --- |
| On the pad | 637 km | 0.0004 | 0.0003 | 3.7 |
| At 100 km, falling | 737 km | 0.0004 | 0.0008 | 3.8 |
| In orbit at 100 km | 737 km | 0.0004 | 0.0008 | 3.6 |
| At Moon distance | 38,440 km | 0.0004 | 0.0008 | 103 |

- Speed: the slowest 1% of frames took 5.6 ms or less at 1080p, on battery. 90 fps allows 11.1 ms. It's one grey rocket, so this says little about the real game. Everything is in `results/0.2.0-alpha.1-m5-2026-12-22.json`.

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
- The jitter test keeps the engine off and drops no stages. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.14.
