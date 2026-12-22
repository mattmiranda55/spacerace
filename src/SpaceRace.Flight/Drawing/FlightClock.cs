namespace SpaceRace.Flight
{
    /// <summary>
    /// Turns uneven frames into even flight steps, and gives a smooth pose to draw in between. What's drawn is
    /// up to one step (0.02 s) behind the flight.
    /// </summary>
    public sealed class FlightClock
    {
        public readonly Flight Flight;
        private readonly IPilot? _pilot;
        private Placement _before, _after;
        private double _left;

        public FlightClock(Flight flight, IPilot? pilot = null)
        {
            Flight = flight;
            _pilot = pilot;
            _before = _after = Now = Placement.Of(flight);
        }

        public Placement Now { get; private set; }

        public void Advance(double seconds)
        {
            _left += seconds;
            while (_left >= Flight.StepLength)
            {
                _left -= Flight.StepLength;
                _before = _after;
                Flight.Step(_pilot);
                _after = Placement.Of(Flight);
            }
            Now = Placement.Blend(_before, _after, _left / Flight.StepLength);
        }
    }
}
