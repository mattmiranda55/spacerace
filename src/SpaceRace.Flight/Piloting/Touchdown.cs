using System;

namespace SpaceRace.Flight
{
    /// <summary>Works out where and when a falling rocket reaches the ground, engines off and engines first.</summary>
    public readonly struct Touchdown
    {
        private const double StepSeconds = 0.5, LongestFall = 1000;

        /// <summary>Seconds from now. Infinite if it won't come down soon.</summary>
        public readonly double Seconds;
        /// <summary>Where it hits, in the frame that doesn't turn, when it hits.</summary>
        public readonly Vec3d Position;
        /// <summary>The clock when it hits.</summary>
        public readonly double Time;

        private Touchdown(double seconds, Vec3d position, double time) { Seconds = seconds; Position = position; Time = time; }

        public static Touchdown Predict(Flight flight)
        {
            CelestialBody body = flight.Body;
            Vec3d r = flight.State.Position, v = flight.State.Velocity;
            double drag = flight.Shape.FallingDragArea(true) / (2 * flight.Mass.Mass);
            double t = 0;
            while (t < LongestFall)
            {
                // Smaller steps in thick air, where speed changes quickly.
                double dt = body.Altitude(r) < 25_000 ? StepSeconds / 2 : StepSeconds;
                Vec3d a = Pull(r, v), vHalf = v + a * (dt / 2), rHalf = r + v * (dt / 2);
                Vec3d next = r + vHalf * dt;
                double height = body.Altitude(next);
                if (height <= 0)
                {
                    double before = body.Altitude(r);
                    double part = before <= 0 ? 0 : before / (before - height);
                    t += dt * part;
                    return new Touchdown(t, r + (next - r) * part, flight.State.Time + t);
                }
                v += Pull(rHalf, vHalf) * dt;
                r = next;
                t += dt;
            }
            return new Touchdown(double.PositiveInfinity, r, flight.State.Time + t);

            Vec3d Pull(Vec3d at, Vec3d speed)
            {
                Vec3d wind = body.SurfaceVelocity(at, speed);
                return body.Gravity(at) - wind * (wind.Length * body.Air.Density(body.Altitude(at)) * drag);
            }
        }

        /// <summary>From where it will hit to a spot on the ground, along the ground, seen from the rocket now.</summary>
        public Vec3d MissTo(GroundSite site, Flight flight)
        {
            // Both are taken back to where that ground is now, so the answer turns with the planet.
            Vec3d hit = flight.Body.PointAbove(flight.Body.SiteUnder(Position, Time), 0, flight.State.Time);
            Vec3d spot = flight.Body.PointAbove(site, 0, flight.State.Time);
            return (spot - hit).Without(CelestialBody.Up(spot));
        }
    }
}
