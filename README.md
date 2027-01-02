# Space Race

A game about launching, flying and landing rockets, on an Earth one tenth the real size.

- [DESIGN.md](DESIGN.md): what's been decided
- [STATUS.md](STATUS.md): what works, what's next, known problems
- [DEVLOG.md](DEVLOG.md): each version so far, with pictures
- [TESTING.md](TESTING.md): checking and timing the game itself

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

Then play. From the title, a career takes you to the base, where you pick a contract, change the rocket and launch. Practice flights cost nothing. In flight, the keys are on the screen and Esc pauses. Settings are on the title and pause screens:

```bash
open out/SpaceRace.app
```

It starts in full screen unless you turn that off in Settings. To start it in a window:

```bash
open out/SpaceRace.app --args -window
```

Your career is saved in `~/Library/Application Support/Space Race/Space Race/career.json`.

## Change the art

Edit the scripts in `art/outer-banks/`: `scene.py` for the launch site, `parts.py` for the rocket parts, `coast.py` for the map, `grass.py` for where grass grows. Run `export.py` in Blender the way its first line says, then pick Space Race > Build art in Unity.

For the astronauts, edit the scripts in `art/astronaut/`. In Blender, run `build.py` and then `light.py`. For the spacewalk suit, run the same two in `spacewalk/`. Do one suit at a time, because each needs about 4 GB of memory. Then pick Space Race > Build astronauts in Unity.

For the app's icon, edit the two SVG files in `art/icon/` and run `draw.sh` there.

## Where things are

- `art/`: the Blender scripts that make the models, sky and textures.
- `data/`: parts, stock rockets and contracts. Change a number here and fly again; no code needed.
- `src/SpaceRace.Flight/`: the flight simulation, contracts and money. Plain C#, no game engine.
- `game/`: the Unity project. It compiles `src/SpaceRace.Flight/` from source.
- `devlog/`: the pictures in DEVLOG.md.
- `results/`: saved measurements, with the date, version and machine.
- `tools/FlightLog/`: flies a stock rocket and checks it against textbook numbers.
- `tests/`: the tests.
