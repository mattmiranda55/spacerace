using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Someone outside a ship in space with a jet pack. They're on an orbit of their own: gravity pulls on them where they are, and the pack
    /// pushes with cold nitrogen for as long as it lasts. They're a ball that bumps into the ship.
    /// </summary>
    public sealed class Spacewalker
    {
        /// <summary>A person, a suit and a pack, and the nitrogen in a full one, in kg.</summary>
        public const double Mass = 225, FullTank = 12;
        /// <summary>What the pack's jets push with, in newtons.</summary>
        public const double Thrust = 90;
        /// <summary>Nitrogen's heat capacity ratio and gas constant, how warm it is, and how much of its pressure is left where it leaves a nozzle.</summary>
        private const double Gamma = 1.4, GasConstant = 296.8, Warmth = 293, PressureLeft = 0.01;
        /// <summary>How fast the gas leaves, in m/s: what a nozzle makes of its warmth. It comes to about 670.</summary>
        public static readonly double ExhaustSpeed = Math.Sqrt(2 * Gamma / (Gamma - 1) * GasConstant * Warmth * (1 - Math.Pow(PressureLeft, (Gamma - 1) / Gamma)));
        /// <summary>The share of their speed into the hull that they come away with.</summary>
        private const double Bounce = 0.15;
        private const double Skin = 0.01;

        private readonly IRoom _ship;
        private Vec3d _before;

        /// <summary>From the center of the planet, like a rocket's.</summary>
        public Vec3d Position { get; private set; }
        public Vec3d Velocity { get; private set; }
        /// <summary>Where they are on the ship and how they move past it, along the ship's own axes. Heights count from the rocket's base.</summary>
        public Vec3d Place { get; private set; }
        public Vec3d Drift { get; private set; }
        /// <summary>Nitrogen left, in kg.</summary>
        public double Gas { get; private set; }
        /// <summary>Where they want to go, along the ship's axes, up to one long.</summary>
        public Vec3d Wanted;
        /// <summary>The pack stops them next to the ship whenever they don't ask for anything else.</summary>
        public bool Assist = true;

        /// <param name="room">What they can bump into, along the ship's own axes.</param>
        public Spacewalker(BuiltFlight ship, IRoom room, Vec3d place, Vec3d drift, double gas = FullTank)
        {
            (_ship, Gas) = (room, gas);
            Place = _before = place;
            Drift = drift;
            Hold(ship);
        }

        /// <summary>Between the last two steps. 1 is now.</summary>
        public Vec3d At(double part) => _before + (Place - _before) * part;

        internal void Step(BuiltFlight ship, double seconds)
        {
            Vec3d push = ship.State.Attitude.Rotate(Push(seconds)), gravity = ship.Body.Gravity(Position);
            Position += (Velocity + (gravity + push) * (seconds / 2)) * seconds;
            Velocity += ((gravity + ship.Body.Gravity(Position)) / 2 + push) * seconds;

            // The ship has already taken this step.
            FlightState state = ship.State;
            Vec3d balance = ship.Mass.Balance, to = state.Attitude.InverseRotate(Position - state.Position) + balance;
            Drift = state.Attitude.InverseRotate(Velocity - state.Velocity) - Vec3d.Cross(state.TurnRate, to - balance);
            _before = Place;
            Vec3d out_ = _ship.WayOut(Place), at = Place + out_, move = to - Place;
            bool touched = out_.LengthSquared > 0;
            for (int i = 0; i < 4 && move.LengthSquared > 1e-14; i++)
            {
                double far = move.Length;
                Vec3d way = move / far;
                if (!(_ship.Sweep(at, way, far + Skin) is Touch touch))
                {
                    at += move;
                    break;
                }
                touched = true;
                double free = Math.Clamp(touch.Distance - Skin, 0, far);
                at += way * free;
                move = (move - way * free).Without(touch.Normal);
                double into = Vec3d.Dot(Drift, touch.Normal);
                if (into < 0) Drift -= touch.Normal * (into * (1 + Bounce));
            }
            Place = touched ? at : to;
            if (touched) Hold(ship);
        }

        /// <summary>Works out where they are in the world from where they are on the ship.</summary>
        private void Hold(BuiltFlight ship)
        {
            FlightState state = ship.State;
            Vec3d arm = Place - ship.Mass.Balance;
            Position = state.Position + state.Attitude.Rotate(arm);
            Velocity = state.Velocity + state.Attitude.Rotate(Drift + Vec3d.Cross(state.TurnRate, arm));
        }

        /// <summary>What the jets do, in m/s² along the ship's axes. Uses up the gas for it.</summary>
        private Vec3d Push(double seconds)
        {
            double mass = Mass + Gas, most = Thrust / mass;
            Vec3d wanted = Wanted.ClampedTo(1), push = wanted * most;
            if (Assist)
            {
                // Everything they drift that they didn't ask for.
                Vec3d extra = Drift;
                if (wanted.LengthSquared > 1e-6)
                {
                    Vec3d way = wanted.Normalized;
                    extra -= way * Math.Max(Vec3d.Dot(Drift, way), 0);
                }
                push = (push - (extra / seconds).ClampedTo(most)).ClampedTo(most);
            }
            double uses = push.Length * mass * seconds / ExhaustSpeed;
            if (uses <= 0) return Vec3d.Zero;
            double part = Math.Min(1, Gas / uses);
            Gas = Math.Max(Gas - uses, 0);
            return push * part;
        }
    }
}
