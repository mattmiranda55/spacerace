# Space Race

A game about launching, flying and landing rockets, on an Earth one tenth the real size.

- [DESIGN.md](DESIGN.md): what's been decided
- [STATUS.md](STATUS.md): what works, what's next, known problems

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

## Fly the hopper or the booster

You need Unity 6000.7.1f1. Build the Mac app into `out/`, with the project closed in the editor:

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath game -executeMethod SpaceRace.Editor.Build.Mac
```

Then fly. The keys are on the screen. It opens on the hopper, and 1 and 2 switch between the hopper and landing the booster:

```bash
open out/SpaceRace.app
```

Time it. It flies itself with pretend key presses, then saves the numbers and some pictures:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -measure out/hopper/results.json
```

The same for the booster, which takes a bit over a minute:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -booster -measure out/booster/results.json
```

## Run the jitter test

Look around. Keys 1 to 7 change place, and J switches to the old game's way of drawing, which shakes:

```bash
open out/SpaceRace.app --args -jitter
```

Measure the shake and the speed. It takes about two minutes and saves the numbers with a picture of each place:

```bash
"out/SpaceRace.app/Contents/MacOS/Space Race" -jitter -measure out/jitter/results.json
```

## Where things are

- `data/`: parts and stock rockets. Change a number here and fly again; no code needed.
- `src/SpaceRace.Flight/`: the flight simulation. Plain C#, no game engine.
- `game/`: the Unity project. It compiles `src/SpaceRace.Flight/` from source.
- `results/`: saved measurements, with the date, version and machine.
- `tools/FlightLog/`: flies a stock rocket and checks it against textbook numbers.
- `tests/`: the tests.
