using System;

namespace SpaceRace.Flight
{
    /// <summary>The way out of the small capsule: a cap that swings off its nose, and a hatch under it. There's no airlock, so the whole cabin lets its air out.</summary>
    public sealed class NoseHatch
    {
        /// <summary>The valves are two holes this wide, in meters, and the hatch is this big around.</summary>
        private const double Valve = 0.10, HatchRadius = 0.535;
        /// <summary>What the tanks give back, in kg/s.</summary>
        private const double Refills = 0.45;
        /// <summary>Seconds that the cap and the hatch take to swing.</summary>
        public const double CapTakes = 12, HatchTakes = 5;
        private static readonly double Hole = AirRoom.Holes(2, Valve);

        /// <summary>What's left of the cabin around the seats.</summary>
        public readonly AirRoom Air = new AirRoom(12);
        /// <summary>How far each is open, from 0 for shut to 1.</summary>
        public double Cap { get; private set; }
        public double Hatch { get; private set; }

        /// <summary>Someone wants to go out.</summary>
        public bool Opens;
        /// <summary>Nobody is in the way of the hatch.</summary>
        public bool Clear = true;

        public bool IsOpen => Hatch == 1;
        private bool HatchOpens => Opens && Cap == 1 && AirRoom.CanOpen(Air.Pressure, 0, HatchRadius);
        /// <summary>The hatch is about to swing, or already does.</summary>
        public bool Moves => HatchOpens ? Hatch < 1 : Hatch > 0;
        /// <summary>The nose is whole and there's air to breathe, so the capsule can fly on.</summary>
        public bool IsShut => !Opens && Cap == 0 && Hatch == 0 && Air.Pressure > AirRoom.Breathable;

        public void Step(double seconds)
        {
            if (Clear) Hatch = Math.Clamp(Hatch + (HatchOpens ? seconds : -seconds) / HatchTakes, 0, 1);
            // The hatch needs the room under the cap.
            Cap = Math.Clamp(Cap + (Opens || Hatch > 0 ? seconds : -seconds) / CapTakes, 0, 1);
            if (Hatch > 0) return;
            if (Opens) Air.Through(Hole, 0, seconds);
            else Air.Fill(Refills, seconds);
        }
    }
}
