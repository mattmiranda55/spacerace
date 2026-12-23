# Status

**Now:** `0.5.0-alpha.1`, a look test: the launch site in Unity, standing still, timed on an M5 MacBook Pro (2026-12-22). Flights still use the grey boxes. **Next:** hear from Matt on the look, then put the site and the painted rocket into the game, then real recordings for the engines, crashes and stages parting.

**Test machine:** M5 MacBook Pro, 16 GB, until told otherwise. The M4 Mac mini is in use elsewhere (since 2026-12-22), so don't wait for it: use the M5 stand-in target in DESIGN.md and list the version below.

**Still to time on the M4:** `0.2.0-alpha.1`, `0.2.0-alpha`, `0.3.0-alpha.1`, `0.3.0-alpha`, `0.4.0-alpha`, `0.4.1-alpha` and `0.5.0-alpha.1`.

## Look test

At 1080p on the M5, on battery, every view ran at 120 fps and the slowest 1% of frames took 8.6 to 9.3 ms, against 11.1 allowed. The graphics chip was busy for 3.0 to 4.2 ms a frame. Turning off shadows, creases, smooth edges or plants, one at a time, saved less than 0.5 ms each, so nothing stands out as expensive. The site has about 313,000 triangles before rounded edges are counted.

Not covered: flame and smoke in front of this scene, a moving sun, clouds seen from above, and the M4.

Before it goes in the game:

- The launch site is still at Cape Canaveral's latitude in `GroundSite.Homebase`. Cape Hatteras is at 35.25 north, 75.53 west. The ground there turns 8.5 m/s slower in this game (113.5 instead of 122), so rockets carry slightly less. Move it, then run the tests again.
- The painted rocket is one fixed model. Changed rockets need painted parts that stack.
- The painted rocket has fixed fins. The flying one has folding legs and grid fins, so decide how both fit the look.
- The site is one 900 m patch. It has to meet the game's round ground.
- The scene is lit for one time of day.

## Matt on `0.4.1-alpha`

Flown and merged. The sound is good in space, but tinny near the ground, like something metallic banging around. The engine sound has since lost its high crackle and most of what's above 300 Hz. Matt hasn't heard the new one yet. Matt hasn't said anything about the camera shake, or whether dust hides too much of the pad while landing.

## Sound recordings, for later

Matt wants real recordings, but graphics come first. The search has only started, nothing is downloaded, and no license has been checked on the file's own page. To look at first:

- NASA's Artemis audio library, https://www.nasa.gov/artemisaudio. Search results say it's free to use if it doesn't look like NASA endorses the game.
- Freesound launch recordings: Atlas V (https://freesound.org/s/244181), Falcon 9 (https://freesound.org/people/CocoaBeachProductions/sounds/248111) and a distant rumble from Canaveral (https://freesound.org/people/felix.blume/sounds/613855). Their licenses didn't show in the search.
- Sonniss GDC bundles, https://sonniss.com/gdc-bundle-license. Reported as free for commercial games. Check for engines and explosions in the file list.
- For a crash, "mechanical explosion" on OpenGameArt, https://opengameart.org/content/mechanical-explosion, listed as CC0.

## Still to hear from Matt about `0.4.0-alpha`

They said it's a good baseline coming together, without going into these:

- Is there a reason to do another contract after the first?
- Do the rocket choices feel like choices, or is there one right answer the autopilot line gives away?
- Is a crash a fair loss of money?

About flying a whole launch by hand, which they skipped in `0.3.0-alpha` because the flight mechanics hadn't changed:

- Is it too guided? They said the booster was, a bit. Is it the hints on screen, the assist doing the pointing and the throttle, or both? H turns both off together, for each half on its own.
- Is it clear when to swap halves, and does swapping ever leave them lost?
- Are the coasts too long, even 5 times faster?

How it plays, from pretend players in the tests: one player can fly every burn of both halves by swapping. The booster burns home from T+103 to 114, the orbit is rounded out from T+243 to 268, and the landing burn starts at T+298. A player who was up to 5 s late with each step, and up to 8 s early or late rounding out the orbit, still made it 30 times out of 30, and 56 of 60 with random steering all the way up. Leaving the booster alone during its landing burn crashes it, even for 1 s. Letting go of the burn home up to 3 s late can still be steered out. Starting the landing burn at 90% of the right height is a crash.

## Open to change

- Prices, pay, the $150,000 to start with, the 90% back for a booster and the 15% of room on orbits are first guesses. With the stock rocket, the first contract makes $37,240 with the booster landed and loses $6,410 without.
- Only the two radar contracts need a changed rocket. The stock one does the other three.
- Guidance: Matt flew `0.3.0-alpha.1` and said it flies good but feels a bit too guided, maybe because it's a test. Hints and the assist share one switch. If the hints are the problem, give them their own.
- Speed: Matt said the hopper may be a little slow but it's hard to judge. It's 15 m/s sideways, 12 up and 10 down with the assist on. There are now grey buildings round the pad to judge it by, so ask again before changing the numbers: a 60 m tower, a 15 m hangar, a 50 m assembly hall, 10 m light poles every 50 m going north, and a person 1.8 m tall.
- Engine cutting and relighting: Matt didn't notice it. It only starts after about 90 s of hovering, so check that a flight that long was flown before calling it settled. The other fix is an engine that goes down to about 15%.
- The jitter test's 0.1 pixel limit. Matt noticed no jitter, but hasn't confirmed the number.

## Works

- Flame, smoke, dust, flame light, sound and camera shake, all from one description of each engine's exhaust. Flames spread and fade as the air thins, smoke stops near 26 km, and space leaves a dull rumble. Dust shows when an engine is low. A crash makes a cloud. M turns the sound off, and the game remembers. It's also silent while another window is in front.
- Smoke hangs in the air as the planet turns, never goes underground, and never runs out of room in a long burn. Tests check all three.
- The full loop in Unity. A test plays it with a career of its own: it changes the rocket, calls a launch off and gets the money back, flies a contract on autopilot, gets paid, crashes the next one and buys another. The money and the save matched at every step.
- Changed rockets: all five contracts can be done on autopilot with the booster coming home. Pretend players flew six changed rockets by hand, to orbits from 100 to 200 km.
- The build screen's line about the autopilot comes from flying the whole launch in the background.
- Hopper (HP-1): up 150 m, 35 m across, lands on its legs on the mark.
- Hopper by hand, in Unity: keys, mouse, readouts, a flame, and round ground out to the horizon. It takes off, hovers, follows the camera's directions, and lands safely with the assist whether nearly full or nearly empty.
- Booster by hand, in Unity: it starts where it's let go. Pretend key presses with the assist on landed it 2.0 m from the middle of the pad. Legs swing down, grid fins fold out, and one flame of nine burns for landing. A white ring marks the pad and a yellow cross marks where it would land, at the same size from any distance.
- The ground has 1 km and 10 km squares, so it doesn't turn plain grey from 52 km up.
- Satellite launcher (OR-1): lifts off, drops its first stage and fairing, reaches a 100 km orbit, releases the satellite.
- Booster on autopilot, in the simulation only: it turns round, burns back, steers on its fins and lands on the pad on one engine. 108 of 108 varied starts landed, all within 1 m of the middle and under 2 degrees of tilt.
- Whole launch by hand, in Unity: one flight from the pad to a satellite in orbit and a booster back on the pad. Tab swaps halves, P hands the current one to the autopilot, X lets a stage go. Pretend key presses flew every burn except the second stage's first, which the autopilot flew while they were with the booster. They reached a 99.8 by 99.9 km orbit and landed 3.2 m from the middle of the pad. The camera turns to face where each half has to go.
- Whole launch, in the simulation: both halves fly at once, on autopilot or with a player on either one. The autopilot can take over anywhere except in the middle of a landing burn that was let go.
- Time warp: a coasting craft moves any length of time in one step.
- A flight can be saved partway and carries on identically.
- Orbits match worked examples from Curtis and Vallado. Thrust, turning, falling, drag and the rocket equation match their formulas.

- No jitter in Unity. OR-1 or its booster was drawn with the camera 30 m away, for 300 uneven frames at each place, and 1,500 for the landing burn so it goes from lighting the engine to standing still. The last two places draw both halves. Flame, smoke and camera shake are left out, because they move on purpose. Numbers are the most anything on screen moved from one frame to the next that it shouldn't have, in pixels at 1080p. The test fails above 0.1.

| Place | Engine | From Earth's center | Moving camera | Real pictures | Old game's way |
| --- | --- | --- | --- | --- | --- |
| On the pad | off | 637 km | 0.0004 | 0.0002 | 4.0 |
| Lifting off | on | 637 km | 0.0004 | 0.0008 | 3.9 |
| At 100 km, falling | on | 737 km | 0.0004 | 0.0005 | 4.2 |
| In orbit at 100 km | on | 737 km | 0.0004 | 0.0005 | 4.0 |
| At Moon distance | on | 38,440 km | 0.0004 | 0.0005 | 101 |
| Booster falling at 711 m/s | off | 659 km | 0.0003 | 0.0005 | 3.0 |
| Booster landing burn | on | 638 km | 0.0004 | 0.0011 | 3.9 |
| Halves parting | on | 673 km | 0.0005 | 0.0006 | 5.3 |
| Just swapped to the booster | on | 675 km | 0.0003 | 0.0015 | 3.9 |

- Speed at 1080p in `0.4.1-alpha`, with flame, smoke, shake and sound, plugged in, drawing one frame for each refresh of a 120 Hz screen, as in play. 90 fps allows 11.1 ms. Speeds saved before `0.3.0-alpha` were drawn as fast as possible, which hid missed refreshes, so they don't compare. The numbers are in `results/`, by version.

| Flight | Slowest 1% of frames | Slowest frame | Frames over 11.1 ms |
| --- | --- | --- | --- |
| Hopper, one hop | 9.3 ms | 32.5 ms | 5 of 4,171 |
| Booster, first 12 s | 9.2 ms | 16.6 ms | 2 of 1,438 |
| Booster, last 6 km | 9.3 ms | 25.0 ms | 4 of 5,713 |
| Launch, first 15 s | 9.3 ms | 16.7 ms | 1 of 1,789 |
| Launch, halves parting | 16.7 ms | 16.8 ms | 60 of 1,576 |
| Launch, booster's last 6 km | 9.4 ms | 17.6 ms | 43 of 5,587 |

  The launch window lost focus during that run. The other flights kept it.

## Not in yet

- Heat and breaking up. The booster hits 22 kPa on the way down and takes no harm.
- More than five contracts, and anything to spend money on besides rockets.
- Keeping a landed booster to fly again. It turns into money.
- Side boosters. Parts can go round the side; whole stacks can't.
- Wind.

## Known limits

- A booster with one long tank, or one long and one medium, can't get home on autopilot. Three long tanks crash or miss the pad by over 200 m, so they aren't offered.
- The ascent assist used to round out orbits too early when they were higher than 100 km. It now waits, and only tests have flown it that way.
- Quitting during a flight loses the rocket.
- The loop test stalled once in about 80 starts, right after the first launch was bought, and the cause isn't known. It didn't come back in 50 more. The test now stops after 15 s and says which scene it was in.
- The loop test needs its window in front, because Unity's menus ignore the mouse otherwise. It fails with `LostFocus` set to `true`.
- OR-1 can't be let go in thick air. At 24 km the booster tumbled at 200 degrees a second, so the autopilot now coasts to about 37 km first. A player who separates early will still see that.
- The first stage tumbles if its engine stops above 9 kPa of dynamic pressure, which is about the first 80 s. The assist waits that out, but running out of propellant or turning the assist off doesn't.
- The used second stage disappears once the satellite is let go.
- Turning thrusters never run out of gas. The strengths of the guidance unit's and satellite's (400 and 20 N m) are first guesses, and so are the grid fins' size and grip.
- A rocket with no fins tips over in a long fall if nothing steers it, engines first or not. That's what the air does, but the hopper used to be wrongly steady.
- Sideways air forces are for slender rockets below the speed of sound and are only rough above it.
- The formulas for fixed fins are in, but no stock rocket has them and no test covers them.
- Identical flights are only proven on the same computer. A Mac and a Linux machine printed the same numbers for the satellite launch, but only to the digits shown. Co-op will need an exact check, including on a PC.
- The landing at the end of a whole launch is over the 11.1 ms limit in some runs. Its slowest 1% took 9.4, 15.9, 16.7 and 16.7 ms in four runs, and 41 ms in a fifth where the window lost focus. The same landing in the booster scene is fine. The halves parting took 9.1, 16.6, 9.3 and 16.7 ms. The cause isn't known. Losing focus doesn't explain it: both 16.7 ms runs kept it. Five runs of `0.4.1-alpha` were the same mix: landing took 16.7, 9.3, 40.0, 8.9 and 9.4 ms, and parting took 16.7, 16.7, 8.9, 8.8 and 16.7 ms. The last three lost focus.
- Every flight still has a few frames that miss a refresh, and one hopper run had a single frame of 91 ms.
- Once, the base screen opened with all its text stretched into tall white streaks. 32 more starts didn't repeat it, and the cause isn't known. Matt is happy to leave it, since the fonts and screens will change.
- The text on screen is rewritten ten times a second. Writing it every frame, along with working out the landing in the same frame as the flight step, missed 37 of 1,601 refreshes just after the halves part and 709 of 4,925 while landing.
- Letting the satellite go before it's in orbit loses it, and nothing stops a player pressing X twice.
- Buildings are only drawn. A rocket flies straight through them.
- The ground is rebuilt after every 500 m of travel, which takes 3 to 4.5 ms of one frame.
- The jitter test only counts points on screen, which 0.2.0-alpha didn't, so the two versions' moving camera numbers don't compare. Its pictures are coarse: a real 0.1 pixel nudge reads as 0.14.
