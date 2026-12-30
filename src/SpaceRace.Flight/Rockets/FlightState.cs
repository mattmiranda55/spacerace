namespace SpaceRace.Flight
{
    public enum FlightPhase { Grounded, Flying, Crashed }

    /// <summary>What a lost rocket is still doing.</summary>
    public enum Ruin { None, Topples, Falls }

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
        /// <summary>Kilograms left in each stage. For a rocket from the VAB, in the tanks of each section and then in each solid booster.</summary>
        public double[] Propellant = System.Array.Empty<double>();
        public bool Fairing;
        /// <summary>For every engine that can be shut down.</summary>
        public bool EngineOn;
        /// <summary>Burns only the engines meant for landing.</summary>
        public bool LandingEngines;
        public bool GridFinsOut;
        /// <summary>It's falling with its belly to the wind. Then the nose and side targets both count exactly, and the wings fold to hold it there.</summary>
        public bool BellyFirst;
        /// <summary>When folding legs are all the way down. Infinite until they're told to unfold.</summary>
        public double LegsDownAt = double.PositiveInfinity;
        /// <summary>When the small parachutes were let out, and the big ones. Infinite until then.</summary>
        public double DroguesOutAt = double.PositiveInfinity, MainsOutAt = double.PositiveInfinity;
        /// <summary>It swings its nose round as fast as it can, instead of gently.</summary>
        public bool TurnsFast;
        /// <summary>Its wings stay folded in while it stands on its engines. Spread out, they catch as much air as its engines push.</summary>
        public bool WingsIn;
        /// <summary>When it came down in the sea, and how fast. Infinite unless it's floating there.</summary>
        public double AfloatSince = double.PositiveInfinity;
        internal double FellIn;
        /// <summary>When the nose that stays on the booster last opened. Infinite until then.</summary>
        public double JawsOpenedAt = double.PositiveInfinity;
        /// <summary>What the pilot asks for, 0 to 1. The engine can't go below its own minimum.</summary>
        public double Throttle = 1;
        /// <summary>Where the pilot wants the nose, in world axes. Zero leaves the rocket alone.</summary>
        public Vec3d NoseTarget;
        /// <summary>Where the pilot wants the rocket's own x to point, or its other end, in world axes. Zero lets it face any way.</summary>
        public Vec3d SideTarget;
        /// <summary>The side target counts exactly, instead of either end of the rocket's x.</summary>
        public bool SideCounts;
        /// <summary>How hard the pilot wants its jets to push, along its own axes. 1 is all they can. A pilot asks again every step.</summary>
        public Vec3d JetsAsked;
        /// <summary>Where it stands while grounded, turning with the planet.</summary>
        public GroundSite Spot;
        /// <summary>How far it's turned round from facing east while it stands there, in radians.</summary>
        public double Heading;
        /// <summary>How far it leans while it hangs from a tower's arms: a turn, with south along z and up along y.</summary>
        internal Vec3d Lean;
        /// <summary>What it's still doing after it was lost.</summary>
        public Ruin Ruin;
        /// <summary>How fast it's falling over, in radians a second.</summary>
        internal double TopplesAt;
        /// <summary>The hole it made in the ground, and what's still in the pieces of something that broke up in the air, in kilograms.</summary>
        public Crater? Crater;
        public double FuelInPieces;
        /// <summary>Made from how it was lost. The way its pieces fly and its fire looks comes from this.</summary>
        public ulong LostMark;
        /// <summary>There's nothing left of it but pieces.</summary>
        public bool Exploded;
        /// <summary>The heat its front has taken since it left the ground, in J/m^2, and the same pointing to where the wind came from, in its own axes. One that tumbled took it on every side.</summary>
        public double Heated;
        public Vec3d HeatedFrom;
        /// <summary>How far the heat has eaten through it where there's no shield. It comes apart at 1.</summary>
        public double BurntThrough;
        /// <summary>Set by how it hit the air, the moment it starts to burn. Everything about the pattern of its burns comes from this. 0 before that.</summary>
        public ulong BurnMark;
        /// <summary>How far each weak spot of its heat shield has worn away. A piece flies off at 1.</summary>
        public double[] Worn = new double[HeatShield.Weak];
        /// <summary>A tower caught it.</summary>
        public bool Caught;

        /// <summary>When a hot staging ring or a nose that opens like jaws lets go, once it's been set off. Infinite the rest of the time.</summary>
        public double LetsGoAt = double.PositiveInfinity;
        /// <summary>When the engine of a stage that has just left the booster lights. Infinite the rest of the time.</summary>
        public double LightsAt = double.PositiveInfinity;
        /// <summary>A push that takes more than one step: newton seconds each step, where, and until when. In the rocket's own axes.</summary>
        internal Vec3d Shove, ShoveAt;
        internal double ShoveUntil = double.NegativeInfinity;

        // Only rockets from the VAB use the rest.
        /// <summary>The next of the player's stages to go.</summary>
        public int NextStage;
        /// <summary>Which sections are still on it.</summary>
        public bool[] Attached = System.Array.Empty<bool>();
        /// <summary>For each part: a fairing that's still closed, and an engine that's been told to light.</summary>
        public bool[] Shells = System.Array.Empty<bool>(), Asked = System.Array.Empty<bool>();
        /// <summary>For each part: how far a wing is folded back, in radians.</summary>
        public double[] Folds = System.Array.Empty<double>();
        /// <summary>For each thing in <see cref="CargoHold.Load"/>: it has left the cargo bay.</summary>
        public bool[] Unloaded = System.Array.Empty<bool>();

        public FlightState Copy()
        {
            var copy = (FlightState)MemberwiseClone();
            copy.Propellant = (double[])Propellant.Clone();
            copy.Attached = (bool[])Attached.Clone();
            copy.Shells = (bool[])Shells.Clone();
            copy.Asked = (bool[])Asked.Clone();
            copy.Folds = (double[])Folds.Clone();
            copy.Unloaded = (bool[])Unloaded.Clone();
            copy.Worn = (double[])Worn.Clone();
            return copy;
        }
    }
}
