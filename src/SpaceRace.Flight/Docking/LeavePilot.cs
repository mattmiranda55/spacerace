using System;

namespace SpaceRace.Flight
{
    /// <summary>Takes a last stage away from the station it brought a part to. It backs off, then slows down until its path goes through the air, where it burns up.</summary>
    internal sealed class LeavePilot : IPilot
    {
        /// <summary>It turns round and burns from this far past the station's own reach, and passes it at least this far off, in meters.</summary>
        private const double TurnsAt = 150, PassesAt = 40;
        /// <summary>How fast it backs off, in m/s, and how low its path has to come, in meters above the ground.</summary>
        private const double BacksAt = 2, ComesDownTo = 20_000;

        private readonly Station _station;
        private readonly Thrusting _jets = new Thrusting();
        private Vec3d _nose, _way;

        public LeavePilot(Station station) { _station = station; }

        public void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return;
            if (flight.Orbit.PeriapsisRadius < flight.Body.Radius + ComesDownTo)
            {
                flight.CutOff();
                return;
            }
            Vec3d from = s.Position - _station.Position;
            if (_way.LengthSquared == 0 && from.Length < _station.Reach + TurnsAt)
            {
                if (_nose.LengthSquared == 0) _nose = flight.Nose;
                s.NoseTarget = _nose;
                _jets.Fire(flight, _station.Velocity + from.Normalized * BacksAt - s.Velocity, 0.05);
                return;
            }
            if (_way.LengthSquared == 0) _way = Past(from, -s.Velocity.Normalized, CelestialBody.Up(s.Position));
            s.NoseTarget = _way;
            s.Throttle = 1;
            if (Vec3d.Angle(flight.Nose, _way) < 5 * Constants.Degree) flight.Ignite();
        }

        /// <summary>The nearest way to one that misses the station.</summary>
        private Vec3d Past(Vec3d from, Vec3d way, Vec3d up)
        {
            Vec3d back = -from.Normalized;
            double least = Math.Asin(Math.Min((_station.Reach + PassesAt) / from.Length, 1));
            if (Vec3d.Angle(back, way) >= least) return way;
            // Straight at it, down is the better side to pass on.
            Vec3d side = way.Without(back);
            side = (side.Length > 0.05 ? side : -up.Without(back)).Normalized;
            return Quatd.FromAxisAngle(Vec3d.Cross(back, side), least).Rotate(back);
        }
    }
}
