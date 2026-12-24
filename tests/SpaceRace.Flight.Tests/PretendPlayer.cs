namespace SpaceRace.Flight.Tests;

/// <summary>
/// Someone holding keys: decides four times a second, a quarter second behind, and every key is all or nothing.
/// </summary>
internal sealed class PretendPlayer
{
    private const double Every = 0.25, Behind = 0.25;

    /// <summary>Seconds late letting go of the burn home, and the share of the right height to start the landing burn at.</summary>
    public double LetGoLate = 0.5, BurnAt = 1.1;
    /// <summary>Seconds late stopping and lighting the engine on the way up.</summary>
    public double LaunchLate;
    public bool Steers = true;

    private readonly Queue<(double at, double right, double forward, double climb)> _keys = new();
    private double _next = double.NegativeInfinity, _letGo = double.PositiveInfinity, _since = double.NaN;
    private bool _landing, _separate;
    private double _orbit, _reserve;

    /// <summary>Flies whichever half they're with, for one step.</summary>
    public void Fly(Mission m)
    {
        (_orbit, _reserve) = (m.OrbitAltitude, m.BoosterReserve);
        Press(m.Current, m.Hands);
        if (_separate) m.Separate();
        _separate = false;
    }

    /// <summary>Lets go of everything, as when swapping halves.</summary>
    public void HandsOff() { _keys.Clear(); _next = double.NegativeInfinity; _since = double.NaN; }

    public void Press(Flight f, HandControls hands)
    {
        double t = f.State.Time;
        if (t >= _next)
        {
            _next = t + Every;
            (double right, double forward, double climb) = hands is BoosterHandPilot b ? ComeHome(f, b) : (0, 0, GoToOrbit(f, hands is LaunchHandPilot { Rounding: true }));
            _keys.Enqueue((t + Behind, right, forward, climb));
        }
        while (_keys.Count > 0 && _keys.Peek().at <= t) (_, hands.Right, hands.Forward, hands.Climb) = _keys.Dequeue();
    }

    private (double, double, double) ComeHome(Flight f, BoosterHandPilot pilot)
    {
        double t = f.State.Time;
        Vec3d up = CelestialBody.Up(f.State.Position), miss = pilot.Miss(f);
        if (!pilot.ComingDown)
        {
            if (miss.Length < 2_500) _letGo = Math.Min(_letGo, t + LetGoLate);
            return (0, 0, t < _letGo ? 1 : 0);
        }
        _landing |= f.Altitude < 10_000 && f.FootAltitude < BoosterHandPilot.BurnHeight(f) * BurnAt;
        Vec3d want = _landing
            ? f.Body.PointAbove(GroundSite.LandingPad, 0, t) - f.State.Position - f.SurfaceVelocity.Without(up) * 2 : miss;
        if (!Steers || f.Altitude > 25_000) return (0, 0, _landing ? 1 : 0);
        return (Key(Vec3d.Dot(want, CelestialBody.East(f.State.Position))), Key(Vec3d.Dot(want, CelestialBody.North(f.State.Position))),
            _landing ? 1 : 0);

        double Key(double meters) => Math.Abs(meters) > (_landing ? 4 : 40) ? Math.Sign(meters) : 0;
    }

    /// <summary>Follows the readouts: how high the path tops out, how thick the air is, and when to round it out.</summary>
    private double GoToOrbit(Flight f, bool rounding)
    {
        FlightState s = f.State;
        if (f.Engine == null) return 0;
        double top = Ascent.Apoapsis(f);
        if (s.EngineOn)
        {
            if (Ascent.InOrbit(f)) return 0;
            bool saving = s.Stage == 0 && s.Propellant[0] < f.Rocket.Stages[0].Propellant * _reserve;
            bool enough = saving || top > (s.Stage == 0 ? Ascent.StagingApoapsis : _orbit) && !rounding;
            return Late(enough) ? -1 : 0;
        }
        if (s.Phase == FlightPhase.Grounded) return 1;
        if (s.Stage == 0)
        {
            _separate = f.Read().DynamicPressure < Ascent.ThinAir;
            return 0;
        }
        if (Ascent.InOrbit(f)) { _separate = true; return 0; }
        if (f.Altitude < f.Body.Air.Top) return top < _orbit * 0.98 ? 1 : 0;
        if (top < _orbit * 0.95) return 1;
        return Late(Ascent.SecondsToRounding(f) <= 0) ? 1 : 0;

        bool Late(bool due)
        {
            if (!due) { _since = double.NaN; return false; }
            if (double.IsNaN(_since)) _since = s.Time;
            if (s.Time < _since + LaunchLate) return false;
            _since = double.NaN;
            return true;
        }
    }
}
