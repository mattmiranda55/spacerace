using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>What a robot arm must not touch: the station, itself, and whatever it carries.</summary>
    public sealed class ArmRoom
    {
        /// <summary>How much room the arm and its load keep from everything else, in meters.</summary>
        private const double Spare = 0.12, LoadSpare = 0.18;
        /// <summary>Places along a boom are this far apart at most.</summary>
        private const double Apart = 0.65;
        /// <summary>This near to the hand the load can't be in the arm's way, because that's where it's held.</summary>
        private const double NearHand = 1.6;
        private readonly double _nearHand;
        /// <summary>The foot of a post can be this deep in the rough shape of its part, in meters.</summary>
        private const double InPosts = 0.2;

        private readonly Station _station;
        private readonly RobotArm? _arm;
        private readonly Pose _foot;
        /// <summary>Corners of what it carries, and what that's made of, as seen from the hand.</summary>
        private readonly Vec3d[] _corners;
        private readonly (Pose held, SolidSpec solid)[] _solids;
        /// <summary>Something else that's beside the station, in the station's axes.</summary>
        private readonly (Pose at, SolidSpec solid)[] _beside;

        /// <param name="corners">As seen from the hand, like the solids.</param>
        /// <param name="inTheWay">In the station's axes.</param>
        /// <param name="rider">It carries a person, and the arm stays clear of all of them.</param>
        public ArmRoom(Station station, RobotArm? arm, Pose foot, IEnumerable<Vec3d>? corners = null, IEnumerable<(Pose held, SolidSpec solid)>? solids = null, IEnumerable<(Pose at, SolidSpec solid)>? inTheWay = null, bool rider = false) =>
            (_station, _arm, _foot, _nearHand, _corners, _solids, _beside) = (station, arm, foot, rider ? 0 : NearHand, corners?.ToArray() ?? new Vec3d[0], solids?.ToArray() ?? new (Pose, SolidSpec)[0], inTheWay?.ToArray() ?? new (Pose, SolidSpec)[0]);

        /// <summary>How much more room there is than it needs, in meters. Below 0 it's too near something.</summary>
        /// <param name="enough">It doesn't look for more than this.</param>
        public double Left(double[] angles, double enough = 0.5)
        {
            ArmJoints.Shape shape = ArmJoints.At(_foot, angles);
            Vec3d hand = shape.Joints[5], foot = shape.Joints[1];
            const double joints = 2 * ArmJoints.Thick + 0.05;
            double left = Math.Min(enough, Math.Min(Segments(shape.Hand.At, hand, shape.LowerFrom, shape.LowerTo), Segments(_foot.At, foot, shape.UpperFrom, shape.UpperTo)) - joints);
            left = Math.Min(left, Segments(shape.Hand.At, hand, _foot.At, foot) - joints);
            if (left < 0) return left;
            // The wrist at the foot is as near to the station as it has to be.
            left = Point(shape.LowerFrom, left);
            left = Line(shape.LowerFrom, shape.LowerTo, left);
            left = Line(shape.UpperFrom, shape.UpperTo, left);
            left = Point(shape.Joints[4], left);
            left = Point(hand, left);
            // The hand itself may touch things, but not go into them.
            if (left >= 0) left = Math.Min(left, Near(shape.Hand.At, left) + InPosts);
            if (left < 0 || _corners.Length == 0) return left;
            foreach (Vec3d corner in _corners)
            {
                left = Math.Min(left, Near(shape.Hand.Point(corner), left + LoadSpare) - LoadSpare);
                if (left < 0) return left;
            }
            return Math.Min(left, OwnLoad(shape, left));
        }

        private double Point(Vec3d at, double left) => left < 0 ? left : Math.Min(left, Near(at, left + ArmJoints.Thick + Spare) - ArmJoints.Thick - Spare);

        private double Near(Vec3d at, double within)
        {
            double near = _station.NearestWithArms(at, within, _arm).distance;
            foreach (var (place, solid) in _beside) near = Math.Min(near, solid.Nearest(place.Own(at)).distance);
            return near;
        }

        private double Line(Vec3d from, Vec3d to, double left)
        {
            int steps = (int)Math.Ceiling((to - from).Length / Apart);
            for (int i = 1; i <= steps && left >= 0; i++) left = Point(from + (to - from) * ((double)i / steps), left);
            return left;
        }

        private double OwnLoad(in ArmJoints.Shape shape, double left)
        {
            Vec3d[] ends = { _foot.At, shape.LowerFrom, shape.LowerTo, shape.UpperFrom, shape.UpperTo };
            for (int i = 0; i + 1 < ends.Length; i++)
            {
                int steps = Math.Max((int)Math.Ceiling((ends[i + 1] - ends[i]).Length / Apart), 1);
                for (int k = 0; k <= steps; k++)
                {
                    Vec3d own = shape.Hand.Own(ends[i] + (ends[i + 1] - ends[i]) * ((double)k / steps));
                    if (own.Length < _nearHand) continue;
                    foreach (var (held, solid) in _solids)
                        left = Math.Min(left, solid.Nearest(held.Own(own)).distance - ArmJoints.Thick - Spare);
                    if (left < 0) return left;
                }
            }
            return left;
        }

        /// <summary>How far apart two straight pieces are.</summary>
        private static double Segments(Vec3d a, Vec3d b, Vec3d c, Vec3d d)
        {
            Vec3d u = b - a, v = d - c, w = a - c;
            double uu = u.LengthSquared, uv = Vec3d.Dot(u, v), vv = v.LengthSquared, uw = Vec3d.Dot(u, w), vw = Vec3d.Dot(v, w), flat = uu * vv - uv * uv;
            double s = flat < 1e-9 ? 0 : Math.Clamp((uv * vw - vv * uw) / flat, 0, 1), t = Math.Clamp((uv * s + vw) / vv, 0, 1);
            s = Math.Clamp((uv * t - uw) / uu, 0, 1);
            return (a + u * s - c - v * t).Length;
        }
    }
}
