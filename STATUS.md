# Status

**Now:** `0.3.0-alpha.1`, landing the booster by hand, built and measured on an M5 MacBook Pro (2026-12-22). Matt still has to fly it. **Next:** `0.3.0-alpha`, launch to orbit and booster landing. Its flight side is written and tested, but nothing in Unity uses it yet.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1`, `0.2.0-alpha` and `0.3.0-alpha.1`.

## To finish `0.3.0-alpha.1`

Matt has to fly the booster, with the assist on and off, and say:

- Is it clear when to let go of the first burn, and when to start the landing burn?
- Is the fall too long, or 5 times faster too fast?
- Do the two signs help to steer? The camera has to look down to see both of them for most of the fall.

Landing pilots changed after it was measured in Unity, so pull and run the booster measurement again. Both landings there touched down at about 8 degrees of tilt, and 10 is a crash. In the tests, players who steer badly right down to the ground now land under 5 degrees. Switching the assist on low down used to turn the booster for home and crash it, and now it lands.

How it plays, from pretend players in the tests: letting go of the first burn up to 3 s late can still be steered out. The landing burn starts about 1.3 km up. Starting it at 90% of the right height is a crash. Starting early wastes propellant, and far too early runs out.

## To finish `0.3.0-alpha`

This part needs Unity. It was written on a machine without it, so none of the new code has been compiled there. Matt flies `0.3.0-alpha.1` first, since what he says about the booster carries over.

- Open the project so Unity makes `.meta` files for the new files, and commit them: `Ascent`, `LaunchHandPilot` and `Mission` in `src/SpaceRace.Flight/Piloting/`, and `MissionClock` in `src/SpaceRace.Flight/Drawing/`.
- `OrbitPilot.Booster` is gone. `Flight.Dropped` is the last stage a rocket let go of.
- Make a scene for the whole launch, on 3. `Mission` flies both halves and `MissionClock` places both for drawing. Set the keys on `Mission.Hands`, which is a new object after every swap. R starts a new `Mission`.
- Draw both halves whenever there are two, with the camera on `MissionClock.Now`. Use `MissionClock.Now.Time` for the ground and pad.
- Keys: Tab swaps halves (`SwitchTo`), P turns the autopilot on or off for the half being flown (`Autopilot`), X lets the next stage go (`Separate`), H switches the assist (`Assist`).
- Going up with the assist on: tap Space to light the engine and Ctrl to stop it, WASD to steer off the path. With it off, it's the same as the booster: throttle, and a nose that stays where it's put. Going down, the booster's keys are unchanged.
- Hold T to go faster only while both engines are off, the booster is landed, crashed or above 25 km, and it's more than 10 s to the next burn.
- Readouts going up: how high the path tops out and bottoms out (`Ascent.Apoapsis`, `Periapsis`), dynamic pressure, seconds to the burn that rounds out the orbit (`SecondsToRounding`), booster propellant with a mark at `Mission.BoosterReserve`, and `Stopping` while the engine waits to stop. Always show what the other half is doing and how it ended.
- Hints, in order: light the engine; stop it when the path tops out at 60 km (`StagingApoapsis`); let the booster go below 800 Pa (`ThinAir`); light the next stage; stop when it tops out at 100 km; light it again when the seconds run out; let the satellite go once `InOrbit`.
- It ends when `SatelliteInOrbit` is settled and the booster is down. Say how each went.
- Time it from lift-off, and run the jitter test at the moment the halves part and right after a swap.

How it plays, from pretend players in the tests: one player can fly every burn of both halves by swapping. The booster burns home from T+103 to 114, the orbit is rounded out from T+243 to 268, and the landing burn starts at T+298. A player who was up to 5 s late with each step, and up to 8 s early or late rounding out the orbit, still made it 30 times out of 30, and 56 of 60 with random steering all the way up. Leaving the booster alone during its landing burn crashes it, even for 1 s.

## Open to change

- Speed: Matt said the hopper may be a little slow but it's hard to judge. It's 15 m/s sideways, 12 up and 10 down with the assist on. There are now grey buildings round the pad to judge it by, so ask again before changing the numbers: a 60 m tower, a 15 m hangar, a 50 m assembly hall, 10 m light poles every 50 m going north, and a person 1.8 m tall.
- Engine cutting and relighting: Matt didn't notice it. It only starts after about 90 s of hovering, so check that a flight that long was flown before calling it settled. The other fix is an engine that goes down to about 15%.
- The jitter test's 0.1 pixel limit. Matt noticed no jitter, but hasn't confirmed the number.

## Works

- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Hopper by hand, in Unity: keys, mouse, readouts, a flame, and round ground out to the horizon. It takes off, hovers, follows the camera's directions, and lands safely with the assist whether nearly full or nearly empty.
- Booster by hand, in Unity: it starts where it's let go, and 1 and 2 switch between it and the hopper. Pretend key presses with the assist on landed it 1.7 m from the middle of the pad. Legs swing down, grid fins fold out, and one flame of nine burns for landing. A white ring marks the pad and a yellow cross marks where it would land, at the same size from any distance.
- The ground has 1 km and 10 km squares, so it doesn't turn plain grey from 52 km up.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Booster on autopilot, in the simulation only: it turns round, burns back, steers on its fins and lands on the pad on one engine. 108 of 108 varied starts landed, all within 1 m of the middle and under 2 degrees of tilt.
- Whole launch, in the simulation only: both halves fly at once, on autopilot or with a player on either one. The autopilot can take over anywhere except in the middle of a landing burn that was let go.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

- No jitter in Unity. OR-1 or its booster was drawn with the camera 30 m away, for 300 uneven frames at each place, and 1,500 for the landing burn so it goes from lighting the engine to standing still. Numbers are the most anything on screen moved from one frame to the next that it shouldn't have, in pixels at 1080p. The test fails above 0.1.

| Place | Engine | From Earth's center | Moving camera | Real pictures | Old game's way |
| --- | --- | --- | --- | --- | --- |
| On the pad | off | 637 km | 0.0004 | 0.0002 | 4.0 |
| Lifting off | on | 637 km | 0.0004 | 0.0008 | 3.9 |
| At 100 km, falling | on | 737 km | 0.0004 | 0.0005 | 4.2 |
| In orbit at 100 km | on | 737 km | 0.0004 | 0.0005 | 4.0 |
| At Moon distance | on | 38,440 km | 0.0004 | 0.0005 | 101 |
| Booster falling at 711 m/s | off | 659 km | 0.0003 | 0.0005 | 3.0 |
| Booster landing burn | on | 638 km | 0.0004 | 0.0011 | 3.9 |

- Speed at 1080p, on battery. 90 fps allows 11.1 ms. The numbers are in `results/`, by version.

| Flight | Slowest 1% of frames | Slowest frame |
| --- | --- | --- |
| Hopper, one hop | 4.4 ms | 16.0 ms |
| Booster, first 12 s | 4.3 ms | 17.2 ms |
| Booster, last 6 km | 5.7 ms | 12.7 ms |

## Not in yet

- Heat and breaking up. The booster hits 22 kPa on the way down and takes no harm.
- Side boosters. Parts can go round the side; whole stacks can't.
- Wind.
- Tank prices.

## Known limits

- OR-1 can't be let go in thick air. At 24 km the booster tumbled at 200 degrees a second, so the autopilot now coasts to about 37 km first. A player who separates early will still see that.
- The first stage tumbles if its engine stops above 9 kPa of dynamic pressure, which is about the first 80 s. The assist waits that out, but running out of propellant or turning the assist off doesn't.
- The used second stage disappears once the satellite is let go.
- Turning thrusters never run out of gas. The strengths of the guidance unit's and satellite's (400 and 20 N m) are first guesses, and so are the grid fins' size and grip.
- A rocket with no fins tips over in a long fall if nothing steers it, engines first or not. That's what the air does, but the hopper used to be wrongly steady.
- Sideways air forces are for slender rockets below the speed of sound and are only rough above it.
- The formulas for fixed fins are in, but no stock rocket has them and no test covers them.
- Identical flights are only proven on the same computer. A Mac and a Linux machine printed the same numbers for the satellite launch, but only to the digits shown. Co-op will need an exact check, including on a PC.
- Every flight measured so far had a single slow frame of 12 to 28 ms, and nobody has looked into why.
- OR-1 standing on the pad is sometimes over the speed limit. The slowest 1% of its frames took 10.9, 11.4 and 4.3 ms in three runs of the same scene. The saved run is the last one, after a restart.
- Buildings are only drawn. A rocket flies straight through them.
- Steering right up to touchdown can land the booster at 8 degrees of tilt. 10 is a crash.
- The ground is rebuilt after every 500 m of travel, which takes 3 to 4.5 ms of one frame.
- The jitter test drops no stages. It only counts points on screen, which 0.2.0-alpha didn't, so the two versions' moving camera numbers don't compare. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.14.
