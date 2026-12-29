namespace SpaceRace.Flight
{
    public enum FlightEventKind
    {
        Ignition, Liftoff, EngineCutoff, OutOfPropellant, StageSeparation, FairingDropped,
        GridFinsOut, LegsUnfolding, DroguesOut, MainsOut,
        ReachedSpace, EnteredAir, Landed,
        /// <summary>It's lost. One that comes down slowly still has to fall over before it blows up.</summary>
        Crashed,
        Exploded,
        /// <summary>What's left of one that broke up in the air has come down.</summary>
        WreckDown
    }

    /// <summary>Something that happened. Sounds, effects, radio calls and contracts all listen to these.</summary>
    public readonly struct FlightEvent
    {
        public readonly double Time;
        public readonly FlightEventKind Kind;
        public readonly string Detail;

        public FlightEvent(double time, FlightEventKind kind, string detail = "")
        {
            Time = time; Kind = kind; Detail = detail;
        }
    }
}
