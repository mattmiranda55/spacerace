using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>A place a part in hand can go: loose in the air, end to end, or anywhere on another part's surface.</summary>
    public sealed class Fit
    {
        public const double SnapAngle = 15 * Constants.Degree;
        /// <summary>The way a model faces, away from what it's stuck to.</summary>
        public static readonly Vec3d Front = -Vec3d.UnitZ;
        /// <summary>Ends join when they face each other at least this well, as a cosine.</summary>
        private const double Facing = 0.7;
        /// <summary>A surface that faces along its part more than this, as a cosine, is an end of it.</summary>
        private const double Flat = 0.9;

        public readonly int? On;
        public readonly Pose Pose;
        public readonly Quatd Twist;
        public readonly bool OnSurface;

        private Fit(int? on, Pose pose, Quatd twist, bool onSurface) { On = on; Pose = pose; Twist = twist; OnSurface = onSurface; }

        public static Fit Loose(Pose pose) => new Fit(null, pose, pose.Turn, false);

        /// <summary>Every way a branch held in the air could join a free end. With each comes the held end that would join.</summary>
        public static IEnumerable<(PartEnd target, PartEnd held, Fit fit)> Ends(Craft craft, IReadOnlyList<CraftPart> branch, Pose floating)
        {
            CraftPart root = branch[0].With(floating);
            var used = branch.Skip(1).SelectMany(part => part.Ends).ToList();
            Pose shift = floating * branch[0].Pose.Inverse;
            List<PartEnd> free = root.Ends.Where(end => !used.Any(other => new PartEnd(other.Part, shift.Point(other.At), shift.Turn.Rotate(other.Way)).Meets(end))).ToList();
            foreach (PartEnd target in craft.FreeEnds())
                foreach (PartEnd held in free)
                {
                    if (Vec3d.Dot(target.Way, held.Way) > -Facing) continue;
                    Quatd turn = (Quatd.Between(held.Way, -target.Way) * floating.Turn).Normalized;
                    Vec3d own = floating.Own(held.At);
                    yield return (target, held, new Fit(target.Part, new Pose(target.At - turn.Rotate(own), turn), floating.Turn, false));
                }
        }

        /// <summary>Against a surface at the point the mouse is on, facing out.</summary>
        /// <param name="outline">The shape of the first part in hand.</param>
        public static Fit Surface(CraftPart target, Vec3d point, Vec3d normal, PartSpec spec, Outline outline, Quatd twist, bool snap)
        {
            Vec3d axis = target.Up;
            double along = Vec3d.Dot(normal, axis);
            bool end = Math.Abs(along) > Flat;
            Vec3d onAxis = target.Pose.At + axis * Vec3d.Dot(point - target.Pose.At, axis), away = point - onAxis;
            Vec3d front = target.Pose.Turn.Rotate(Front);
            if (snap && !target.OnSide && away.Length > 1e-3)
            {
                double angle = Around(front, away, axis);
                Quatd nudge = Quatd.FromAxisAngle(axis, Math.Round(angle / SnapAngle) * SnapAngle - angle);
                away = nudge.Rotate(away);
                normal = nudge.Rotate(normal);
                point = onAxis + away;
            }
            if (target.Spec.Sideways && Vec3d.Dot(normal, front) > Flat)
            {
                Vec3d across = Vec3d.Cross(axis, front), off = point - target.Split.At;
                point -= front * Vec3d.Dot(off, front);
                if (snap) point -= across * Vec3d.Dot(off, across);
            }
            bool side = CraftPart.IsOnSide(spec);
            Vec3d radial = away.Length > 0.05 ? away.Normalized : front;
            Quatd lined = !end ? Lined(axis.Without(normal).Normalized, normal)
                : side ? Lined(radial, normal) : Lined(axis, front);
            Quatd turn = (lined * twist).Normalized;
            var middle = new Vec3d(0, spec.Length / 2, 0);
            double gap = side ? spec.Diameter / 2 : outline.Reach(middle, turn.Inverse.Rotate(-normal));
            return new Fit(target.Id, new Pose(point + normal * gap - turn.Rotate(middle), turn), twist, true);
        }

        /// <summary>
        /// Where each copy goes. Parts on a surface go round the part they're on. Whatever they're on may have symmetry
        /// copies of its own, and each of those gets the same.
        /// </summary>
        internal IReadOnlyList<(int? on, Pose pose)> Places(Craft craft, int copies)
        {
            if (On == null) return new[] { ((int?)null, Pose) };
            CraftPart target = craft.Find(On.Value);
            Pose own = target.Pose.Inverse * Pose;
            int around = OnSurface && !target.OnSide ? copies : 1;
            return craft.Together(target).SelectMany(part => Enumerable.Range(0, around).Select(i =>
                ((int?)part.Id, part.Pose * new Pose(Vec3d.Zero, Quatd.FromAxisAngle(Vec3d.UnitY, 2 * Math.PI * i / around)) * own))).ToList();
        }

        /// <summary>The turn that puts a part's +Y one way and its front another, which have to be square to each other.</summary>
        private static Quatd Lined(Vec3d up, Vec3d front)
        {
            Quatd stood = Quatd.Between(Vec3d.UnitY, up);
            return Quatd.FromAxisAngle(up, Around(stood.Rotate(Front), front, up)) * stood;
        }

        private static double Around(Vec3d from, Vec3d to, Vec3d axis) =>
            Math.Atan2(Vec3d.Dot(Vec3d.Cross(from, to), axis), Vec3d.Dot(from, to));
    }
}
