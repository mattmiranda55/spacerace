namespace SpaceRace.Flight
{
    /// <summary>The launch pad's flame trench and the two stacks that pour water on it. art/outer-banks/scene.py has the same numbers.</summary>
    public static class LaunchPad
    {
        /// <summary>The way the trench opens, turned from east toward north.</summary>
        public const double TrenchTurn = 150 * Constants.Degree;
        /// <summary>Meters from the middle of the pad to the trench's mouth, and how deep the ground is there.</summary>
        public const double Mouth = 19, Depth = 3;
        /// <summary>From here to the mouth the trench has no roof, in meters from the middle.</summary>
        public const double Open = 9;
        /// <summary>Engines this close to the middle blow into the trench instead of over the ground.</summary>
        public const double Hole = 3;

        /// <summary>One stack stands this way from the middle, turned from east toward north, and the other across from it.</summary>
        public const double StackTurn = 0;
        /// <summary>Where the water leaves a stack: meters from the middle, meters up, and how wide.</summary>
        public const double Lip = 8.2, LipHeight = 5.6, LipWidth = 2.5;
        /// <summary>Where the middle of it lands, in meters from the middle of the pad.</summary>
        public const double Splash = 2.1;
    }
}
