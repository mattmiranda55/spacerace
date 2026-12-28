using System;

namespace SpaceRace.Flight
{
    /// <summary>The last seconds before the engines light. The flight waits for it, so a launch goes the same with or without one.</summary>
    public sealed class Countdown
    {
        /// <summary>The last of it, when the water comes on.</summary>
        public const double Final = 3;

        /// <summary>How long the whole of it is.</summary>
        public readonly double Length;
        /// <summary>Seconds to go.</summary>
        public double Left { get; private set; }
        public bool Running { get; private set; }

        public Countdown(double length = SteeringCheck.Starts) { Left = Length = length; }

        public void Start()
        {
            if (!Running) Left = Length;
            Running = true;
        }

        public void Stop()
        {
            Running = false;
            Left = Length;
        }

        /// <summary>True once, when it gets to zero.</summary>
        public bool Advance(double seconds)
        {
            if (!Running) return false;
            Left = Math.Max(Left - seconds, 0);
            if (Left > 0) return false;
            Running = false;
            return true;
        }
    }
}
