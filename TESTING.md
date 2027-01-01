# Testing the game

The unit tests run with `dotnet test`. Everything here plays the built app by itself, in a window, and saves numbers and pictures in `out/`. Build the app first, see [README.md](README.md#play).

Leave the game's window in front while it runs. If you click away, `LostFocus` in the results is `true`.

## Check and time

Check the whole loop. It plays itself with a career of its own, checks the money and saves some pictures. It takes about 25 seconds:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -measure out/loop/results.json
```

Check the menus. It clicks through every screen, changes settings, pauses a flight and saves pictures. It watches the loading screen for flicker too. It takes about 80 seconds, and leaves your own settings and career alone:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -menus -measure out/menus/results.json
```

Check the VAB. It builds a rocket with a pretend mouse, saves it, opens it again and saves pictures. It takes about a minute, and leaves your own rockets alone:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -vab -measure out/vab/results.json
```

Time the hopper. It flies itself with pretend key presses, then saves the numbers and some pictures:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -hopper -measure out/hopper/results.json
```

The same for the booster, which takes a bit over a minute, and the whole launch, which takes a minute and a half:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -booster -measure out/booster/results.json
```

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -launch -measure out/launch/results.json
```

Check how stages part. It flies a rocket that hot stages and one whose nose opens, and takes about a minute and a half:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -staging -measure out/staging/results.json
```

Time the astronauts. It stands them by the hopper, and takes about 40 seconds:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -astronauts -measure out/astronauts/results.json
```

## Jitter test

Look around. Keys 1 to 9 change place, and J switches to the old game's way of drawing, which shakes:

```bash
open out/SpaceRace.app --args -jitter
```

Measure the shake and the speed. It takes about two minutes and saves the numbers with a picture of each place:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -jitter -measure out/jitter/results.json
```
