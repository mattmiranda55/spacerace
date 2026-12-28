using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Holds a ship with wings belly first, and steers it by leaning. The air pushes along its back, so with its nose a little into
    /// the wind it's pushed the way the nose points, and rolled over a little it's pushed to that side. Autopilots and assists share it.
    /// </summary>
    internal sealed class BellyFall
    {
        /// <summary>The most it's pushed sideways, as a share of how hard the air brakes it.</summary>
        public const double MostPush = 0.4;
        /// <summary>The furthest it rolls. Only its wings push sideways then, because its body is round.</summary>
        private const double MostRoll = 25 * Constants.Degree;
        /// <summary>Slower than this over the ground, it keeps the heading it had, in m/s.</summary>
        private const double KeepsHeading = 60;
        /// <summary>How fast the nose swings round the wind, in radians a second, and the push that's too small to swing it for.</summary>
        private const double SwingRate = 6 * Constants.Degree, TooSmall = 0.12;

        private double _swung;

        /// <summary>The way it goes over the ground, level, in world axes.</summary>
        public Vec3d Heading { get; private set; }

        /// <summary>Follows the way it's going. Call it once a step.</summary>
        public void Follow(Flight flight)
        {
            if (_facing) return;
            Vec3d along = flight.SurfaceVelocity.Without(CelestialBody.Up(flight.State.Position));
            if (along.Length > KeepsHeading || Heading.LengthSquared == 0) Heading = along.Normalized;
        }

        /// <summary>Turns the heading toward a level direction and keeps it there, whichever way it goes. Call it once a step.</summary>
        public void Face(Vec3d way)
        {
            _facing = true;
            double left = Vec3d.Angle(Heading, way), most = SwingRate * Flight.StepLength;
            if (left > most) Heading = Quatd.FromAxisAngle(Vec3d.Cross(Heading, way).Normalized, most).Rotate(Heading);
            else Heading = way.Normalized;
        }
        private bool _facing;

        /// <summary>Two directions square to the wind to push in: up while it's fast and ahead once it drops, and to the left of its heading.</summary>
        public static (Vec3d lift, Vec3d side) Ways(Vec3d wind, Vec3d up, Vec3d heading)
        {
            Vec3d way = wind.Normalized, left = Vec3d.Cross(up, heading).Normalized;
            return (Vec3d.Cross(way, left).Normalized, left.Without(way).Normalized);
        }

        /// <summary>Points it so the air pushes it that way, as shares of how hard the air brakes it.</summary>
        /// <param name="steady">Its nose stays on the heading, and only its wings push it to the side.</param>
        public void Lean(BuiltFlight flight, double lift, double side, bool steady = false)
        {
            FlightState s = flight.State;
            s.BellyFirst = true;
            s.WingsIn = s.TurnsFast = false;
            Vec3d wind = flight.SurfaceVelocity.Normalized;
            var (ahead, left) = Ways(wind, CelestialBody.Up(s.Position), Heading);
            double all = Math.Sqrt(lift * lift + side * side);
            if (all > MostPush) (lift, side) = (lift * MostPush / all, side * MostPush / all);
            // The whole body pushes along the nose and only the wings across it, so the nose swings round toward a bigger push, or straight away from it.
            double way = lift < 0 ? -1 : 1, goal = steady ? 0 : Math.Atan2(side * way, Math.Abs(lift) + TooSmall), most = SwingRate * Flight.StepLength;
            _swung += Math.Clamp(goal - _swung, -most, most);
            Vec3d nose = ahead * Math.Cos(_swung) + left * Math.Sin(_swung), across = left * Math.Cos(_swung) - ahead * Math.Sin(_swung);
            double along = Math.Atan(lift * Math.Cos(_swung) + side * Math.Sin(_swung));
            double rest = side * Math.Cos(_swung) - lift * Math.Sin(_swung);
            double roll = Math.Clamp(Math.Atan(rest / flight.WingShare), -MostRoll, MostRoll);
            Vec3d pointed = nose * Math.Cos(along) + wind * Math.Sin(along);
            Vec3d belly = wind.Without(pointed).Normalized * Math.Cos(roll) - across * Math.Sin(roll);
            s.NoseTarget = pointed;
            s.SideTarget = Vec3d.Cross(pointed, belly);
        }

        /// <summary>Where and when it comes down, if it keeps being pushed the same way.</summary>
        /// <param name="drag">Coefficient times area over twice the mass.</param>
        /// <param name="heading">The one it has now, if it's in the air already.</param>
        /// <param name="down">How high it stops looking, in meters.</param>
        public static (Vec3d position, double time) Predict(CelestialBody body, Vec3d r, Vec3d v, double time, double drag, double lift, double side, Vec3d heading = default, double down = 0)
        {
            // Nothing happens above the air, so it goes there in one go.
            double top = body.Radius + body.Air.Top;
            if (r.Length > top)
            {
                double wait = Orbit.FromState(r, v, body.Mu).TimeToFallBelow(top);
                if (double.IsInfinity(wait)) return (r, double.PositiveInfinity);
                (r, v) = Kepler.Propagate(r, v, body.Mu, wait);
                time += wait;
            }
            for (int i = 0; i < 20_000; i++)
            {
                double high = body.Altitude(r) - down, dt = high < 45_000 ? 0.5 : 1;
                Vec3d up = CelestialBody.Up(r), along = body.SurfaceVelocity(r, v).Without(up);
                if (along.Length > KeepsHeading || heading.LengthSquared == 0) heading = along.Normalized;
                Vec3d half = v + Pull(r, v) * (dt / 2), middle = r + v * (dt / 2), next = r + half * dt;
                double low = body.Altitude(next) - down;
                if (low <= 0)
                {
                    double part = high <= 0 ? 0 : high / (high - low);
                    return (r + (next - r) * part, time + dt * part);
                }
                v += Pull(middle, half) * dt;
                r = next;
                time += dt;
            }
            return (r, double.PositiveInfinity);

            Vec3d Pull(Vec3d at, Vec3d speed)
            {
                double density = body.Air.Density(body.Altitude(at));
                Vec3d pull = body.Gravity(at);
                if (density <= 0) return pull;
                Vec3d wind = body.SurfaceVelocity(at, speed);
                var (ahead, left) = Ways(wind, CelestialBody.Up(at), heading);
                return pull + ((ahead * lift + left * side) * wind.Length - wind) * (wind.Length * density * drag);
            }
        }

        /// <summary>How far it would come down from a spot: ahead of it and to its left, in meters.</summary>
        public static (double ahead, double left) Miss(CelestialBody body, (Vec3d position, double time) hit, GroundSite spot, Vec3d heading)
        {
            Vec3d at = body.PointAbove(spot, 0, hit.time), up = CelestialBody.Up(at), from = hit.position - at;
            Vec3d along = heading.Without(up).Normalized;
            return (Vec3d.Dot(from, along), Vec3d.Dot(from, Vec3d.Cross(up, along)));
        }
    }
}
