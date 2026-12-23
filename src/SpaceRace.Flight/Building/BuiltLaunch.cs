using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>A rocket from the VAB with everything it lets go of, all flying at once.</summary>
    public sealed class BuiltLaunch
    {
        public readonly BuiltFlight Rocket;
        public readonly BuiltHandPilot Hands = new BuiltHandPilot();
        public double Time { get; private set; }

        public IReadOnlyList<BuiltFlight> Pieces => Rocket.Pieces;

        public BuiltLaunch(BuiltRocket rocket, CelestialBody body, GroundSite site)
        {
            Rocket = new BuiltFlight(rocket, body, site);
        }

        public void Step()
        {
            Rocket.Step(Hands);
            // Pieces it let go of just now are still where they were before this step, so they need it too.
            foreach (BuiltFlight piece in Pieces) piece.Step();
            Time += Flight.StepLength;
        }
    }
}
