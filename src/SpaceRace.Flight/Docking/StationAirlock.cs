using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A room of a station with a hatch to space in its floor. The whole room lets its air out. The hatch opens by itself for someone close, once there's nothing left to hold it shut,
    /// and the ways into the other rooms stay shut until the air is back.
    /// </summary>
    public sealed class StationAirlock
    {
        /// <summary>The valves are two holes this wide, in meters.</summary>
        private const double Valve = 0.16;
        /// <summary>Seconds that the hatch takes to slide.</summary>
        public const double HatchTakes = 2.5;
        /// <summary>How big around the ways into the other rooms are, in meters.</summary>
        private const double DoorRadius = 0.53;
        private static readonly double Hole = AirRoom.Holes(2, Valve);

        private readonly WayOutSpec _spec;
        public readonly AirRoom Air;
        /// <summary>The jet packs that hang in it.</summary>
        public readonly JetPack[] Packs = { JetPack.Big(), JetPack.Big() };
        /// <summary>How far the hatch is open, from 0 for shut to 1.</summary>
        public double Open { get; private set; }

        /// <summary>Whether the air is on its way out, or gone. Otherwise it's in, or on its way.</summary>
        public bool Empties;
        /// <summary>Someone is close enough to the hatch to open it.</summary>
        public bool Near;
        /// <summary>Nobody is in the way of it.</summary>
        public bool Clear = true;

        /// <summary>Air is going through the valves: out for below 0, in for above, and 0 while they're shut.</summary>
        public int Flows { get; private set; }

        internal StationAirlock(WayOutSpec spec) => (_spec, Air) = (spec, new AirRoom(spec.Volume));

        /// <summary>The same air as next door, so the ways there can open.</summary>
        internal bool LetsIn => !Empties && Open == 0 && AirRoom.CanOpen(Air.Pressure, AirRoom.Full, DoorRadius);
        /// <summary>There's enough air to take a suit off.</summary>
        public bool Breathes => !Empties && Air.Pressure > AirRoom.Breathable;

        /// <param name="shut">The ways into the other rooms are.</param>
        internal void Step(double dt, bool shut)
        {
            bool opens = Empties && Near && AirRoom.CanOpen(Air.Pressure, 0, _spec.Radius);
            if (opens || Clear) Open = Math.Clamp(Open + (opens ? dt : -dt) / HatchTakes, 0, 1);
            double beyond = Empties ? 0 : AirRoom.Full;
            Flows = !shut || Open > 0 || Math.Abs(Air.Pressure - beyond) < 1 ? 0 : Empties ? -1 : 1;
            if (Flows != 0) Air.Through(Hole, beyond, dt);
        }
    }
}
