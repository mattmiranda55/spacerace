using System;

namespace SpaceRace.Flight
{
    /// <summary>Jets that push someone around in space with cold nitrogen, for as long as it lasts.</summary>
    public sealed class JetPack
    {
        /// <summary>Nitrogen's heat capacity ratio and gas constant, how warm it is, and how much of its pressure is left where it leaves a nozzle.</summary>
        private const double Gamma = 1.4, GasConstant = 296.8, Warmth = 293, PressureLeft = 0.01;
        /// <summary>How fast the gas leaves, in m/s: what a nozzle makes of its warmth. It comes to about 670.</summary>
        public static readonly double ExhaustSpeed = Math.Sqrt(2 * Gamma / (Gamma - 1) * GasConstant * Warmth * (1 - Math.Pow(PressureLeft, (Gamma - 1) / Gamma)));
        /// <summary>How fast the ship fills one up, in kg/s.</summary>
        private const double Fills = 1;

        /// <summary>What it weighs empty, and how much nitrogen goes in, in kg.</summary>
        public readonly double Mass, FullTank;
        /// <summary>What it pushes with, in newtons.</summary>
        public readonly double Thrust;
        /// <summary>Nitrogen left, in kg.</summary>
        public double Gas { get; private set; }

        private JetPack(double mass, double tank, double thrust) { (Mass, FullTank, Thrust, Gas) = (mass, tank, thrust, tank); }

        /// <summary>The one that hangs outside the airlock.</summary>
        public static JetPack Big() => new JetPack(60, 12, 90);
        /// <summary>The jets that are part of the spacewalk suit, enough to get back with. NASA's are called SAFER, and are as strong.</summary>
        public static JetPack OnTheSuit() => new JetPack(10, 1.4, 14);

        /// <summary>The share of the gas that's left.</summary>
        public double Left => Gas / FullTank;
        public void Refill(double seconds) => Gas = Math.Min(Gas + Fills * seconds, FullTank);

        /// <summary>Uses up the gas for a push, in newton-seconds.</summary>
        /// <returns>The share of it that there was gas for.</returns>
        internal double Use(double push)
        {
            double uses = push / ExhaustSpeed;
            if (uses <= 0) return 0;
            double part = Math.Min(1, Gas / uses);
            Gas = Math.Max(Gas - uses, 0);
            return part;
        }
    }
}
