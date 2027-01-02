using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// What someone in a spacesuit stands on to ride a robot arm, with their boots in its straps. It hangs on the hull next to an airlock's way out until somebody carries it to the arm's hand.
    /// Its place is the foot of the post underneath, with Y pointing out of that, away from whoever stands on it. Z is the way their toes point.
    /// </summary>
    public sealed class FootPlate
    {
        /// <summary>How far above the foot of its post their soles are, in meters.</summary>
        public const double Thick = 0.046;
        /// <summary>What it weighs, in kg.</summary>
        public const double Mass = 25;
        /// <summary>How long it takes to carry it over, in seconds, and how far that goes round the hull, in meters.</summary>
        private const double Takes = 4, Round = 0.4;

        /// <summary>Where it hangs, in the station's axes.</summary>
        public readonly Pose Stowed;
        /// <summary>The airlock that it hangs next to.</summary>
        public readonly StationPart By;
        /// <summary>The arm that has it, or that it's on the way to or from. Null while it hangs on the hull.</summary>
        public RobotArm? On { get; internal set; }
        /// <summary>It's going to the arm's hand, and not back.</summary>
        internal bool Goes;
        private double _there, _before;

        internal FootPlate(StationPart by, double[] place)
        {
            By = by;
            Stowed = by.Pose * ModuleSpec.Place(place, 1);
        }

        /// <summary>It's on its way from one to the other.</summary>
        public bool Moves => On != null && (Goes ? _there < 1 : _there > 0);
        /// <summary>It's on the hand, and stays there.</summary>
        public bool Held => On != null && Goes && _there == 1;
        /// <summary>The way off the hull.</summary>
        public Vec3d Out => Stowed.Turn.Rotate(-Vec3d.UnitY);

        /// <summary>Where it is, in the station's axes.</summary>
        /// <param name="part">How far from the last step but one to the last. 1 is now.</param>
        public Pose At(double part)
        {
            double there = _before + (_there - _before) * part;
            if (On == null || there <= 0) return Stowed;
            Pose hand = ArmJoints.Swapped(On.Foot, On.At(part)).foot;
            if (there >= 1) return hand;
            double eased = there * there * (3 - 2 * there);
            Quatd turn = (hand.Turn * Stowed.Turn.Inverse).Normalized;
            var axis = new Vec3d(turn.X, turn.Y, turn.Z) * (turn.W < 0 ? -1 : 1);
            double angle = 2 * Math.Atan2(axis.Length, Math.Abs(turn.W));
            return new Pose(Stowed.At + (hand.At - Stowed.At) * eased + Out * (Round * Math.Sin(Math.PI * eased)),
                axis.Length < 1e-9 ? Stowed.Turn : (Quatd.FromAxisAngle(axis.Normalized, angle * eased) * Stowed.Turn).Normalized);
        }

        internal void Step(double dt)
        {
            _before = _there;
            if (On == null) return;
            _there = Goes ? Math.Min(_there + dt / Takes, 1) : Math.Max(_there - dt / Takes, 0);
            if (!Goes && _there == 0 && _before == 0) On.Gives();
        }
    }
}
