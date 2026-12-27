using System;

namespace SpaceRace.Flight
{
    /// <summary>A small three-cylinder engine with four gears and reverse, which shifts by itself.</summary>
    public sealed class Gearbox
    {
        public const double Idle = 900, Fastest = 7_200;
        /// <summary>How long the engine lets go of the wheels to change gear, in seconds.</summary>
        private const double ShiftTime = 0.22;
        private const double ShiftUp = 5_900, ShiftDown = 2_300, Final = 5.1, Loss = 0.87, MostTorque = 62, Peak = 4_000;
        /// <summary>How hard the engine holds the truck back with the pedal up, in Nm at its fastest.</summary>
        private const double Holds = 14;
        private static readonly double[] Ratios = { 3.9, 2.35, 1.52, 1.0 };

        private double _shifting;

        /// <summary>From 1 to 4, or -1 for reverse.</summary>
        public int Gear { get; private set; } = 1;
        /// <summary>In turns per minute.</summary>
        public double Revs { get; private set; } = Idle;

        private double Ratio => (Gear < 0 ? -Ratios[0] : Ratios[Gear - 1]) * Final;

        public void Reverse(bool backward)
        {
            if (backward == Gear < 0) return;
            Gear = backward ? -1 : 1;
            _shifting = ShiftTime;
        }

        /// <summary>How hard the wheels push the truck ahead, in N.</summary>
        /// <param name="pedal">From 0 to 1.</param>
        /// <param name="speed">How fast the truck goes ahead, in m/s.</param>
        public double Push(double seconds, double pedal, double speed)
        {
            double turns = speed / Truck.WheelRadius * Ratio * 60 / (2 * Math.PI);
            if (Gear > 0 && _shifting <= 0)
            {
                if (turns > ShiftUp && Gear < Ratios.Length) Shift(1);
                else if (turns < ShiftDown && Gear > 1) Shift(-1);
            }
            bool free = _shifting > 0;
            _shifting = Math.Max(_shifting - seconds, 0);
            // The clutch slips when it pulls away, so the engine turns faster than the wheels do.
            double goal = Math.Clamp(Math.Max(turns, Idle + pedal * 1_600), Idle, Fastest);
            Revs += (goal - Revs) * (1 - Math.Exp(-(free ? 7 : 14) * seconds));
            if (free) return 0;
            double pulls = turns < Fastest ? pedal * MostTorque * Math.Max(1 - 0.35 * Math.Pow((Revs - Peak) / Peak, 2), 0) : 0;
            double drags = (1 - pedal) * Holds * Math.Clamp(turns / Fastest, 0, 1);
            return (pulls - drags) * Ratio * Loss / Truck.WheelRadius;
        }

        private void Shift(int way)
        {
            Gear += way;
            _shifting = ShiftTime;
        }
    }
}
