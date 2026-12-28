using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The tower the crew goes up at the first pad: a lift, and an arm with a walkway to the capsule's hatch that swings away before launch.
    /// art/crew-tower/build.py has the same numbers. Places on it are meters from the rocket's middle toward the tower, up from the pad, and to the left of someone who looks from the rocket.
    /// </summary>
    public sealed class CrewTower
    {
        /// <summary>Which way it stands from the rocket, from east toward north.</summary>
        public const double Turn = 115 * Constants.Degree;
        /// <summary>How high the walkway's floor is above the pad, and the capsule's floor under that.</summary>
        public const double Floor = 59.6, StepDown = 0.3;
        /// <summary>The middle of the lift, half its width inside, and how far the front of its shaft is from the rocket.</summary>
        public const double LiftAt = 20.05, HalfCab = 0.96, Front = 18.92;
        /// <summary>Seconds the hood takes to fold back from the capsule, and the arm to swing out of the way after that.</summary>
        public const double Folds = 2.5, Swings = 11;
        /// <summary>A countdown that starts with the arm and ends with it well out of the way.</summary>
        public const double CountFrom = Folds + Swings + 1.5;

        /// <summary>The hatch is this far from the middle of the rocket.</summary>
        private const double Hatch = 1.95, HatchReach = 1.5;

        public readonly Lift Lift = new Lift(Floor);
        /// <summary>Seconds into moving away: 0 with the hood against the capsule.</summary>
        private double _moved;

        /// <summary>How far the hood is folded back, from 0 to 1.</summary>
        public double Folded => Ease(_moved / Folds);
        /// <summary>How far the arm has swung away, from 0 to 1.</summary>
        public double Away => Ease((_moved - Folds) / Swings);
        /// <summary>Someone can walk from the arm into the capsule.</summary>
        public bool Docked => _moved == 0;

        private static double Ease(double part)
        {
            part = Math.Clamp(part, 0, 1);
            return part * part * part * (10 + part * (6 * part - 15));
        }

        public void Put(bool away) => _moved = away ? Folds + Swings : 0;

        /// <summary>Moves the arm a little more, away from the rocket or back to it.</summary>
        public void MoveArm(double seconds, bool away) => _moved = Math.Clamp(_moved + (away ? seconds : -seconds), 0, Folds + Swings);

        /// <summary>A place on the tower, seen from the pad: X east, Y up and Z north.</summary>
        public static Vec3d OnSite(double along, double up, double aside) =>
            new Vec3d(along * Math.Cos(Turn) - aside * Math.Sin(Turn), up, along * Math.Sin(Turn) + aside * Math.Cos(Turn));

        /// <summary>And back again.</summary>
        public static (double along, double up, double aside) Seen(Vec3d site) =>
            (site.X * Math.Cos(Turn) + site.Z * Math.Sin(Turn), site.Y, site.Z * Math.Cos(Turn) - site.X * Math.Sin(Turn));

        /// <summary>Which way to look for someone who looks from the rocket to the tower, in radians from north toward east.</summary>
        public static double Outward => Math.PI / 2 - Turn;

        /// <summary>Whether someone stands in the lift, clear of its doors.</summary>
        public bool InCab(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            return Math.Abs(up - Lift.Height) < 0.7 && along > LiftAt - HalfCab + 0.05 && along < LiftAt + HalfCab && Math.Abs(aside) < HalfCab;
        }

        /// <summary>Whether someone is between the lift's doors.</summary>
        public bool InTheDoors(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            return Math.Abs(up - Lift.Height) < 0.7 && along > Front - 0.35 && along <= LiftAt - HalfCab + 0.05 && Math.Abs(aside) < 0.9;
        }

        /// <summary>Whether someone stands in front of the lift's doors, and at which end. Null if they don't.</summary>
        public static bool? AtDoors(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            if (along < Front - 2 || along > Front + 0.2 || Math.Abs(aside) > 1.5) return null;
            return Math.Abs(up) < 0.8 ? false : Math.Abs(up - Floor) < 0.8 ? true : (bool?)null;
        }

        /// <summary>Whether someone stands at the capsule's open hatch.</summary>
        public bool AtHatch(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            return Docked && Math.Abs(up - Floor) < 0.8 && along < Hatch + HatchReach && Math.Abs(aside) < 0.9;
        }
    }
}
