# Status

**Now:** `0.2.0-alpha`, a hopper you can fly, done. Matt flew it on an M5 MacBook Pro (2026-12-22) and called it a really good baseline. **Next:** `0.3.0-alpha.1`, landing the booster by hand. Its flight side is written and tested, but nothing in Unity uses it yet.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1` and `0.2.0-alpha`.

## To finish `0.3.0-alpha.1`

This part needs Unity. It was written on a machine without it, so none of the new code has been compiled there.

- Open the project so Unity makes `.meta` files for the new files in `src/SpaceRace.Flight/Piloting/`, and commit them: `BoosterHandPilot`, `BoosterPilot`, `Falling`, `HandControls`, `Practice` and `Touchdown`.
- Make a scene for the booster and a way to choose between it and the hopper. `Practice.BoosterReturn` gives the booster at the moment it's let go. It flies a whole launch to get there, so call it once while loading. R starts again at once from a copy of that state, with a new `BoosterHandPilot`.
- Keys with the assist on: hold Space to burn and let go to stop, WASD to steer. With it off: Space and Ctrl move the throttle, WASD swings the nose, E switches between nine engines and one (`State.LandingEngines`), G unfolds the legs, F puts the fins out. H switches the assist.
- Hold T to go faster, about 5 times. There are about two minutes of coasting with nothing to do. Only allow it with the engine off and above 25 km.
- Readouts: height, speed up and sideways, propellant, engines lit, legs, how far from the pad it would land (`BoosterHandPilot.Miss`), and the height to start the landing burn (`BurnHeight`). Only show the last one below 10 km. It means nothing higher up.
- Mark the pad, and the spot where it would land, so both can be seen from far off.
- `RocketModel` draws legs as always down. Folding legs start folded and swing down over `UnfoldTime`, ending at `State.LegsDownAt`. Draw the grid fins, and one flame of nine when landing.
- Check that the ground looks right from 52 km up.
- Put grey buildings of known size round the pad, then ask Matt about the hopper's speed again.
- Run the jitter test on the booster coming down at full speed and through its landing burn. Time the scene and save the results.

How it plays, from pretend players in the tests: letting go of the first burn up to 3 s late can still be steered out. The landing burn starts about 1.3 km up. Starting it at 90% of the right height is a crash. Starting early wastes propellant, and far too early runs out.

## Open to change

- Speed: Matt said the hopper may be a little slow but it's hard to judge. It's 15 m/s sideways, 12 up and 10 down with the assist on. There's nothing nearby to show scale, so add some grey buildings of known size round the pad before changing the numbers.
- Engine cutting and relighting: Matt didn't notice it. It only starts after about 90 s of hovering, so check that a flight that long was flown before calling it settled. The other fix is an engine that goes down to about 15%.
- The jitter test's 0.1 pixel limit. Matt noticed no jitter, but hasn't confirmed the number.

## Works

- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Hopper by hand, in Unity: keys, mouse, readouts, a flame, and round ground out to the horizon. It takes off, hovers, follows the camera's directions, and lands safely with the assist whether nearly full or nearly empty.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Booster on autopilot, in the simulation only: it turns round, burns back, steers on its fins and lands on the pad on one engine. 108 of 108 varied starts landed, all within 7 m of the middle.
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

- Flying one half while the autopilot flies the other. Both halves can be flown, but nothing runs them together.
- Heat and breaking up. The booster hits 22 kPa on the way down and takes no harm.
- Side boosters. Parts can go round the side; whole stacks can't.
- Wind.
- Tank prices.

## Known limits

- OR-1 can't be let go in thick air. At 24 km the booster tumbled at 200 degrees a second, so the autopilot now coasts to about 37 km first. A player who separates early will still see that.
- Turning thrusters never run out of gas. The strengths of the guidance unit's and satellite's (400 and 20 N m) are first guesses, and so are the grid fins' size and grip.
- A rocket with no fins tips over in a long fall if nothing steers it, engines first or not. That's what the air does, but the hopper used to be wrongly steady.
- Sideways air forces are for slender rockets below the speed of sound and are only rough above it.
- The formulas for fixed fins are in, but no stock rocket has them and no test covers them.
- Identical flights are only proven on the same computer. A Mac and a Linux machine printed the same numbers for the satellite launch, but only to the digits shown. Co-op will need an exact check, including on a PC.
- Each hop measured so far had a single frame of 12 to 26 ms, and nobody has looked into why.
- The ground is rebuilt after every 500 m of travel, which takes 3 to 4.5 ms of one frame.
- The jitter test drops no stages. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.14.
