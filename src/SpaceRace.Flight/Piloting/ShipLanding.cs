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
        /// <summary>The same for a tower. It's carried a little past the spot, over the tower, and backs up from there.</summary>
        private const double FlipCarriesToTower = 6.8e6;
        /// <summary>At full power it would be thrown further along the ground than it can make up for.</summary>
        private const double FlipThrottle = 0.6;
        /// <summary>Nearly upright, it starts to steer.</summary>
        private const double Upright = 25 * Constants.Degree;
        private const double MostLean = 25 * Constants.Degree;

        /// <summary>Slower than this both ways, it goes over to the few engines, in m/s.</summary>
        private const double Slides = 4;
        /// <summary>How far off the spot is fine at the bottom and for every meter above it, and how fast it sinks while it's further off, in m/s.</summary>
        private const double ReachedOnPad = 5, ReachesPerMeter = 0.15, Hovers = 0.3;
        /// <summary>While it hovers it slides over as fast as it would from this high, in meters.</summary>
        private const double SlidesAs = 25;

        /// <summary>Its bottom stays this many meters over a tower's top until it's this close to the spot, in meters and m/s.</summary>
        private const double OverTop = 8, InLine = 4, InLineSpeed = 1.5;
        /// <summary>Then it sinks into the arms at most this fast, slowing down this hard, and has slowed by this high, in m/s, m/s² and meters.</summary>
        private const double SinksAt = 9, SlowsAt = 0.9, SlowFrom = 22;
        /// <summary>How hard it corrects how fast it sinks, per second, and the least it carries of its own weight, as a share.</summary>
        private const double SinkRate = 0.9, LeastWeight = 0.8;

        /// <summary>Seconds over which it learns how much harder it's pushed than it meant to be, and the most it makes up for, in m/s².</summary>
        private const double LearnsOver = 4, MostExtra = 3;

        /// <summary>How fast the stick moves it along the ground, times the seconds it takes to turn.</summary>
        private const double DriftSpeed = 15;

        public enum Step { LineUp, Flip, Land }

        private readonly GroundSite _spot;
        private double _ahead, _left;
        private bool _inLine;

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
            double stops = ship.ForTower ? CatchTower.ClearsTopAt(ship.Pins ?? 0) + OverTop - Falling.SlowForTower : 0;
            return down * FlipTime + Falling.BurnHeight(ship, false) + stops + ToSpare;
        }

        /// <summary>Glides belly first to where it can swing upright from.</summary>
        public void LineUp(BuiltFlight ship, BellyFall belly)
        {
            Vec3d faces = Faces(ship, belly);
            if (ship.HeightLeft < SteadyBelow) belly.Face(faces);
            Vec3d drift = ship.SurfaceVelocity.Without(CelestialBody.Up(ship.State.Position));
            Vec3d push = (ToSpot(ship) - faces * ((ship.ForTower ? FlipCarriesToTower : FlipCarries) / ship.Mass.Mass)) * (LineUpRate * LineUpRate) - drift * (2 * LineUpRate);
            Lean(ship, belly, push);
        }

        /// <summary>Leans so the air pushes it with an acceleration along the ground.</summary>
        private void Lean(BuiltFlight ship, BellyFall belly, Vec3d push)
        {
            Vec3d air = ship.Read().AirAcceleration;
            double brakes = Math.Max(air.Length, 1), part = Flight.StepLength / LearnsOver;
            Vec3d left = Vec3d.Cross(CelestialBody.Up(ship.State.Position), belly.Heading);
            // Its wings are never folded quite evenly, so the air always pushes it a bit more one way.
            double ahead = Vec3d.Dot(push, belly.Heading), side = Vec3d.Dot(push, left), most = BellyFall.MostPush * brakes;
            _ahead = Math.Clamp(_ahead + (Math.Clamp(ahead, -most, most) - Vec3d.Dot(air, belly.Heading)) * part, -MostExtra, MostExtra);
            _left = Math.Clamp(_left + (Math.Clamp(side, -most, most) - Vec3d.Dot(air, left)) * part, -MostExtra, MostExtra);
            belly.Lean(ship, (ahead + _ahead) / brakes, (side + _left) / brakes, ship.HeightLeft < SteadyBelow);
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
            // It hovers until it can reach the spot on the way down.
            bool hovers = stick == null && toSpot.Length > ReachedOnPad + foot * ReachesPerMeter;
            if (stick is Vec3d way) across = (way * Math.Min(DriftSpeed / turn, foot * 0.2 / turn) - drift) * (0.7 / (turn * turn));
            else
            {
                double seconds = Math.Max(Falling.SecondsLeft(ship) * 0.6, 4 * turn);
                across = foot < 60 || ship.ForTower ? Falling.Settle(toSpot, drift, hovers ? Math.Max(foot, SlidesAs) : foot, turn, false) : toSpot * (6 / (seconds * seconds)) - drift * (4 / seconds);
            }
            Falling.Accelerate(ship, across, MostLean);
            // The few engines can't also stop a slide.
            double down = -Vec3d.Dot(ship.SurfaceVelocity, CelestialBody.Up(ship.State.Position));
            bool steady = drift.Length < Slides && down < Slides;
            if (steady) ship.State.TurnsFast = false;
            if (ship.ForTower) Sink(ship, toSpot.Length, drift.Length, down, steady);
            else Falling.Brake(ship, steady, hovers ? Hovers : 2);
        }

        /// <summary>Holds its height over the tower's top until it's in line with the arms, and comes down beside the tower from there.</summary>
        private void Sink(BuiltFlight ship, double off, double drift, double down, bool steady)
        {
            double floor = CatchTower.ClearsTopAt(ship.Pins ?? 0) + OverTop, high = ship.HeightLeft;
            if (off < InLine && drift < InLineSpeed) _inLine = true;
            else if (off > InLine * 2) _inLine = false;
            double slowest = _inLine ? 2 : 0, left = high - (_inLine ? SlowFrom : floor);
            double wanted = left > 0 ? Math.Min(Math.Sqrt(slowest * slowest + 2 * SlowsAt * left), _inLine ? SinksAt : 100) : _inLine ? slowest : 0;
            if (high < SlowFrom) Falling.Brake(ship, steady);
            else Falling.Carry(ship, (down - wanted) * SinkRate, LeastWeight);
        }
    }
}
