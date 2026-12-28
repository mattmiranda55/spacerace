namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a capsule by hand once it's free of its rocket. In space the stick swings its nose and the throttle works its engines. On its
    /// heat shield the stick points its lift instead, and with the assist it heads home whenever the stick is let go and opens its parachutes in time.
    /// </summary>
    public sealed class CapsuleHandPilot : HandControls
    {
        private readonly CapsulePilot _home;

        public CapsuleHandPilot(CapsulePilot home) { _home = home; }

        public bool Assist = true;

        public override void Fly(Flight flight)
        {
            if (flight.State.Phase != FlightPhase.Flying) return;
            if ((flight.State.BellyFirst || flight.UnderParachutes) && flight.HasShield)
            {
                LetGoOfNose();
                flight.CutOff();
                _home.FlyByHand(flight, Stick(flight), Assist);
                return;
            }
            SwingNose(flight);
            if (flight.Engine != null) MoveThrottle(flight);
        }
    }
}
