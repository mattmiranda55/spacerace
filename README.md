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

Run the tests:

```bash
dotnet test
```

Add a file name such as `flight.csv` after `hop` or `satellite` to save the flight for a spreadsheet.

## Where things are

- `data/`: parts and stock rockets. Change a number here and fly again; no code needed.
- `src/SpaceRace.Flight/`: the flight simulation. Plain C#, no game engine.
- `tools/FlightLog/`: flies a stock rocket and checks it against textbook numbers.
- `tests/`: the tests.
