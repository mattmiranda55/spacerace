using System;

namespace SpaceRace.Flight
{
    /// <summary>Brings a ship with wings back from orbit. It falls into the air belly first, and leans until it comes down over a spot.</summary>
    public sealed class HomePilot : WayHome
    {
        /// <summary>Kilograms it doesn't touch on the way down, for landing.</summary>
        private const double KeptForLanding = 11_000;
        /// <summary>Seconds between looking again at where it's going to come down.</summary>
        private const double LooksEvery = 0.5;

        private readonly BellyFall _belly = new BellyFall();
        private readonly ShipLanding _landing;
        /// <summary>It swings upright and lands, instead of falling.</summary>
        public bool Landing => _landing.Now != ShipLanding.Step.LineUp;
        /// <summary>How much higher than it has to be a player can start the landing. From too high up it would run dry.</summary>
        private const double StartsEarly = 1.5;
        private double _lift, _side, _looksAt;

        /// <summary>How high it has to swing upright, above where it's going to stand or hang. Null when it's too high to tell, or already doing it.</summary>
        public double? FlipHeight(BuiltFlight ship) => Landing || ship.HeightLeft > ShipLanding.LinesUpBelow ? (double?)null : ShipLanding.FlipHeight(ship);

        public HomePilot(GroundSite spot) : base(spot) { _lift = PlannedLift; _landing = new ShipLanding(spot); }

        private protected override double AimsFor => 15_000;
        private protected override double PlannedLift => 0.15;
        private protected override double Drag(Flight flight) => ((BuiltFlight)flight).BellyDragArea / (2 * flight.Mass.Mass);
        private protected override void Follow(Flight flight) => _belly.Follow(flight);
        private protected override void Turn(Flight flight) => _belly.Lean((BuiltFlight)flight, _lift, 0);

        /// <summary>The player steers it with its belly to the wind. The stick leans it that way, as far as it goes.</summary>
        /// <param name="stick">Which way along the ground it points, up to 1 long.</param>
        /// <param name="assist">With the stick let go, it heads for the spot by itself. Without this it falls straight.</param>
        /// <param name="burn">The player holds the throttle up. Low enough, the assist swings it upright and lands it for as long as they do.</param>
        internal void FlyByHand(BuiltFlight ship, Vec3d stick, bool assist, bool burn = false)
        {
            if (ship.State.Phase != FlightPhase.Flying) return;
            if (assist && (Landing || burn && ship.HeightLeft < ShipLanding.FlipHeight(ship) * StartsEarly))
            {
                if (burn) _landing.Fly(ship, stick.Length < 0.05 ? (Vec3d?)null : stick);
                else ship.CutOff();
                return;
            }
            _belly.Follow(ship);
            if (stick.Length < 0.05 && assist && ship.HeightLeft < ShipLanding.LinesUpBelow)
            {
                _landing.LineUp(ship, _belly);
                return;
            }
            if (stick.Length < 0.05 && assist && ship.Altitude < ship.Body.Air.Top)
            {
                Fall(ship);
                return;
            }
            _looksAt = 0;
            Vec3d left = Vec3d.Cross(CelestialBody.Up(ship.State.Position), _belly.Heading);
            (_lift, _side) = (Vec3d.Dot(stick, _belly.Heading) * BellyFall.MostPush, Vec3d.Dot(stick, left) * BellyFall.MostPush);
            _belly.Lean(ship, _lift, _side);
        }

        private protected override void Fall(Flight flight)
        {
            var ship = (BuiltFlight)flight;
            FlightState s = ship.State;
            if (ship.HeightLeft < ShipLanding.LinesUpBelow)
            {
                Miss = Falling.ToPad(ship, Spot).Length;
                if (Landing || ship.HeightLeft < ShipLanding.FlipHeight(ship)) _landing.Fly(ship);
                else _landing.LineUp(ship, _belly);
                return;
            }
            if (s.Time >= _looksAt)
            {
                _looksAt = s.Time + LooksEvery;
                const double small = 0.02;
                double drag = Drag(ship);
                var now = At(_lift, _side);
                Miss = Math.Sqrt(now.ahead * now.ahead + now.left * now.left);
                var (up, across) = Correct(now, At(_lift + small, _side), At(_lift, _side + small), small);
                double all = Math.Sqrt(Math.Pow(_lift + up, 2) + Math.Pow(_side + across, 2)), fits = Math.Min(BellyFall.MostPush / Math.Max(all, 1e-9), 1);
                (_lift, _side) = ((_lift + up) * fits, (_side + across) * fits);

                (double ahead, double left) At(double lift, double side) =>
                    BellyFall.Miss(ship.Body, BellyFall.Predict(ship.Body, s.Position, s.Velocity, s.Time, drag, lift, side, _belly.Heading, ShipLanding.OverSpotAt), Spot, _belly.Heading);
            }
            _belly.Lean(ship, _lift, _side);
        }

        /// <summary>The changes to two numbers that bring a miss to nothing, going by what a small change to each one does.</summary>
        private static (double one, double two) Correct((double ahead, double left) now, (double ahead, double left) one, (double ahead, double left) two, double small)
        {
            double a = (one.ahead - now.ahead) / small, b = (two.ahead - now.ahead) / small, c = (one.left - now.left) / small, d = (two.left - now.left) / small, all = a * d - b * c;
            return Math.Abs(all) < 1e-9 ? (0, 0) : ((b * now.left - d * now.ahead) / all, (c * now.ahead - a * now.left) / all);
        }

        /// <summary>How much it can change its speed by and still have enough to land with, in m/s.</summary>
        private protected override double Spare(Flight flight)
        {
            var ship = (BuiltFlight)flight;
            double mass = ship.Mass.Mass, spare = Math.Max(ship.Supply.left - KeptForLanding, 0);
            return ship.Engine == null ? 0 : ship.Engine.IspVacuum * Constants.StandardGravity * Math.Log(mass / (mass - spare));
        }
    }
}
