# Space Race

A game about launching, flying and landing rockets, on an Earth one tenth the real size.

- [DESIGN.md](DESIGN.md): what's been decided
- [STATUS.md](STATUS.md): what works, what's next, known problems
- [DEVLOG.md](DEVLOG.md): each version so far, with pictures

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download), version 10 or newer.

Fly the hopper up 150 m, across and back down:

```bash
dotnet run --project tools/FlightLog -- hop
```

Put a satellite in orbit:

```bash
dotnet run --project tools/FlightLog -- satellite
```

Fly a first stage back to the pad:

```bash
dotnet run --project tools/FlightLog -- booster
```

Fly the whole launch, satellite to orbit and booster back to the pad:

```bash
dotnet run --project tools/FlightLog -- mission
```

Run the tests:

```bash
dotnet test
```

Add a file name such as `flight.csv` after `hop`, `satellite` or `booster` to save the flight for a spreadsheet.

## Play

You need Unity 6000.7.1f1. Build the Mac app into `out/`, with the project closed in the editor:

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath game -executeMethod SpaceRace.Editor.Build.Mac
```

With the project open in the editor, use **Space Race > Build Mac app** instead.

Then play. It opens at the base, where you pick a contract, change the rocket and launch. Practice flights are at the bottom and cost nothing. In flight, the keys are on the screen, and M turns the sound off:

```bash
open out/SpaceRace.app
```

Your career is saved in `~/Library/Application Support/Space Race/Space Race/career.json`.

Check the whole loop. It plays itself with a career of its own, checks the money and saves some pictures. It takes about 25 seconds:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -measure out/loop/results.json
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

Leave the game's window in front while it runs. If you click away, `LostFocus` in the results is `true`.

## Run the jitter test

Look around. Keys 1 to 9 change place, and J switches to the old game's way of drawing, which shakes:

```bash
open out/SpaceRace.app --args -jitter
```

Measure the shake and the speed. It takes about two minutes and saves the numbers with a picture of each place:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -jitter -measure out/jitter/results.json
```

## Run the look test

Walk around the launch site. Drag to look, W A S D to move, and keys 1 to 4 change view:

```bash
open out/SpaceRace.app --args -look
```

Time it. It takes about 50 seconds and saves the numbers with a picture of each view:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -look -measure out/look/results.json
```

To change the site, edit the scripts in `art/outer-banks/`, run `export.py` in Blender the way its first line says, then pick Space Race > Build look test in Unity.

## Where things are

- `art/`: the Blender scripts that make the models, sky and textures.
- `data/`: parts, stock rockets and contracts. Change a number here and fly again; no code needed.
- `src/SpaceRace.Flight/`: the flight simulation, contracts and money. Plain C#, no game engine.
- `game/`: the Unity project. It compiles `src/SpaceRace.Flight/` from source.
- `devlog/`: the pictures in DEVLOG.md.
- `results/`: saved measurements, with the date, version and machine.
- `tools/FlightLog/`: flies a stock rocket and checks it against textbook numbers.
- `tests/`: the tests.
