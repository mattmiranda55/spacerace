using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// The shape of a station's robot arm: two long booms with seven joints, the same seen from either end, so either hand can hold on while the other one works.
    /// From the hand that holds on: round its post, yaw, pitch, the elbow, pitch, yaw, and round the other hand. The booms lie side by side, so it folds flat.
    /// </summary>
    public static class ArmJoints
    {
        public const int Count = 7;
        /// <summary>Meters, along the arm: from the foot of a post to the yaw joint, from there to the pitch joint, and a whole boom.</summary>
        public const double Wrist = 0.70, Neck = 0.40, Boom = 5.2;
        /// <summary>Sideways: from a pitch joint to its boom, and from one boom to the other at the elbow.</summary>
        public const double Beside = 0.35, Across = 0.48;
        /// <summary>How thick the booms and the joints are, as a radius.</summary>
        public const double Thick = 0.22;
        /// <summary>No joint turns further than this either way, in radians. The elbow stops where the booms lie side by side.</summary>
        public const double Most = 270 * Constants.Degree, ElbowMost = Math.PI;
        /// <summary>From post to post, stretched out.</summary>
        public const double Longest = 2 * (Wrist + Neck + Boom);

        /// <summary>Folded up, with both hands next to each other and facing the same way.</summary>
        public static double[] Folded => new[] { 0, 0, 0, Math.PI, 0, 0, 0 };

        /// <summary>Where everything is for some angles.</summary>
        public readonly struct Shape
        {
            /// <summary>The middle of each joint, and the way it turns round.</summary>
            internal readonly Vec3d[] Joints, Axes;
            /// <summary>The ends of the two booms.</summary>
            public readonly Vec3d LowerFrom, LowerTo, UpperFrom, UpperTo;
            /// <summary>The free hand: where the foot of a post in it is. Y points out of the hand.</summary>
            public readonly Pose Hand;

            /// <param name="foot">The foot of the post it holds on to. Y points away from the station.</param>
            internal Shape(Pose foot, double[] angles)
            {
                Vec3d[] joints = new Vec3d[Count], axes = new Vec3d[Count];
                (Joints, Axes) = (joints, axes);
                Pose at = foot;
                Turn(0, Vec3d.UnitY);
                Go(0, Wrist);
                Turn(1, Vec3d.UnitZ);
                Go(0, Neck);
                Turn(2, Vec3d.UnitX);
                Go(Beside, 0);
                LowerFrom = at.At;
                Go(0, Boom);
                LowerTo = at.At;
                Turn(3, Vec3d.UnitX);
                Go(Across, 0);
                UpperFrom = at.At;
                Go(0, Boom);
                UpperTo = at.At;
                Turn(4, Vec3d.UnitX);
                Go(Beside, 0);
                // The yaw and roll joints of the free hand, in the other order.
                joints[4] = at.At;
                Go(0, Neck);
                Turn(5, Vec3d.UnitZ);
                Go(0, Wrist);
                Turn(6, Vec3d.UnitY);
                Hand = at;

                void Go(double side, double ahead) => at = new Pose(at.Point(new Vec3d(side, ahead, 0)), at.Turn);
                void Turn(int joint, Vec3d axis)
                {
                    joints[joint] = at.At;
                    axes[joint] = at.Turn.Rotate(axis);
                    at = new Pose(at.At, (at.Turn * Quatd.FromAxisAngle(axis, angles[joint])).Normalized);
                }
            }
        }

        public static Shape At(Pose foot, double[] angles) => new Shape(foot, angles);

        /// <summary>The pieces of one end, each where it starts and turned with it: the hand at the foot, the wrist, the neck between yaw and pitch, and the boom. <see cref="Swapped"/> gives the other end.</summary>
        public static (Pose hand, Pose wrist, Pose neck, Pose boom) End(Pose foot, double[] angles)
        {
            Pose wrist = Turned(foot, Vec3d.UnitY, angles[0]), neck = Turned(Along(wrist, Wrist), Vec3d.UnitZ, angles[1]);
            return (foot, wrist, neck, Turned(Along(neck, Neck), Vec3d.UnitX, angles[2]));

            static Pose Along(Pose from, double far) => new Pose(from.Point(Vec3d.UnitY * far), from.Turn);
            static Pose Turned(Pose at, Vec3d axis, double angle) => new Pose(at.At, (at.Turn * Quatd.FromAxisAngle(axis, angle)).Normalized);
        }

        private static readonly Quatd Over = Quatd.FromAxisAngle(Vec3d.UnitZ, Math.PI);

        /// <summary>The same arm in the same place, seen from the other hand, for when that one holds on and the first lets go.</summary>
        public static (Pose foot, double[] angles) Swapped(Pose foot, double[] angles)
        {
            Pose hand = At(foot, angles).Hand;
            return (new Pose(hand.At, (hand.Turn * Over).Normalized), new[] { angles[6], -angles[5], angles[4], angles[3], angles[2], -angles[1], angles[0] });
        }

        /// <summary>The way a hand has to be to hold a post.</summary>
        /// <param name="post">Its foot, with Y pointing away from what it's on.</param>
        public static Pose Holding(Pose post) => new Pose(post.At, (post.Turn * Over).Normalized);

        public static bool Allowed(double[] angles)
        {
            for (int i = 0; i < Count; i++)
                if (Math.Abs(angles[i]) > (i == 3 ? ElbowMost : Most) + 1e-9) return false;
            return true;
        }

        /// <summary>How far the free hand is from where it should be: how far to move and how far to turn, in the same axes as the foot.</summary>
        /// <param name="anyRoll">Posts are round, so it doesn't matter how far the hand is turned round one.</param>
        internal static (Vec3d move, Vec3d turn) Off(Pose hand, Pose goal, bool anyRoll)
        {
            Vec3d move = goal.At - hand.At;
            if (anyRoll)
            {
                Vec3d from = hand.Turn.Rotate(Vec3d.UnitY), to = goal.Turn.Rotate(Vec3d.UnitY), across = Vec3d.Cross(from, to);
                double angle = Vec3d.Angle(from, to);
                if (across.Length < 1e-9) return (move, angle < 1 ? Vec3d.Zero : hand.Turn.Rotate(Vec3d.UnitX) * Math.PI);
                return (move, across.Normalized * angle);
            }
            Quatd turn = (goal.Turn * hand.Turn.Inverse).Normalized;
            var v = new Vec3d(turn.X, turn.Y, turn.Z) * (turn.W < 0 ? -1 : 1);
            return (move, v.Length < 1e-12 ? Vec3d.Zero : v.Normalized * (2 * Math.Atan2(v.Length, Math.Abs(turn.W))));
        }

        /// <summary>How fast each joint has to turn to move and turn the free hand this way. Close to stretched out it gives up a little of it, so no joint has to race.</summary>
        /// <param name="anyRoll">Leaves out turning round the hand's own axis.</param>
        internal static double[] Rates(in Shape shape, Vec3d move, Vec3d turn, bool anyRoll, double damping = 0.05)
        {
            const int rows = 6;
            // A radian counts as much as a meter times this.
            const double weighs = 2;
            Vec3d own = shape.Hand.Turn.Rotate(Vec3d.UnitY);
            var j = new double[rows, Count];
            for (int i = 0; i < Count; i++)
            {
                Vec3d axis = shape.Axes[i], moves = Vec3d.Cross(axis, shape.Hand.At - shape.Joints[i]), turns = (anyRoll ? axis.Without(own) : axis) * weighs;
                (j[0, i], j[1, i], j[2, i], j[3, i], j[4, i], j[5, i]) = (moves.X, moves.Y, moves.Z, turns.X, turns.Y, turns.Z);
            }
            if (anyRoll) turn = turn.Without(own);
            turn *= weighs;
            var b = new[] { move.X, move.Y, move.Z, turn.X, turn.Y, turn.Z };
            var a = new double[rows, rows];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < rows; c++)
                    for (int i = 0; i < Count; i++) a[r, c] += j[r, i] * j[c, i];
                a[r, r] += damping * damping;
            }
            Solve(a, b);
            var rates = new double[Count];
            for (int i = 0; i < Count; i++)
                for (int r = 0; r < rows; r++) rates[i] += j[r, i] * b[r];
            return rates;
        }

        /// <summary>Gauss, for a matrix that's the same along both sides and never 0. The answer ends up in b.</summary>
        private static void Solve(double[,] a, double[] b)
        {
            int n = b.Length;
            for (int k = 0; k < n; k++)
                for (int r = k + 1; r < n; r++)
                {
                    double f = a[r, k] / a[k, k];
                    if (f == 0) continue;
                    for (int c = k; c < n; c++) a[r, c] -= f * a[k, c];
                    b[r] -= f * b[k];
                }
            for (int k = n - 1; k >= 0; k--)
            {
                for (int c = k + 1; c < n; c++) b[k] -= a[k, c] * b[c];
                b[k] /= a[k, k];
            }
        }

        /// <summary>Angles that put the free hand where it should be, found from others nearby. Null if it can't get there from those.</summary>
        public static double[]? Reach(Pose foot, double[] from, Pose goal, bool anyRoll)
        {
            if ((goal.At - foot.At).Length > Longest) return null;
            var angles = (double[])from.Clone();
            for (int i = 0; i < 80; i++)
            {
                Shape shape = At(foot, angles);
                var (move, turn) = Off(shape.Hand, goal, anyRoll);
                if (move.Length < 1e-4 && turn.Length < 1e-4) return Allowed(angles) ? angles : null;
                double[] rates = Rates(shape, move.ClampedTo(1.5), turn.ClampedTo(0.6), anyRoll);
                for (int k = 0; k < Count; k++) angles[k] += Math.Clamp(rates[k], -0.5, 0.5);
                angles[3] = Math.Clamp(angles[3], -ElbowMost, ElbowMost);
            }
            return null;
        }
    }
}
