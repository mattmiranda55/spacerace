using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The pistons that swing an engine's bell. The flight can ask for any angle at once, but metal takes a moment: they have a
    /// top speed, start and stop hard, and never go past where they were sent.
    /// </summary>
    public sealed class EngineSwing
    {
        /// <summary>Radians a second, and how much of that they gain or lose each second.</summary>
        public const double Fastest = 28 * Constants.Degree, Firmness = 260 * Constants.Degree;
        private const double ShortStep = 1 / 240.0;

        /// <summary>How far the bell is turned, in radians. It points the way the engine pushes the rocket sideways, so the mouth goes the other way.</summary>
        public Vec3d Angle { get; private set; }
        /// <summary>How fast that changes.</summary>
        public Vec3d Speed { get; private set; }

        /// <summary>The way the engine pushes, which was straight up.</summary>
        public Vec3d Push
        {
            get
            {
                double angle = Angle.Length;
                return angle == 0 ? Vec3d.UnitY : Angle * (Math.Sin(angle) / angle) + Vec3d.UnitY * Math.Cos(angle);
            }
        }

        public void Center() => Angle = Speed = Vec3d.Zero;

        /// <param name="sideways">The sideways share of the push it should have, as in <see cref="Flight.SwingOf"/>.</param>
        public void Follow(Vec3d sideways, double seconds)
        {
            double share = Math.Min(sideways.Length, 1);
            Vec3d goal = share == 0 ? Vec3d.Zero : sideways.Normalized * Math.Asin(share);
            for (double left = seconds; left > 1e-9; left -= ShortStep) Move(goal, Math.Min(left, ShortStep));
        }

        private void Move(Vec3d goal, double seconds)
        {
            Vec3d way = goal - Angle;
            double far = way.Length, most = Firmness * seconds;
            if (far <= most * seconds && Speed.Length <= 2 * most)
            {
                Angle = goal;
                Speed = Vec3d.Zero;
                return;
            }
            // As fast as it can still stop from. A little less than that, because it only finds out once a step.
            double fast = Math.Min(Fastest, Math.Min(Math.Sqrt(1.6 * Firmness * far), far / seconds));
            Speed += (way * (fast / far) - Speed).ClampedTo(most);
            Angle += Speed * seconds;
        }
    }
}
