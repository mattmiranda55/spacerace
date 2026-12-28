namespace SpaceRace.Flight
{
    public enum FlightEventKind
    {
        Ignition, Liftoff, EngineCutoff, OutOfPropellant, StageSeparation, FairingDropped,
        GridFinsOut, LegsUnfolding, DroguesOut, MainsOut,
        ReachedSpace, EnteredAir, Landed, Crashed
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
