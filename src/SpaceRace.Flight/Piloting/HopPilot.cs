using System;

namespace SpaceRace.Flight
{
    /// <summary>Flies a hopper up, across to a mark, and back down onto its legs.</summary>
    public sealed class HopPilot : IPilot
    {
        private const double ClimbSpeed = 12, CrossSpeed = 5, TouchdownSpeed = 1.5, Braking = 1.5;
        private const double MaxLean = 8 * Constants.Degree;

        private enum Leg { Climb, Cross, Descend, Done }

        private readonly double _height;
        private readonly GroundSite _mark;
        private Leg _leg = Leg.Climb;

        public HopPilot(double height, GroundSite mark) { _height = height; _mark = mark; }

        /// <summary>Distance from the mark along the ground.</summary>
        public double Miss(Flight flight) => ToMark(flight).Length;

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (_leg == Leg.Done) return;
            if (_leg == Leg.Descend && s.Phase == FlightPhase.Grounded) { _leg = Leg.Done; return; }
            flight.Ignite();

            Vec3d up = CelestialBody.Up(s.Position);
            Vec3d speed = flight.SurfaceVelocity;
            Vec3d across = ToMark(flight);
            Vec3d drift = speed.Without(up);
            double foot = flight.FootAltitude;

            if (_leg == Leg.Climb && foot > _height - 2) _leg = Leg.Cross;
            if (_leg == Leg.Cross && across.Length < 0.5 && drift.Length < 0.3) _leg = Leg.Descend;

            var (wantedUp, brake) = _leg == Leg.Descend ? DescentPlan(foot) : ClimbPlan(_height - foot);
            // Straight up until it's clear of the pad.
            Vec3d wantedDrift = foot < 25 && _leg == Leg.Climb ? Vec3d.Zero : (across * 0.25).ClampedTo(CrossSpeed);

            double gravity = flight.Body.Gravity(s.Position).Length;
            double climb = gravity + brake + 1.2 * (wantedUp - Vec3d.Dot(speed, up));
            Vec3d lean = ((wantedDrift - drift) * 0.6).ClampedTo(gravity * Math.Tan(MaxLean));
            s.NoseTarget = up * gravity + lean;

            double full = flight.Engine!.FullThrust(flight.Body.Air.Pressure(flight.Altitude));
            s.Throttle = Math.Clamp(climb * flight.Mass.Mass / (full * Vec3d.Dot(flight.Nose, up)), 0, 1);
        }

        /// <summary>Climb speed that can still stop at the top, and the braking that goes with it.</summary>
        private static (double speed, double brake) ClimbPlan(double left)
        {
            double stopping = Math.Sign(left) * Math.Sqrt(2 * Braking * Math.Abs(left));
            if (stopping > ClimbSpeed) return (ClimbSpeed, 0);
            return Math.Abs(left) < 2 ? (left * 0.8, 0) : (Math.Max(stopping, -3), left > 0 ? -Braking : 0);
        }

        private static (double speed, double brake) DescentPlan(double foot)
        {
            double speed = Math.Sqrt(TouchdownSpeed * TouchdownSpeed + 2 * Braking * Math.Max(foot - 1, 0));
            return speed > ClimbSpeed ? (-ClimbSpeed, 0) : (-speed, foot > 1 ? Braking : 0);
        }

        private Vec3d ToMark(Flight flight)
        {
            Vec3d mark = flight.Body.PointAbove(_mark, 0, flight.State.Time);
            return (mark - flight.State.Position).Without(CelestialBody.Up(flight.State.Position));
        }
    }
}
