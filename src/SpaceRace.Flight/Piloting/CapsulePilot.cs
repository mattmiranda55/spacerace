using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Brings a capsule back from orbit: drops the trunk, burns, and falls on its heat shield. Its weight is a little to one side, so it
    /// always has the same lift. Rolling points that up, down or to a side, and swinging from side to side uses up what it doesn't need.
    /// </summary>
    public sealed class CapsulePilot : WayHome
    {
        /// <summary>Seconds before the burn that the trunk goes.</summary>
        private const double TrunkGoes = 75;
        private const double LooksEvery = 0.5;
        /// <summary>How fast the lift swings round, in radians a second.</summary>
        private const double RollRate = 9 * Constants.Degree;
        /// <summary>It always keeps a little of its lift for going sideways.</summary>
        private const double MostUp = 0.95;
        /// <summary>It lets itself get this many meters off to a side before it rolls over to the other, and this many more for each m/s.</summary>
        private const double Band = 40, BandWithSpeed = 1.2;
        /// <summary>The air has to push this hard, in m/s^2, before rolling does anything.</summary>
        private const double Bites = 0.3;

        /// <summary>How high the small parachutes go out, and the big ones, in meters.</summary>
        public const double DroguesAt = 5_500, MainsAt = 1_600;

        private readonly BellyFall _way = new BellyFall();
        private double _up, _bank, _goal, _looksAt, _side = 1;
        private (double lean, double lift, double drag) _hangs;

        public CapsulePilot(GroundSite spot) : base(spot) { }

        private protected override double AimsFor => 20_000;
        private protected override double PlannedLift => 0.12;
        private protected override double Drag(Flight flight) => Alone(flight).shape.Hangs(Alone(flight).mass.Center).drag / (2 * Alone(flight).mass.Mass);
        private protected override void Follow(Flight flight) => _way.Follow(flight);

        /// <summary>The capsule without the trunk it may still be on.</summary>
        private static (EngineSpec engine, MassProperties mass, AeroShape shape) Alone(Flight flight)
        {
            int last = flight.Rocket.Stages.Count - 1;
            return (flight.Rocket.Stages[last].Engine!, flight.Rocket.Mass(last, false, flight.State.Propellant), flight.Rocket.Shape(last, false));
        }

        private protected override double Strength(Flight flight) => Alone(flight).engine.FullThrust(0) / Alone(flight).mass.Mass;

        private protected override double Spare(Flight flight)
        {
            var (engine, mass, _) = Alone(flight);
            return engine.IspVacuum * Constants.StandardGravity * Math.Log(mass.Mass / (mass.Mass - flight.State.Propellant[^1] * 0.95));
        }

        private protected override void GetReady(Flight flight)
        {
            if (flight.State.Time > BurnsAt - TrunkGoes && flight.Engine == null) flight.Separate();
        }

        private protected override void Turn(Flight flight) => Hang(flight);

        /// <summary>The player rolls it. The stick says which way its lift pulls.</summary>
        /// <param name="assist">With the stick let go, it heads for the spot by itself. Without this it stays as it is.</param>
        internal void FlyByHand(Flight flight, Vec3d stick, bool assist)
        {
            if (flight.State.Phase != FlightPhase.Flying) return;
            _way.Follow(flight);
            if (Hanging(flight, assist)) return;
            if (stick.Length > 0.05)
            {
                Vec3d left = Vec3d.Cross(CelestialBody.Up(flight.State.Position), _way.Heading);
                _goal = Math.Atan2(Vec3d.Dot(stick, left), Vec3d.Dot(stick, _way.Heading));
                _looksAt = 0;
            }
            else if (assist && flight.Altitude < flight.Body.Air.Top)
            {
                Fall(flight);
                return;
            }
            Hang(flight);
        }

        /// <summary>Lets the parachutes out when it's time.</summary>
        /// <param name="opens">Leave it to the player when this is false.</param>
        /// <returns>Whether it hangs under them. Then there's nothing left to steer.</returns>
        private static bool Hanging(Flight flight, bool opens)
        {
            if (opens && flight.Altitude < (flight.UnderParachutes ? MainsAt : DroguesAt)) flight.OpenParachutes();
            if (!flight.UnderParachutes) return false;
            flight.State.NoseTarget = flight.State.SideTarget = Vec3d.Zero;
            return true;
        }

        private protected override void Fall(Flight flight)
        {
            if (Hanging(flight, true)) return;
            FlightState s = flight.State;
            if (s.Time >= _looksAt && flight.Read().AirAcceleration.Length > Bites)
            {
                _looksAt = s.Time + LooksEvery;
                _hangs = flight.Shape.Hangs(flight.Mass.Center);
                const double small = 0.02;
                double drag = _hangs.drag / (2 * flight.Mass.Mass), most = _hangs.lift * MostUp;
                var now = At(_up);
                Miss = Math.Sqrt(now.ahead * now.ahead + now.left * now.left);
                double more = (At(_up + small).ahead - now.ahead) / small;
                if (Math.Abs(more) > 1) _up = Math.Clamp(_up - now.ahead / more, -most, most);
                double band = Band + BandWithSpeed * flight.SurfaceVelocity.Length;
                if (Math.Abs(now.left) > band) _side = -Math.Sign(now.left);
                _goal = Math.Acos(Math.Clamp(_up / _hangs.lift, -1, 1)) * _side;

                (double ahead, double left) At(double up) =>
                    BellyFall.Miss(flight.Body, BellyFall.Predict(flight.Body, s.Position, s.Velocity, s.Time, drag, up, 0), Spot, _way.Heading);
            }
            Hang(flight);
        }

        /// <summary>Holds it on its shield the way it hangs by itself, rolled so its lift pulls where it's wanted.</summary>
        private void Hang(Flight flight)
        {
            FlightState s = flight.State;
            if (!(flight.Shape.Shield is ShieldSpec shield)) return;
            s.BellyFirst = true;
            if (_hangs.drag == 0) _hangs = flight.Shape.Hangs(flight.Mass.Center);
            double most = RollRate * Flight.StepLength;
            _bank = Math.IEEERemainder(_bank + Math.Clamp(Math.IEEERemainder(_goal - _bank, 2 * Math.PI), -most, most), 2 * Math.PI);
            Vec3d wind = flight.SurfaceVelocity.Normalized;
            var (up, left) = BellyFall.Ways(wind, CelestialBody.Up(s.Position), _way.Heading);
            Vec3d pull = up * Math.Cos(_bank) + left * Math.Sin(_bank);
            Vec3d nose = pull * Math.Sin(_hangs.lean) - wind * Math.Cos(_hangs.lean), across = pull * Math.Cos(_hangs.lean) + wind * Math.Sin(_hangs.lean);
            s.NoseTarget = nose;
            // The rocket's own x, from where the side it lifts toward has to be.
            Vec3d lifts = shield.Lifts;
            s.SideTarget = across * lifts.X + Vec3d.Cross(nose, across) * Vec3d.Cross(Vec3d.UnitY, lifts).X;
        }
    }
}
