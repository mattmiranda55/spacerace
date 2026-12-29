using System;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A way up for the crew: a lift, and a walkway to the rocket's door that swings away before launch. The small rocket's has a tower of its own,
    /// from art/crew-tower. The large ship's is on the heavy pad's red tower, from art/tower/walkway.py. Both files have the same numbers as this.
    /// Places on it are meters from the rocket's middle toward the tower, up from the pad, and to the left of someone who looks from the rocket.
    /// </summary>
    public sealed class CrewTower
    {
        /// <summary>How high the capsule's floor is under the small tower's walkway.</summary>
        public const double StepDown = 0.3;
        /// <summary>Half the lift's width inside, and how far the front of its shaft is from its middle.</summary>
        public const double HalfCab = 0.96, ToFront = 1.13;
        /// <summary>Seconds the hood takes to fold back from the rocket.</summary>
        public const double Folds = 2.5;

        /// <summary>Which way it stands from the rocket, from east toward north.</summary>
        public readonly double Turn;
        /// <summary>How high the walkway's floor and the lift's lowest stop are above the ground.</summary>
        public readonly double Floor, LowStop;
        /// <summary>Seconds the arm takes to swing out of the way, and how far it goes, in degrees.</summary>
        public readonly double Swings, SwingsBy;
        /// <summary>The middle of the lift.</summary>
        public readonly double LiftAlong, LiftAside;
        /// <summary>Its doors are toward the rocket, or else to the right of someone who looks from there.</summary>
        public readonly bool FacesRocket;
        /// <summary>Which way the rocket's door is, in degrees from the tower against the clock, seen from above.</summary>
        public readonly double DoorTurn;
        /// <summary>The middle of its rocket's pad on the ground, seen from the first pad.</summary>
        public Vec3d Middle;

        public readonly Lift Lift;
        /// <summary>Seconds into moving away: 0 with the hood against the rocket.</summary>
        private double _moved;

        private CrewTower(double turn, double floor, double lowStop, double swings, double swingsBy, double along, double aside, bool facesRocket, double doorTurn)
        {
            Turn = turn; Floor = floor; LowStop = lowStop; Swings = swings; SwingsBy = swingsBy; LiftAlong = along; LiftAside = aside; FacesRocket = facesRocket; DoorTurn = doorTurn;
            Lift = new Lift(floor - lowStop);
        }

        public static CrewTower Small() => new CrewTower(115 * Constants.Degree, 59.6, 0, 11, 100, 20.05, 0, true, 0);
        /// <summary>Its walkway is longer, so it takes more time.</summary>
        public static CrewTower Heavy() => new CrewTower(90 * Constants.Degree, 95.3, 3.8, 19, 120, 22.6, -0.38, false, -114.375);

        /// <summary>A countdown that starts with the arm and ends with it well out of the way.</summary>
        public double CountFrom => Folds + Swings + 1.5;

        /// <summary>How far the hood is folded back, from 0 to 1.</summary>
        public double Folded => Ease(_moved / Folds);
        /// <summary>How far the arm has swung away, from 0 to 1.</summary>
        public double Away => Ease((_moved - Folds) / Swings);
        /// <summary>Someone can walk from the arm into the rocket.</summary>
        public bool Docked => _moved == 0;

        private static double Ease(double part)
        {
            part = Math.Clamp(part, 0, 1);
            return part * part * part * (10 + part * (6 * part - 15));
        }

        public void Put(bool away) => _moved = away ? Folds + Swings : 0;

        /// <summary>Moves the arm a little more, away from the rocket or back to it.</summary>
        public void MoveArm(double seconds, bool away) => _moved = Math.Clamp(_moved + (away ? seconds : -seconds), 0, Folds + Swings);

        /// <summary>A place on the tower, seen from the first pad: X east, Y up and Z north.</summary>
        public Vec3d OnSite(double along, double up, double aside) =>
            Middle + new Vec3d(along * Math.Cos(Turn) - aside * Math.Sin(Turn), up, along * Math.Sin(Turn) + aside * Math.Cos(Turn));

        /// <summary>And back again.</summary>
        public (double along, double up, double aside) Seen(Vec3d site)
        {
            site -= Middle;
            return (site.X * Math.Cos(Turn) + site.Z * Math.Sin(Turn), site.Y, site.Z * Math.Cos(Turn) - site.X * Math.Sin(Turn));
        }

        /// <summary>Which way to look for someone who looks from the rocket to the tower, in radians from north toward east.</summary>
        public double Outward => Math.PI / 2 - Turn;
        /// <summary>And for someone who walks into the lift.</summary>
        public double IntoLift => FacesRocket ? Outward : Outward - Math.PI / 2;

        /// <summary>Seen from the lift's middle: in from its doors, up from its lowest stop, and across them.</summary>
        private (double inward, double up, double across) FromLift(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            return FacesRocket ? (along - LiftAlong, up - LowStop, aside - LiftAside) : (aside - LiftAside, up - LowStop, along - LiftAlong);
        }

        /// <summary>A place seen from the lift's middle, on the site.</summary>
        public Vec3d AtLift(double inward, double up, double across) =>
            FacesRocket ? OnSite(LiftAlong + inward, LowStop + up, LiftAside + across) : OnSite(LiftAlong + across, LowStop + up, LiftAside + inward);

        /// <summary>Whether someone stands in the lift, clear of its doors.</summary>
        public bool InCab(Vec3d feet)
        {
            var (inward, up, across) = FromLift(feet);
            return Math.Abs(up - Lift.Height) < 0.7 && inward > -HalfCab + 0.05 && inward < HalfCab && Math.Abs(across) < HalfCab;
        }

        /// <summary>Whether someone is between the lift's doors.</summary>
        public bool InTheDoors(Vec3d feet)
        {
            var (inward, up, across) = FromLift(feet);
            return Math.Abs(up - Lift.Height) < 0.7 && inward > -ToFront - 0.35 && inward <= -HalfCab + 0.05 && Math.Abs(across) < 0.9;
        }

        /// <summary>Whether someone stands in front of the lift's doors, and at which end. Null if they don't.</summary>
        public bool? AtDoors(Vec3d feet)
        {
            var (inward, up, across) = FromLift(feet);
            if (inward < -ToFront - 2 || inward > -ToFront + 0.2 || Math.Abs(across) > 1.5) return null;
            return Math.Abs(up) < 0.8 ? false : Math.Abs(up - Lift.Rise) < 0.8 ? true : (bool?)null;
        }

        /// <summary>The part with the large ship's cabin, how high its floor is in it, and how far off the walkway's hood still closes, in meters.</summary>
        public const string CrewDeck = "crew_deck_96";
        private const double DeckFloor = 0.5, HoodGives = 0.15;

        /// <summary>Whether a rocket has a crew section on it with its door right at the end of this walkway.</summary>
        public bool Reaches(BuiltRocket rocket) => !FacesRocket && ReferenceEquals(LaunchPad.For(rocket), LaunchPad.Raised) && rocket.Parts.Any(part => part.Spec.Id == CrewDeck
            && (part.Pose.At + Vec3d.UnitY * (LaunchPad.Raised.Site.Height + DeckFloor - Floor)).Length < HoodGives && part.Pose.Turn.Rotate(Vec3d.UnitX).X > 0.999);

        /// <summary>The capsule's hatch is this far from the middle of its rocket, and someone this close can climb in.</summary>
        private const double Hatch = 1.95, HatchReach = 1.5;

        /// <summary>Whether someone stands at the small capsule's open hatch. People walk into the large ship by themselves.</summary>
        public bool AtHatch(Vec3d feet)
        {
            var (along, up, aside) = Seen(feet);
            return FacesRocket && Docked && Math.Abs(up - Floor) < 0.8 && along < Hatch + HatchReach && Math.Abs(aside) < 0.9;
        }
    }
}
