using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The last few kilometers of a ship that falls belly first: it lines up, swings upright on its wings and all its engines, and comes
    /// down on the few meant for landing, onto its legs or between a tower's arms. The autopilot and the assist share it.
    /// </summary>
    internal sealed class ShipLanding
    {
        /// <summary>In meters: it starts lining up from this high, it should be over the spot this high, and from this high it stops swinging its nose about.</summary>
        public const double LinesUpBelow = 3_000, OverSpotAt = 2_300;
        private const double SteadyBelow = 1_400;
        /// <summary>How hard it lines up, per second.</summary>
        private const double LineUpRate = 0.13;
        /// <summary>Seconds it takes to swing upright, and meters to spare.</summary>
        private const double FlipTime = 3, ToSpare = 30;
        /// <summary>Its engines push it toward its nose while it swings upright, so it starts short of the spot by this many meters over its kilograms.</summary>
        private const double FlipCarries = 8.8e6;
        /// <summary>At full power it would be thrown further along the ground than it can make up for.</summary>
        private const double FlipThrottle = 0.6;
        /// <summary>Nearly upright, it starts to steer.</summary>
        private const double Upright = 25 * Constants.Degree;
        private const double MostLean = 25 * Constants.Degree;

        /// <summary>Slower than this both ways, it goes over to the few engines, in m/s.</summary>
        private const double Slides = 4;
        /// <summary>How far off the spot is fine at the bottom and for every meter above it, and how fast it sinks while it's further off, in m/s.</summary>
        private const double ReachedByArms = 1, ReachedOnPad = 5, ReachesPerMeter = 0.15, Hovers = 0.3;
        /// <summary>While it hovers it slides over as fast as it would from this high, in meters.</summary>
        private const double SlidesAs = 25;

        /// <summary>How fast the stick moves it along the ground, times the seconds it takes to turn.</summary>
        private const double DriftSpeed = 15;

        public enum Step { LineUp, Flip, Land }

        private readonly GroundSite _spot;

        public ShipLanding(GroundSite spot) { _spot = spot; }

        public Step Now { get; private set; } = Step.LineUp;

        /// <summary>The way its nose points before it swings upright. For a tower that's toward it, so that its pins end up across the arms.</summary>
        private static Vec3d Faces(BuiltFlight ship, BellyFall belly) => ship.ForTower ? CelestialBody.North(ship.State.Position) : belly.Heading;

        /// <summary>From over where it is to over the spot.</summary>
        private Vec3d ToSpot(Flight ship) => Falling.ToPad(ship, _spot);

        /// <summary>How high it has to start swinging upright, in meters above where it's going to stand or hang.</summary>
        public static double FlipHeight(BuiltFlight ship)
        {
            double down = -Vec3d.Dot(ship.SurfaceVelocity, CelestialBody.Up(ship.State.Position));
            return down * FlipTime + Falling.BurnHeight(ship, false) + ToSpare;
        }

        /// <summary>Glides belly first to where it can swing upright from.</summary>
        public void LineUp(BuiltFlight ship, BellyFall belly)
        {
            Vec3d faces = Faces(ship, belly);
            if (ship.HeightLeft < SteadyBelow) belly.Face(faces);
            Vec3d drift = ship.SurfaceVelocity.Without(CelestialBody.Up(ship.State.Position));
            Vec3d push = (ToSpot(ship) - faces * (FlipCarries / ship.Mass.Mass)) * (LineUpRate * LineUpRate) - drift * (2 * LineUpRate);
            Lean(ship, belly, push);
        }

        /// <summary>Leans so the air pushes it with an acceleration along the ground.</summary>
        private static void Lean(BuiltFlight ship, BellyFall belly, Vec3d push)
        {
            double brakes = Math.Max(ship.Read().AirAcceleration.Length, 1);
            Vec3d left = Vec3d.Cross(CelestialBody.Up(ship.State.Position), belly.Heading);
            belly.Lean(ship, Vec3d.Dot(push, belly.Heading) / brakes, Vec3d.Dot(push, left) / brakes, ship.HeightLeft < SteadyBelow);
        }

        /// <summary>Swings upright on its engines and lands. Call it every step from the moment it's low enough.</summary>
        /// <param name="stick">Which way along the ground the player pushes it, up to 1 long. Null flies to the spot by itself.</param>
        public void Fly(BuiltFlight ship, Vec3d? stick = null)
        {
            FlightState s = ship.State;
            Vec3d up = CelestialBody.Up(s.Position);
            double off = Vec3d.Angle(ship.Nose, up);
            if (Now == Step.LineUp)
            {
                Now = Step.Flip;
                s.LandingEngines = false;
                s.TurnsFast = true;
            }
            if (ship.ForTower) s.SideTarget = CelestialBody.East(s.Position);
            if (Now == Step.Flip)
            {
                s.NoseTarget = up;
                s.Throttle = FlipThrottle;
                ship.Ignite();
                if (off > Upright) return;
                Now = Step.Land;
                s.BellyFirst = false;
                s.WingsIn = true;
                ship.UnfoldLegs();
            }
            ship.Ignite();
            Land(ship, stick);
        }

        private void Land(BuiltFlight ship, Vec3d? stick)
        {
            double turn = Falling.TurnTime(ship), foot = Math.Max(ship.HeightLeft, 0);
            Vec3d drift = Falling.DriftSoon(ship), toSpot = ToSpot(ship), across;
            // It hovers until it can reach the spot on the way down. The arms take less than a landing pad does.
            bool hovers = stick == null && toSpot.Length > (ship.ForTower ? ReachedByArms : ReachedOnPad) + foot * ReachesPerMeter;
            if (stick is Vec3d way) across = (way * Math.Min(DriftSpeed / turn, foot * 0.2 / turn) - drift) * (0.7 / (turn * turn));
            else
            {
                double seconds = Math.Max(Falling.SecondsLeft(ship) * 0.6, 4 * turn);
                across = foot < 60 ? Falling.Settle(toSpot, drift, hovers ? Math.Max(foot, SlidesAs) : foot, turn, false) : toSpot * (6 / (seconds * seconds)) - drift * (4 / seconds);
            }
            Falling.Accelerate(ship, across, MostLean);
            // The few engines can't also stop a slide.
            double down = -Vec3d.Dot(ship.SurfaceVelocity, CelestialBody.Up(ship.State.Position));
            bool steady = drift.Length < Slides && down < Slides;
            if (steady) ship.State.TurnsFast = false;
            Falling.Brake(ship, steady, hovers ? Hovers : 2);
        }
    }
}
