using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Someone next to a ship in space with jets on their back. They're on an orbit of their own: gravity pulls on them where they are, and the jets
    /// push for as long as their gas lasts. They're a ball that bumps into the ship.
    /// </summary>
    public sealed class Spacewalker
    {
        /// <summary>A person and a suit, in kg.</summary>
        public const double Person = 165;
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
        /// <summary>What pushes them.</summary>
        public readonly JetPack Pack;
        /// <summary>Where they want to go, along the ship's axes, up to one long.</summary>
        public Vec3d Wanted;
        /// <summary>The jets stop them next to the ship whenever they don't ask for anything else.</summary>
        public bool Assist = true;

        /// <param name="room">What they can bump into, along the ship's own axes.</param>
        public Spacewalker(Flight ship, IRoom room, Vec3d place, Vec3d drift, JetPack pack)
        {
            (_ship, Pack) = (room, pack);
            Place = _before = place;
            Drift = drift;
            Hold(ship);
        }

        /// <summary>Between the last two steps. 1 is now.</summary>
        public Vec3d At(double part) => _before + (Place - _before) * part;

        internal void Step(Flight ship, double seconds)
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
        private void Hold(Flight ship)
        {
            FlightState state = ship.State;
            Vec3d arm = Place - ship.Mass.Balance;
            Position = state.Position + state.Attitude.Rotate(arm);
            Velocity = state.Velocity + state.Attitude.Rotate(Drift + Vec3d.Cross(state.TurnRate, arm));
        }

        /// <summary>What the jets do, in m/s² along the ship's axes. Uses up the gas for it.</summary>
        private Vec3d Push(double seconds)
        {
            double mass = Person + Pack.Mass + Pack.Gas, most = Pack.Thrust / mass;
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
            return push * Pack.Use(push.Length * mass * seconds);
        }
    }

    /// <summary>A launch with someone who can leave the ship.</summary>
    public interface IMothership
    {
        Flight Ship { get; }
        /// <summary>Someone who flies next to the ship on their own jets. Null while there's nobody.</summary>
        Spacewalker? Outside { get; set; }
        /// <summary>Someone is outside, on their own jets or holding on to the ship.</summary>
        bool Away { get; set; }
        /// <summary>The jets on the suit.</summary>
        JetPack SuitJets { get; }
    }
}
