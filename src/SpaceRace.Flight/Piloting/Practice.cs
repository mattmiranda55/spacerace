namespace SpaceRace.Flight
{
    /// <summary>Flights that start partway, to practice one thing. They're flown up to there, so the start is always a real one.</summary>
    public static class Practice
    {
        /// <summary>A stock launcher's first stage at the moment it's let go. Start again from a copy of its state.</summary>
        public static Flight BoosterReturn(Catalog catalog, string design = RocketPlan.Stock)
        {
            var launch = new Flight(catalog.Build(design), CelestialBody.Earth, GroundSite.Homebase);
            var pilot = new OrbitPilot(100_000, Mission.ReserveToLand);
            while (launch.Dropped == null && launch.State.Phase != FlightPhase.Crashed) launch.Step(pilot);
            return launch.Dropped ?? throw new System.InvalidOperationException("The launch never let its first stage go.");
        }
    }
}
