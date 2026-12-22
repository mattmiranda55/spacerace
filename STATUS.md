# Status

**Now:** `0.1.0-alpha`, done and checked on an M5 MacBook Pro (2026-12-22). **Next:** `0.2.0-alpha.1`, the jitter test in Unity.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** nothing yet; `0.2.0-alpha.1` will be the first.

## Works

- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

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
- It hasn't run inside Unity.
