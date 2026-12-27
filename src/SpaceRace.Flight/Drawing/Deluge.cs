using System;

namespace SpaceRace.Flight
{
    /// <summary>Water poured onto the launch pad from the start of a countdown until the rocket is gone. Only for looks: nothing here changes a flight.</summary>
    public sealed class Deluge
    {
        /// <summary>It runs for engines this close to the middle of the pad and this low, in meters.</summary>
        private const double Beside = 25, Below = 90;
        /// <summary>Seconds it runs on after the last engine is gone.</summary>
        private const double RunsOn = 2;
        /// <summary>Seconds a drop takes from the lip to the pad.</summary>
        public const double Fall = 1.6;

        private double _left;

        /// <summary>Seconds of falling the first drop has done, up to <see cref="Fall"/>.</summary>
        public double Front { get; private set; }
        /// <summary>The same for the last drop. 0 while it's running.</summary>
        public double Tail { get; private set; }
        public bool Falling => Front > Tail;
        public bool Landing => Falling && Front == Fall;

        public void Clear() => _left = Front = Tail = 0;

        /// <param name="middle">The middle of the launch pad, in the world.</param>
        public static bool Needs(Exhaust exhaust, Vec3d middle) => exhaust.Lit > 0 && exhaust.Height < Below && Beyond(exhaust, middle) < Beside;

        /// <summary>The engines blow into the pad.</summary>
        /// <param name="middle">The middle of the launch pad, in the world.</param>
        public static bool OverHole(Exhaust exhaust, LaunchPad pad, Vec3d middle) => Beyond(exhaust, middle) < pad.Hole;

        /// <summary>Meters along the ground from the middle of the pad to under the engines.</summary>
        private static double Beyond(Exhaust exhaust, Vec3d middle) => (exhaust.Nozzle - middle).Without(CelestialBody.Up(middle)).Length;

        public void Advance(bool needed, double seconds)
        {
            _left = needed ? RunsOn : _left - seconds;
            if (_left > 0)
            {
                if (Tail > 0) Front = Tail = 0;
                Front = Math.Min(Front + seconds, Fall);
            }
            else if (Falling)
            {
                Front = Math.Min(Front + seconds, Fall);
                Tail = Math.Min(Tail + seconds, Fall);
            }
        }
    }
}
