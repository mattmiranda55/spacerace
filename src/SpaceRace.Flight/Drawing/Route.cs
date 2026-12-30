using System;
using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>The next time the engines have to burn.</summary>
    public readonly struct NextBurn
    {
        /// <summary>By the flight's clock.</summary>
        public readonly double At;
        /// <summary>How long it takes.</summary>
        public readonly double Takes;
        /// <summary>How it changes the velocity, in m/s.</summary>
        public readonly Vec3d By;
        /// <summary>It takes them home, instead of up.</summary>
        public readonly bool Home;

        public NextBurn(double at, double takes, Vec3d by, bool home) { At = at; Takes = takes; By = by; Home = home; }

        /// <summary>The one that a flight waits for, or null.</summary>
        public static NextBurn? Of(Flight flight, WayHome? home)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return null;
            if (home != null) return home.Now <= WayHome.Step.Burn && home.BurnsAt is double at ? new NextBurn(at, home.BurnTakes(flight), home.Change, true) : (NextBurn?)null;
            Orbit orbit = flight.Orbit;
            // Nothing to round out before it gets to space, or when it can't.
            if (flight.Burning || flight.Engine == null || !orbit.IsClosed || Ascent.InOrbit(flight) || Ascent.Apoapsis(flight) < flight.Body.Air.Top || Vec3d.Dot(s.Velocity, s.Position) < 0) return null;
            double change = Math.Sqrt(orbit.Mu / orbit.ApoapsisRadius) - orbit.AngularMomentum / orbit.ApoapsisRadius;
            return new NextBurn(s.Time + Ascent.SecondsToRounding(flight), change * flight.Mass.Mass / flight.ThrustIn(0), Ascent.Ahead(s) * change, false);
        }
    }

    /// <summary>A flight's path round the planet, for a map. Places are in planet radii from its middle, turned the way the ground is now.</summary>
    public sealed class Route
    {
        private const int Steps = 120;
        /// <summary>A path is drawn out to here at most, in planet radii.</summary>
        private const double Farthest = 8;

        public Vec3d You { get; private set; }
        /// <summary>Until the burn or the air, after the burn, and the rest of the way round.</summary>
        public readonly List<Vec3d> Next = new List<Vec3d>(), Then = new List<Vec3d>(), Rest = new List<Vec3d>();
        /// <summary>Where the burn starts and where it falls into the air, if it does.</summary>
        public Vec3d? Burn { get; private set; }
        public Vec3d? Entry { get; private set; }
        /// <summary>When that is, by the flight's clock.</summary>
        public double? EntersAt { get; private set; }
        /// <summary>The farthest out it goes.</summary>
        public double Top { get; private set; } = 1;
        /// <summary>The way it goes round, one long. Zero on the ground.</summary>
        public Vec3d Round { get; private set; }

        public Route(Flight flight, NextBurn? burn)
        {
            FlightState s = flight.State;
            CelestialBody body = flight.Body;
            Quatd ground = body.Turned(s.Time);
            Vec3d Seen(Vec3d at) => ground.InverseRotate(at) / body.Radius;
            You = Seen(s.Position);
            Top = Math.Max(You.Length, 1);
            if (s.Phase != FlightPhase.Flying) return;
            Orbit orbit = flight.Orbit;
            Round = ground.InverseRotate(Vec3d.Cross(s.Position, s.Velocity)).Normalized;
            double air = body.Radius + body.Air.Top, falls = orbit.TimeToFallBelow(body.Radius), enters = flight.Altitude < body.Air.Top ? double.PositiveInfinity : orbit.TimeToFallBelow(air);
            double lap = Math.Min(falls, orbit.IsClosed ? orbit.Period : 1_000);
            double? wait = burn is { Home: true } next ? Math.Max(next.At + next.Takes / 2 - s.Time, 0) : burn?.At - s.Time;
            double turns = Math.Min(wait ?? enters, lap);
            Add(Next, s.Position, s.Velocity, 0, turns);
            if (turns < lap) Add(Rest, s.Position, s.Velocity, turns, lap);
            if (burn is { } comes) Burn = Seen(Kepler.Propagate(s.Position, s.Velocity, body.Mu, Math.Max(comes.At - s.Time, 0)).position);
            if (burn is { Home: true } home && wait is double starts)
            {
                var (at, speed) = Kepler.Propagate(s.Position, s.Velocity, body.Mu, starts);
                speed += home.By;
                enters = Orbit.FromState(at, speed, body.Mu).TimeToFallBelow(air);
                if (double.IsInfinity(enters)) return;
                Add(Then, at, speed, 0, enters);
                enters += starts;
                Entry = Then[^1];
            }
            else if (!double.IsInfinity(enters) && enters <= lap) Entry = Seen(Kepler.Propagate(s.Position, s.Velocity, body.Mu, enters).position);
            if (Entry != null) EntersAt = s.Time + enters;

            void Add(List<Vec3d> to, Vec3d r, Vec3d v, double from, double till)
            {
                int steps = Math.Max((int)Math.Ceiling(Steps * (till - from) / Math.Max(lap, 1)), 2);
                for (int i = 0; i <= steps; i++)
                {
                    double t = from + (till - from) * i / steps;
                    Vec3d at = Seen(t == 0 ? r : Kepler.Propagate(r, v, body.Mu, t).position);
                    if (at.Length > Farthest) break;
                    Top = Math.Max(Top, at.Length);
                    to.Add(at);
                }
            }
        }
    }
}
