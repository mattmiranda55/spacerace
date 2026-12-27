using System;

namespace SpaceRace.Flight
{
    /// <summary>The animations of a person on foot, in the order of art/astronaut/moves.py.</summary>
    public enum FootMove { Idle, Walk, WalkBack, WalkLeft, WalkRight, Run, RunLeft, RunRight, Jump, Fall, Land }

    /// <summary>
    /// Mixes the animations so the feet stay where they touch the ground. All the cycles share one clock: the left foot
    /// lands at 0 and the right one halfway.
    /// </summary>
    public sealed class Stride
    {
        public const int Moves = (int)FootMove.Land + 1;

        /// <summary>Speeds in m/s and lengths in seconds. The ones that stay in place have no speed.</summary>
        private static readonly (double speed, double seconds)[] Clips =
        {
            (0, 4), (Walker.WalkSpeed, 58 / 60.0), (Walker.BackSpeed, 56 / 60.0), (Walker.SideSpeed, 0.9), (Walker.SideSpeed, 0.9),
            (Walker.RunSpeed, 0.7), (Walker.RunAsideSpeed, 0.7), (Walker.RunAsideSpeed, 0.7), (0, 0.3), (0, 1.6), (0, 26 / 60.0),
        };

        /// <summary>How quickly the body goes over to jumping or falling and back, per second.</summary>
        private const double IntoAir = 9, OutOfAir = 14;
        /// <summary>A landing slower than this is only a step.</summary>
        private const double SoftLanding = 1.2, HardLanding = 4;
        /// <summary>Someone standing still looks this far to the side before the feet follow, in radians, and then turns this fast.</summary>
        private const double LooksAside = 55 * Constants.Degree, TurnsAt = 230 * Constants.Degree, Follows = 11;
        private const double Turning = 0.35, Still = 0.12;

        private readonly double[] _weights = new double[Moves];
        private double _air, _airborne, _sinceLanding = 9, _hard, _idle, _turning;
        private bool _turns;

        /// <summary>How much of each move there is. They add up to 1.</summary>
        public double Weight(FootMove move) => _weights[(int)move];
        /// <summary>From 0 to 1, through two steps.</summary>
        public double Phase { get; private set; }
        /// <summary>A foot came down in the last <see cref="Advance"/>.</summary>
        public bool Stepped { get; private set; }
        /// <summary>Which way the hips face, in radians from north toward east.</summary>
        public double Facing { get; private set; }

        public Stride(double facing) { Facing = facing; }

        /// <summary>Seconds into a move's animation.</summary>
        public double TimeIn(FootMove move)
        {
            double length = Clips[(int)move].seconds;
            return move switch
            {
                FootMove.Idle => _idle % length,
                FootMove.Jump => Math.Min(_airborne, length),
                FootMove.Fall => _airborne % length,
                FootMove.Land => Math.Min(_sinceLanding, length),
                _ => Phase * length,
            };
        }

        public void Advance(double seconds, Walker walker)
        {
            var (right, forward) = walker.Going;
            Follow(seconds, walker.Turn, Math.Sqrt(right * right + forward * forward) > Still || !walker.OnGround);
            InTheAir(seconds, walker);
            Array.Clear(_weights, 0, Moves);
            double cadence = OnFoot(right, forward);
            _idle += seconds;

            // Feet that turn on the spot step without going anywhere.
            double standing = _weights[0], shuffle = _turning * standing;
            _weights[0] -= shuffle;
            _weights[(int)FootMove.Walk] += shuffle;
            if (cadence == 0 && _turning > 0) cadence = 1 / Clips[(int)FootMove.Walk].seconds;

            double before = Phase;
            if (walker.OnGround) Phase = (Phase + cadence * seconds) % 1;
            Stepped = walker.OnGround && cadence > 0 && (Phase < before || before < 0.5 && Phase >= 0.5);

            double landing = _hard * Fade(_sinceLanding / Clips[(int)FootMove.Land].seconds) * (0.4 + 0.6 * standing), rest = (1 - _air) * (1 - landing);
            for (int i = 0; i < Moves; i++) _weights[i] *= rest;
            double falls = Math.Clamp((_airborne - 0.25) / 0.25, 0, 1);
            _weights[(int)FootMove.Land] = (1 - _air) * landing;
            _weights[(int)FootMove.Jump] = _air * (1 - falls);
            _weights[(int)FootMove.Fall] = _air * falls;
        }

        private static double Fade(double part) => part >= 1 ? 0 : part < 0.6 ? 1 : (1 - part) / 0.4;

        /// <summary>Weights for walking and running at a speed. Gives how many cycles a second keep the feet still on the ground.</summary>
        private double OnFoot(double right, double forward)
        {
            double speed = Math.Sqrt(right * right + forward * forward);
            if (speed < 0.02)
            {
                _weights[0] = 1;
                return 0;
            }
            double way = Math.Atan2(right, forward), aside = Math.Abs(way) / (Math.PI / 2);
            FootMove side = way < 0 ? FootMove.WalkLeft : FootMove.WalkRight, runSide = way < 0 ? FootMove.RunLeft : FootMove.RunRight;
            double toSide = aside <= 1 ? aside : 2 - aside, toRunSide = Math.Min(aside * 2, 1);
            FootMove ahead = aside <= 1 ? FootMove.Walk : FootMove.WalkBack;
            double walk = Clips[(int)ahead].speed * (1 - toSide) + Clips[(int)side].speed * toSide, run = Walker.RunSpeed + (Walker.RunAsideSpeed - Walker.RunSpeed) * toRunSide;
            // Nobody runs to the side or backward.
            double running = aside < 1 ? Math.Clamp((speed - walk) / (run - walk), 0, 1) : 0, moving = Math.Min(speed / walk, 1);

            _weights[0] = 1 - moving;
            _weights[(int)ahead] = moving * (1 - running) * (1 - toSide);
            _weights[(int)side] = moving * (1 - running) * toSide;
            _weights[(int)FootMove.Run] = moving * running * (1 - toRunSide);
            _weights[(int)runSide] = moving * running * toRunSide;
            double cycle = 0;
            for (int i = 1; i <= (int)FootMove.RunRight; i++) cycle += _weights[i] * Clips[i].speed * Clips[i].seconds;
            return speed / cycle;
        }

        private void InTheAir(double seconds, Walker walker)
        {
            _airborne = walker.OnGround ? _airborne : walker.Jumped ? 0 : _airborne + seconds;
            _sinceLanding += seconds;
            if (walker.Landed > SoftLanding && _airborne > 0.1)
            {
                _sinceLanding = 0;
                _hard = Math.Min((walker.Landed - SoftLanding) / (HardLanding - SoftLanding), 1);
            }
            // Going down steps the feet leave the ground for a moment, and that's no fall.
            double goal = walker.OnGround || !walker.Jumped && _airborne < 0.12 && _air == 0 ? 0 : 1;
            _air = goal > _air ? Math.Min(_air + IntoAir * seconds, 1) : Math.Max(_air - OutOfAir * seconds, 0);
            if (walker.OnGround && _air == 0) _airborne = 0;
        }

        private void Follow(double seconds, double look, bool moving)
        {
            double off = Math.IEEERemainder(look - Facing, 2 * Math.PI);
            if (moving)
            {
                _turns = false;
                Facing += off * (1 - Math.Exp(-Follows * seconds));
            }
            else
            {
                if (Math.Abs(off) > LooksAside) _turns = true;
                if (_turns)
                {
                    Facing += Math.Clamp(off, -TurnsAt * seconds, TurnsAt * seconds);
                    // The hips never lag so far that the neck would break.
                    double left = Math.IEEERemainder(look - Facing, 2 * Math.PI);
                    if (Math.Abs(left) > 1.5 * LooksAside) Facing += left - Math.Sign(left) * 1.5 * LooksAside;
                    if (Math.Abs(left) < 0.03) _turns = false;
                }
            }
            double goal = _turns ? Turning : 0;
            _turning += Math.Clamp(goal - _turning, -3 * seconds, 3 * seconds);
        }
    }
}
