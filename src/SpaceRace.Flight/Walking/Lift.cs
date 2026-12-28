using System;

namespace SpaceRace.Flight
{
    /// <summary>The lift in the crew tower. It goes between the ground and the walkway, and waits with its doors open.</summary>
    public sealed class Lift
    {
        public const double TopSpeed = 5.5, SpeedsUp = 1.5, DoorTime = 1.4;
        private const double LongestStep = 1 / 60.0;

        /// <summary>How far it goes, in meters.</summary>
        public readonly double Rise;
        /// <summary>Meters above the ground, and meters a second upward.</summary>
        public double Height { get; private set; }
        public double Speed { get; private set; }
        /// <summary>How far open its doors are, from 0 to 1. The ones in the shaft move along with them.</summary>
        public double Open { get; private set; } = 1;
        /// <summary>Whether it's going up or waits at the top.</summary>
        public bool Up { get; private set; }

        public Lift(double rise) { Rise = rise; }

        private double Goal => Up ? Rise : 0;
        /// <summary>Between the two ends.</summary>
        public bool Moving => Height != Goal;
        /// <summary>It stands at an end with its doors all the way open.</summary>
        public bool Waiting => !Moving && Open == 1;

        /// <summary>Shuts the doors and goes to one of its ends. It only listens while it stands still.</summary>
        public void Send(bool up)
        {
            if (!Moving) Up = up;
        }

        /// <summary>Opens the doors again if they're still shutting, for someone who stands between them.</summary>
        public void Reopen()
        {
            if (Speed == 0 && Open > 0) Up = Height > 0;
        }

        /// <summary>Straight to one of its ends, with the doors open.</summary>
        public void Put(bool up)
        {
            Up = up;
            (Height, Speed, Open) = (Goal, 0, 1);
        }

        /// <returns>How far up it went.</returns>
        public double Advance(double seconds)
        {
            double before = Height;
            int steps = (int)Math.Ceiling(seconds / LongestStep - 1e-9);
            for (int i = 0; i < steps; i++) Step(seconds / steps);
            return Height - before;
        }

        private void Step(double seconds)
        {
            if (!Moving)
            {
                Open = Math.Min(Open + seconds / DoorTime, 1);
                return;
            }
            if (Open > 0)
            {
                Open = Math.Max(Open - seconds / DoorTime, 0);
                return;
            }
            double left = Goal - Height, way = Math.Sign(left);
            // As fast as it can still stop from.
            double most = Math.Min(TopSpeed, Math.Sqrt(2 * SpeedsUp * Math.Abs(left)));
            double speed = Math.Min(Speed * way + SpeedsUp * seconds, most);
            if (speed * seconds >= Math.Abs(left) - 0.0005)
            {
                (Height, Speed) = (Goal, 0);
                return;
            }
            Speed = speed * way;
            Height += Speed * seconds;
        }
    }
}
