namespace SpaceRace.Flight
{
    public enum FlightPhase { Grounded, Flying, Crashed }

    /// <summary>
    /// Everything that changes in flight, and nothing else. Copy it to save a flight, and put the copy back
    /// to carry on from there exactly.
    /// </summary>
    public sealed class FlightState
    {
        public double Time;
        public FlightPhase Phase = FlightPhase.Grounded;
        /// <summary>Center of mass, from the center of the planet, in a frame that doesn't turn.</summary>
        public Vec3d Position;
        public Vec3d Velocity;
        /// <summary>Turns body directions into world directions. The nose is body Y.</summary>
        public Quatd Attitude = Quatd.Identity;
        /// <summary>Radians per second about the body's own axes.</summary>
        public Vec3d TurnRate;
        /// <summary>Lowest stage still attached.</summary>
        public int Stage;
        /// <summary>Kilograms left in each stage.</summary>
        public double[] Propellant = System.Array.Empty<double>();
        public bool Fairing;
        public bool EngineOn;
        /// <summary>Burns only the engines meant for landing.</summary>
        public bool LandingEngines;
        public bool GridFinsOut;
        /// <summary>When folding legs are all the way down. Infinite until they're told to unfold.</summary>
        public double LegsDownAt = double.PositiveInfinity;
        /// <summary>What the pilot asks for, 0 to 1. The engine can't go below its own minimum.</summary>
        public double Throttle = 1;
        /// <summary>Where the pilot wants the nose, in world axes. Zero leaves the rocket alone.</summary>
        public Vec3d NoseTarget;
        /// <summary>Where it stands while grounded, turning with the planet.</summary>
        public GroundSite Spot;

        public FlightState Copy()
        {
            var copy = (FlightState)MemberwiseClone();
            copy.Propellant = (double[])Propellant.Clone();
            return copy;
        }
    }
}
