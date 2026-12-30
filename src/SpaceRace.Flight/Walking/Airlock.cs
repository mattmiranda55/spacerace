using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The room between the large ship's cabin and its cargo bay. Its upper hatch opens into the cabin and its lower one into the room itself, so the air holds
    /// each of them shut until it's the same on both sides, and they're never open at once.
    /// </summary>
    public sealed class Airlock
    {
        /// <summary>The valves are two holes this wide, in meters, and the hatches are this big around.</summary>
        private const double Valve = 0.10, HatchRadius = 0.625;
        /// <summary>Seconds that a hatch takes to swing.</summary>
        public const double HatchTakes = 1.6;
        private static readonly double Hole = AirRoom.Holes(2, Valve);

        /// <summary>1.25 m around and 2.1 m high.</summary>
        public readonly AirRoom Air = new AirRoom(10);
        /// <summary>How far each hatch is open, from 0 for shut to 1.</summary>
        public double Upper { get; private set; }
        public double Lower { get; private set; }

        /// <summary>Whether the air is on its way out, or gone. Otherwise it's in, or on its way.</summary>
        public bool Empties;
        /// <summary>Someone is close enough to a hatch to open it.</summary>
        public bool NearUpper, NearLower;
        /// <summary>Nobody is in the way of the lower hatch's swing.</summary>
        public bool LowerClear = true;

        /// <summary>Air is going through the valves: out for below 0, in for above, and 0 while they're shut.</summary>
        public int Flows { get; private set; }

        /// <summary>The lower hatch is about to swing, or already does.</summary>
        public bool LowerMoves => LowerOpens ? Lower < 1 : Lower > 0;
        private bool LowerOpens => Empties && NearLower && AirRoom.CanOpen(Air.Pressure, 0, HatchRadius);
        private bool UpperOpens => !Empties && NearUpper && AirRoom.CanOpen(Air.Pressure, AirRoom.Full, HatchRadius);

        /// <summary>Everyone is in the cabin, so the air comes back.</summary>
        public void LeaveAlone()
        {
            Empties = NearUpper = NearLower = false;
            LowerClear = true;
        }

        public void Step(double seconds)
        {
            double swing = seconds / HatchTakes;
            Upper = Math.Clamp(Upper + (UpperOpens ? swing : -swing), 0, 1);
            if (LowerClear) Lower = Math.Clamp(Lower + (LowerOpens ? swing : -swing), 0, 1);
            bool sealed_ = Upper == 0 && Lower == 0;
            double beyond = Empties ? 0 : AirRoom.Full;
            Flows = !sealed_ || Math.Abs(Air.Pressure - beyond) < 1 ? 0 : Empties ? -1 : 1;
            if (Flows != 0) Air.Through(Hole, beyond, seconds);
        }
    }
}
