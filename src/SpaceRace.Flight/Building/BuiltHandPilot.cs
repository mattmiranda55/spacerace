namespace SpaceRace.Flight
{
    /// <summary>Flies a rocket from the VAB by hand. The stick swings the nose, which stays where it's put, if there's anything aboard to steer it.</summary>
    public sealed class BuiltHandPilot : HandControls
    {
        public override void Fly(Flight flight)
        {
            if (flight.State.Phase == FlightPhase.Crashed) return;
            if (((BuiltFlight)flight).Guided) SwingNose(flight);
            else flight.State.NoseTarget = Vec3d.Zero;
            MoveThrottle(flight);
        }
    }
}
