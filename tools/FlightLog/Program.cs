using System.Diagnostics;
using System.Globalization;
using SpaceRace.Flight;

// Flies a stock rocket and checks it against textbook numbers.
//   dotnet run --project tools/FlightLog -- hop
//   dotnet run --project tools/FlightLog -- satellite
//   dotnet run --project tools/FlightLog -- booster
//   dotnet run --project tools/FlightLog -- mission
//   dotnet run --project tools/FlightLog -- mission OR-2
// Any but the first take a stock launcher's id. Add a file name to any but the last to save every tenth of a second as CSV.

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string which = args.Length > 0 ? args[0] : "";
if (which != "hop" && which != "satellite" && which != "booster" && which != "mission")
{
    Console.Error.WriteLine("Usage: FlightLog hop|satellite|booster|mission [OR-1|OR-2] [file.csv]");
    return 2;
}

string data = Path.Combine(AppContext.BaseDirectory, "data");
Catalog catalog = Catalog.FromJson(File.ReadAllText(Path.Combine(data, "parts.json")), File.ReadAllText(Path.Combine(data, "designs.json")));
string design = args.Skip(1).FirstOrDefault(catalog.DesignIds.Contains) ?? RocketPlan.Stock;
string? file = args.Skip(1).FirstOrDefault(arg => arg != design);
using StreamWriter? csv = file == null ? null : new StreamWriter(file);
csv?.WriteLine("time_s,altitude_m,surface_speed_ms,orbital_speed_ms,pitch_deg,angle_of_attack_deg,mach,dynamic_pressure_pa,thrust_n,mass_kg,stage");

var checks = new Checks();
return which switch { "hop" => Hop(), "booster" => Booster(), "mission" => WholeMission(), _ => Satellite() };

int Hop()
{
    Rocket rocket = catalog.Build("HP-1");
    CelestialBody earth = CelestialBody.Earth;
    var flight = new Flight(rocket, earth, GroundSite.Homebase);
    // The mark is 35 m east of the pad.
    GroundSite mark = new GroundSite(GroundSite.Homebase.Latitude,
        GroundSite.Homebase.Longitude + 35 / (earth.Radius * Math.Cos(GroundSite.Homebase.Latitude)));
    var pilot = new HopPilot(150, mark);
    Console.WriteLine($"{rocket.Id}: {flight.Mass.Mass:F0} kg on the pad\n");
    Header();

    double top = 0;
    Fly(flight, pilot, 5, 300, () => { top = Math.Max(top, flight.FootAltitude); return !Ended(flight); });
    PrintEvents(flight);
    double used = rocket.Stages[0].Propellant - flight.State.Propellant[0];
    Console.WriteLine($"Top {top:F1} m, {pilot.Miss(flight):F2} m from the mark, {used:F0} of {rocket.Stages[0].Propellant:F0} kg used\n");

    checks.Is("landed on its legs", flight.Events.Any(e => e.Kind == FlightEventKind.Landed));
    checks.Near("top of the hop (m)", top, 150, 5);
    checks.Near("distance from the mark (m)", pilot.Miss(flight), 0, 2);
    return checks.Report();
}

int Booster()
{
    Flight flight = Practice.BoosterReturn(catalog, design);
    CelestialBody earth = flight.Body;
    var pilot = new BoosterPilot(GroundSite.LandingPad);
    Vec3d ToPad() => earth.PointAbove(GroundSite.LandingPad, 0, flight.State.Time) - flight.State.Position;
    Console.WriteLine($"{flight.Rocket.Id}: let go {flight.Altitude / 1000:F1} km up and {ToPad().Without(CelestialBody.Up(flight.State.Position)).Length / 1000:F1} km from the pad, with {flight.State.Propellant[0]:F0} kg left\n");
    Header();
    double guess = 0, guessedAt = 0;
    Fly(flight, pilot, 10, 600, () =>
    {
        // Out of the air on the way down, before the fins do anything.
        if (guess == 0 && pilot.Now == BoosterPilot.Step.Fall && flight.Altitude > 50_000) { guess = Touchdown.Predict(flight).Seconds; guessedAt = flight.State.Time; }
        return !Ended(flight);
    });
    PrintEvents(flight);
    double miss = ToPad().Without(CelestialBody.Up(flight.State.Position)).Length;
    Console.WriteLine($"{miss:F1} m from the middle of the pad, {flight.State.Propellant[0]:F0} kg left. It would have hit the ground after {guess:F0} s and took {flight.State.Time - guessedAt:F0} s with the landing burn\n");
    checks.Is("landed on its legs", flight.Events.Any(e => e.Kind == FlightEventKind.Landed));
    checks.Near("distance from the pad (m)", miss, 0, 7);
    checks.Is("propellant to spare", flight.State.Propellant[0] > 50);
    return checks.Report();
}

int WholeMission()
{
    var mission = new Mission(catalog.Build(design), CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad) { Autopilot = true };
    Console.WriteLine($"{design}, both halves on autopilot\n\n  time     upper    speed  engine   booster    speed  engine");
    double next = 0, apart = 0;
    while (mission.Time < 700 && !(mission.SatelliteInOrbit && mission.BoosterLanded))
    {
        mission.Step();
        if (mission.Booster != null) apart = Math.Max(apart, Math.Abs(mission.Upper.State.Time - mission.Booster.State.Time));
        if (mission.Time < next) continue;
        next += 15;
        Console.WriteLine($"{mission.Time,6:F1} {Row(mission.Upper)} {(mission.Booster == null ? "" : Row(mission.Booster))}");
    }
    static string Row(Flight f) => $"{f.Altitude / 1000,6:F2} km {f.SurfaceVelocity.Length,8:F1} {(f.State.EngineOn ? "on" : "off"),7}";
    if (mission.Booster == null) { checks.Is("let the booster go", false); return checks.Report(); }
    Console.WriteLine("\nUpper half");
    PrintEvents(mission.Upper);
    Console.WriteLine("Booster");
    PrintEvents(mission.Booster);
    Flight booster = mission.Booster;
    Vec3d toPad = booster.Body.PointAbove(GroundSite.LandingPad, 0, booster.State.Time) - booster.State.Position;
    checks.Is("satellite is flying free in orbit", mission.SatelliteInOrbit);
    checks.Near("apoapsis (km)", Ascent.Apoapsis(mission.Upper) / 1000, 100, 1.5);
    checks.Near("periapsis (km)", Ascent.Periapsis(mission.Upper) / 1000, 100, 1.5);
    checks.Is("booster landed on its legs", mission.BoosterLanded);
    checks.Near("distance from the pad (m)", toPad.Without(CelestialBody.Up(booster.State.Position)).Length, 0, 7);
    checks.Near("halves out of step (s)", apart, 0, 1e-9);
    return checks.Report();
}

int Satellite()
{
    const double target = 100_000;
    Rocket rocket = catalog.Build(design);
    CelestialBody earth = CelestialBody.Earth;
    var flight = new Flight(rocket, earth, GroundSite.Homebase);
    var pilot = new OrbitPilot(target, boosterReserve: 0.15);
    Console.WriteLine($"{rocket.Id}: {flight.Mass.Mass:F0} kg on the pad, {rocket.IdealDeltaV(0, true) + rocket.IdealDeltaV(1, true):F0} m/s in vacuum\n");

    MassProperties pad = flight.Mass;
    double padThrust = flight.Engine!.FullThrust(earth.Air.Pressure(0));
    double firstPush = 0, firstExpected = 0, maxQ = 0, maxQAltitude = 0, maxMach = 0, maxLean = 0, burnStartMass = 0, burnStartV = 0, burnV = 0, burnEndMass = 0;
    var ledger = new DeltaVLedger();
    Header();
    Fly(flight, pilot, 15, 2000, () =>
    {
        ledger.Watch(flight);
        Readings now = flight.Read();
        if (firstPush == 0 && flight.State.Phase == FlightPhase.Flying)
        {
            firstPush = Vec3d.Dot(now.ThrustAcceleration + now.AirAcceleration + now.Gravity, CelestialBody.Up(flight.State.Position));
            firstExpected = padThrust * flight.State.Throttle / pad.Mass - Constants.StandardGravity;
        }
        if (now.DynamicPressure > maxQ) { maxQ = now.DynamicPressure; maxQAltitude = now.Altitude; }
        if (now.DynamicPressure > 100) { maxLean = Math.Max(maxLean, now.AngleOfAttack); maxMach = Math.Max(maxMach, now.Mach); }
        if (pilot.Now == OrbitPilot.Step.Circularize && flight.State.EngineOn)
        {
            if (burnStartMass == 0) { burnStartMass = now.Mass; burnStartV = ledger.Engines; }
            burnV = ledger.Engines - burnStartV;
            burnEndMass = now.Mass;
        }
        return pilot.Now != OrbitPilot.Step.Done && !Ended(flight);
    });
    PrintEvents(flight);
    if (Ended(flight)) { checks.Is("reached orbit", false); return checks.Report(); }

    Orbit orbit = flight.Orbit;
    double apoapsis = (orbit.ApoapsisRadius - earth.Radius) / 1000, periapsis = (orbit.PeriapsisRadius - earth.Radius) / 1000;
    Console.WriteLine($"Orbit {apoapsis:F2} by {periapsis:F2} km, {orbit.Period / 60:F2} min a lap, tilted {orbit.Inclination / Constants.Degree:F2} deg");
    Console.WriteLine($"Max Q {maxQ / 1000:F1} kPa at {maxQAltitude / 1000:F1} km; most lean while there's air to feel (over 0.1 kPa) {maxLean / Constants.Degree:F1} deg");
    Console.WriteLine($"Engines gave {ledger.Engines:F0} m/s: {ledger.SpeedGained:F0} speed, {ledger.GravityLoss:F0} gravity, {ledger.AirLoss:F0} air, {ledger.SteeringLoss:F0} steering");
    Console.WriteLine();

    // Ten laps later, moved in one step.
    Vec3d before = flight.State.Position;
    double speed = flight.State.Velocity.Length;
    flight.Coast(10 * orbit.Period);
    double drift = (flight.State.Position - before).Length;

    double r = before.Length;
    double exhaust = rocket.Stages[1].Engine!.IspVacuum * Constants.StandardGravity;
    checks.Is("satellite is flying free in orbit", flight.State.Stage == rocket.Stages.Count - 1 && periapsis > earth.Air.Top / 1000);
    checks.Near("most lean in the air (deg)", maxLean / Constants.Degree, 0, 10);
    checks.Near("apoapsis (km)", apoapsis, 100, 1.5);
    checks.Near("periapsis (km)", periapsis, 100, 1.5);
    checks.Near("tilt = launch latitude (deg)", orbit.Inclination / Constants.Degree, 35.25, 0.3);
    checks.Near("liftoff push = T/m - g (m/s2)", firstPush, firstExpected, 0.05);
    checks.Near("speed = sqrt(mu/r) (m/s)", speed, Math.Sqrt(earth.Mu / r), 5);
    checks.Near("last burn = rocket equation (m/s)", burnV, exhaust * Math.Log(burnStartMass / burnEndMass), 0.5);
    checks.Near("speed accounted for (m/s left over)", ledger.Unexplained, 0, 2);
    checks.Near("back where it was after 10 laps (m)", drift, 0, 0.01);
    return checks.Report();
}

bool Ended(Flight f) => f.State.Phase == FlightPhase.Crashed || f.Events.Any(e => e.Kind == FlightEventKind.Landed);

void Header() => Console.WriteLine("  time   altitude    speed   pitch   lean   mach      q   thrust     mass  turn from full gimbal");

void Fly(Flight flight, IPilot pilot, double every, double limit, Func<bool> watch)
{
    var clock = Stopwatch.StartNew();
    double start = flight.State.Time, nextLine = start, nextRow = start;
    while (flight.State.Time < start + limit)
    {
        if (flight.State.Time >= nextLine - 1e-9) { Line(flight); nextLine += every; }
        if (csv != null && flight.State.Time >= nextRow - 1e-9) { Row(flight); nextRow += 0.1; }
        flight.Step(pilot);
        if (!watch()) break;
    }
    Line(flight);
    Console.WriteLine($"\n{flight.State.Time - start:F0} s of flight in {clock.ElapsedMilliseconds} ms\n");
}

double Pitch(Flight f) => 90 - Vec3d.Angle(f.Nose, CelestialBody.Up(f.State.Position)) / Constants.Degree;

void Line(Flight f)
{
    Readings n = f.Read();
    MassProperties m = f.Mass;
    double arm = m.Center - f.Rocket.Stages[f.State.Stage].GimbalHeight;
    double gimbal = f.Engine == null ? 0 : f.Engine.FullThrust(f.Body.Air.Pressure(n.Altitude)) * Math.Sin(f.Engine.Gimbal * Constants.Degree) * arm / m.PitchInertia;
    Console.WriteLine($"{f.State.Time,6:F1} {n.Altitude / 1000,7:F2} km {f.SurfaceVelocity.Length,8:F1} {Pitch(f),7:F1} {n.AngleOfAttack / Constants.Degree,6:F1} {n.Mach,6:F2} {n.DynamicPressure / 1000,6:F1} {n.Thrust / 1000,8:F1} {n.Mass,8:F0} {gimbal / Constants.Degree,8:F1} deg/s2");
}

void Row(Flight f)
{
    Readings n = f.Read();
    csv!.WriteLine($"{f.State.Time:F2},{n.Altitude:F2},{f.SurfaceVelocity.Length:F3},{f.State.Velocity.Length:F3},{Pitch(f):F3},{n.AngleOfAttack / Constants.Degree:F3},{n.Mach:F4},{n.DynamicPressure:F1},{n.Thrust:F0},{n.Mass:F2},{f.State.Stage + 1}");
}

void PrintEvents(Flight f)
{
    foreach (FlightEvent e in f.Events) Console.WriteLine($"  T+{e.Time,7:F2}  {e.Kind} {e.Detail}");
    Console.WriteLine();
}

sealed class Checks
{
    private readonly List<(string line, bool ok)> _lines = new();

    public void Is(string what, bool ok) => _lines.Add(($"{what}", ok));

    public void Near(string what, double got, double expected, double within) =>
        _lines.Add(($"{what,-40} {got,10:F3}   expected {expected,10:F3} +/- {within}", Math.Abs(got - expected) <= within));

    public int Report()
    {
        foreach (var (line, ok) in _lines) Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {line}");
        return _lines.All(l => l.ok) ? 0 : 1;
    }
}
