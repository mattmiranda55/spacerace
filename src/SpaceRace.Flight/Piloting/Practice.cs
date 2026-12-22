namespace SpaceRace.Flight
{
    /// <summary>Flights that start partway, to practice one thing. They're flown up to there, so the start is always a real one.</summary>
    public static class Practice
    {
        /// <summary>A satellite launcher's first stage at the moment it's let go. Start again from a copy of its state.</summary>
        public static Flight BoosterReturn(Catalog catalog)
        {
            var launch = new Flight(catalog.Build("OR-1"), CelestialBody.Earth, GroundSite.Homebase);
            var pilot = new OrbitPilot(100_000, 0.15);
            while (launch.Dropped == null && launch.State.Phase != FlightPhase.Crashed) launch.Step(pilot);
            return launch.Dropped ?? throw new System.InvalidOperationException("The launch never let its first stage go.");
        }
    }
}
