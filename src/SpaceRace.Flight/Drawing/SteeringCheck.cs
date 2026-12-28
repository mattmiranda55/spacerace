using System;

namespace SpaceRace.Flight
{
    /// <summary>The engines trying out their steering on the pad: to each side and back, then once round. It's over before the water comes on.</summary>
    public static class SteeringCheck
    {
        /// <summary>Seconds to go when it starts.</summary>
        public const double Starts = Countdown.Final + 5;
        private const double EachWay = 0.7, Round = 1.7;
        private static readonly Vec3d[] Ways = { Vec3d.UnitX, -Vec3d.UnitX, Vec3d.UnitZ, -Vec3d.UnitZ };

        /// <summary>Where the bells should be, as a share of how far they can swing.</summary>
        /// <param name="left">Seconds to go.</param>
        public static Vec3d At(double left)
        {
            double since = Starts - left;
            if (since < 0) return Vec3d.Zero;
            int way = (int)(since / EachWay);
            if (way < Ways.Length) return Ways[way];
            double turn = 2 * Math.PI * (since - Ways.Length * EachWay) / Round;
            // On from where the last one left it.
            return turn < 2 * Math.PI ? new Vec3d(Math.Sin(turn), 0, -Math.Cos(turn)) : Vec3d.Zero;
        }
    }
}
