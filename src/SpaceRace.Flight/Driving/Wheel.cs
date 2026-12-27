using System;

namespace SpaceRace.Flight
{
    /// <summary>One of the truck's wheels, on its own spring.</summary>
    public sealed class Wheel
    {
        /// <summary>How far the wheel goes up and down from where it is with the truck standing still, in meters.</summary>
        public const double MostUp = 0.11, MostDown = 0.13;
        /// <summary>How far the spring gives under the truck's own weight.</summary>
        private const double Sag = 0.075;
        private const double Damping = 0.42, BumpStop = 6;
        /// <summary>Where along the bottom of the tyre it feels for the ground, as part of its radius.</summary>
        private static readonly double[] Feelers = { 0, -0.42, 0.42, -0.8, 0.8 };

        /// <summary>Its middle on the truck, with the truck standing still.</summary>
        public readonly Vec3d At;
        public readonly bool Steers;
        private readonly double _spring, _damper, _load;

        /// <summary>How far up it is from where it is at rest.</summary>
        public double Up { get; private set; } = -MostDown;
        /// <summary>How hard the ground pushes on it, in N.</summary>
        public double Load { get; private set; }
        public bool Touches { get; private set; }
        public Vec3d Ground { get; private set; }
        public Vec3d Normal { get; private set; } = Vec3d.UnitY;
        public Footing Footing { get; private set; }
        /// <summary>How far it has turned, in radians.</summary>
        public double Turned;
        /// <summary>How much faster than the tyre holds it was pushed, from 0. Over about 0.3 it slides.</summary>
        public double Slides;

        /// <param name="load">What it carries standing still, in N.</param>
        public Wheel(Vec3d at, bool steers, double load)
        {
            At = at; Steers = steers; _load = load;
            _spring = load / Sag;
            _damper = 2 * Damping * Math.Sqrt(_spring * load / Constants.StandardGravity);
        }

        /// <summary>Feels for the ground and works out how hard the spring pushes.</summary>
        public void Feel(IRoad road, Vec3d truck, Quatd turn, double seconds)
        {
            const double r = Truck.WheelRadius;
            Vec3d up = turn.Rotate(Vec3d.UnitY), ahead = turn.Rotate(Vec3d.UnitZ), middle = truck + turn.Rotate(At);
            double highest = -MostDown, before = Up;
            bool touched = Touches;
            Touches = false;
            foreach (double part in Feelers)
            {
                double along = part * r, round = Math.Sqrt(r * r - along * along);
                // From above the wheel at its highest.
                double above = MostUp + r;
                if (!(road.Along(middle + ahead * along + up * above, -up, above + MostDown + round) is Touch touch) || Vec3d.Dot(touch.Normal, up) < 0.2) continue;
                double height = above - touch.Distance + round;
                if (Touches && height <= highest) continue;
                (Touches, highest, Normal, Footing) = (true, height, touch.Normal, touch.Footing);
                Ground = middle + ahead * along + up * (above - touch.Distance);
            }
            Up = Math.Min(highest, MostUp);
            if (!Touches)
            {
                Load = 0;
                return;
            }
            double speed = touched ? (Up - before) / seconds : 0, push = _spring * (Up + Sag) + _damper * speed;
            // Rubber stops at the end of its travel.
            if (Up > MostUp * 0.6) push += _spring * BumpStop * (Up - MostUp * 0.6);
            Load = Math.Clamp(push, 0, 7 * _load);
        }
    }
}
