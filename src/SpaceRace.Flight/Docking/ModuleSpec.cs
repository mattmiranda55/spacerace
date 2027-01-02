using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>What makes a part one of a space station. Meters, in the part's own axes, packed the way it's launched unless it says otherwise.</summary>
    public sealed class ModuleSpec
    {
        /// <summary>Where other parts join it: a place, and the way out of it. Every port is the same size.</summary>
        [JsonProperty(Required = Required.Always)] public double[][] Ports { get; set; } = { };
        /// <summary>What a robot arm can hold on to: the foot of each post, and the way out of it.</summary>
        [JsonProperty(Required = Required.Always)] public double[][] Posts { get; set; } = { };
        /// <summary>A robot arm stands on its first post.</summary>
        public bool Arm { get; set; }
        /// <summary>The room inside. Null for a part without air in it.</summary>
        public RoomSpec? Room { get; set; }
        /// <summary>What can be bumped into.</summary>
        [JsonProperty(Required = Required.Always)] public List<SolidSpec> Solids { get; set; } = new List<SolidSpec>();
        /// <summary>The same once it's open. Null for a part that doesn't open.</summary>
        public List<SolidSpec>? Opened { get; set; }
        /// <summary>For one that unrolls: the height it unrolls down from. One that opens without this swells up.</summary>
        public double? Unrolls { get; set; }

        /// <summary>A port's place, with Y pointing out of the part.</summary>
        public Pose PortOut(int port) => Port(port, 1);
        /// <summary>The same with Y pointing into the part, which is the way something comes in.</summary>
        public Pose PortIn(int port) => Port(port, -1);

        /// <summary>The foot of a post, with Y pointing out of the part.</summary>
        public Pose Post(int post) => Place(Posts[post], 1);

        private Pose Port(int port, double sign) => Place(Ports[port], sign);

        internal static Pose Place(double[] p, double sign)
        {
            var out_ = new Vec3d(p[3], p[4], p[5]);
            return new Pose(new Vec3d(p[0], p[1], p[2]), Pose.Facing(out_ * sign, Math.Abs(out_.Y) > 0.5 ? Vec3d.UnitX : -Vec3d.UnitY));
        }
    }

    /// <summary>The inside of a part that people can float through. art/station/inside_export.py checks these numbers.</summary>
    public sealed class RoomSpec
    {
        /// <summary>The way that's up in there.</summary>
        [JsonProperty(Required = Required.Always)] public double[] Up { get; set; } = { };
        /// <summary>A port without one is always open to the room.</summary>
        [JsonProperty(Required = Required.Always)] public List<HatchSpec> Hatches { get; set; } = new List<HatchSpec>();
        /// <summary>The way out into space, for an airlock.</summary>
        public WayOutSpec? Out { get; set; }
    }

    /// <summary>A hatch to space in a room's floor. It slides away under that.</summary>
    public sealed class WayOutSpec
    {
        /// <summary>The middle of the hatch when it's shut.</summary>
        [JsonProperty(Required = Required.Always)] public double[] At { get; set; } = { };
        /// <summary>Which way it slides and how far.</summary>
        [JsonProperty(Required = Required.Always)] public double[] Slides { get; set; } = { };
        [JsonProperty(Required = Required.Always)] public double Radius { get; set; }
        /// <summary>Where the plate that someone rides a robot arm on hangs next to it: the foot of its post, and the way out of that, into the hull.</summary>
        [JsonProperty(Required = Required.Always)] public double[] Plate { get; set; } = { };
        /// <summary>How much air the room holds, in cubic meters.</summary>
        [JsonProperty(Required = Required.Always)] public double Volume { get; set; }
    }

    /// <summary>A hatch a little way in behind a port.</summary>
    public sealed class HatchSpec
    {
        [JsonProperty(Required = Required.Always)] public int Port { get; set; }
        /// <summary>How far in from the port it is.</summary>
        [JsonProperty(Required = Required.Always)] public double In { get; set; }
        /// <summary>Which way it slides and how far, or null for one that swings up into the room.</summary>
        public double[]? Slides { get; set; }
        public bool Swings { get; set; }
    }

    /// <summary>A round piece from one place to another, or without a radius a box with these two corners.</summary>
    public sealed class SolidSpec
    {
        private const double Between = 1.5;
        private const int Round = 12;

        [JsonProperty(Required = Required.Always)] public double[] From { get; set; } = { };
        [JsonProperty(Required = Required.Always)] public double[] To { get; set; } = { };
        public double Radius { get; set; }

        private static Vec3d Of(double[] v) => new Vec3d(v[0], v[1], v[2]);

        /// <summary>How far a point is from it, below 0 inside, and which way is out.</summary>
        internal (double distance, Vec3d way) Nearest(Vec3d p)
        {
            Vec3d from = Of(From), to = Of(To), d = p - (from + to) / 2;
            if (Radius > 0)
            {
                Vec3d along = (to - from).Normalized, across = d.Without(along);
                double out_ = across.Length, up = Vec3d.Dot(d, along), a = out_ - Radius, b = Math.Abs(up) - (to - from).Length / 2;
                Vec3d side = out_ > 1e-9 ? across / out_ : Math.Abs(along.X) < 0.9 ? Vec3d.UnitX.Without(along).Normalized : Vec3d.UnitY.Without(along).Normalized, end = along * (up < 0 ? -1 : 1);
                if (a > 0 && b > 0) return (Math.Sqrt(a * a + b * b), (side * a + end * b).Normalized);
                return a > b ? (a, side) : (b, end);
            }
            Vec3d half = (to - from) / 2, sign = new Vec3d(d.X < 0 ? -1 : 1, d.Y < 0 ? -1 : 1, d.Z < 0 ? -1 : 1);
            var over = new Vec3d(Math.Abs(d.X) - half.X, Math.Abs(d.Y) - half.Y, Math.Abs(d.Z) - half.Z);
            if (over.X > 0 || over.Y > 0 || over.Z > 0)
            {
                var gap = new Vec3d(Math.Max(over.X, 0) * sign.X, Math.Max(over.Y, 0) * sign.Y, Math.Max(over.Z, 0) * sign.Z);
                return (gap.Length, gap.Normalized);
            }
            if (over.X >= over.Y && over.X >= over.Z) return (over.X, Vec3d.UnitX * sign.X);
            return over.Y >= over.Z ? (over.Y, Vec3d.UnitY * sign.Y) : (over.Z, Vec3d.UnitZ * sign.Z);
        }

        /// <summary>Points all over its edges, close enough together for bumping into things.</summary>
        internal IEnumerable<Vec3d> Points()
        {
            Vec3d from = Of(From), to = Of(To);
            if (Radius > 0)
            {
                Quatd turn = Quatd.Between(Vec3d.UnitY, to - from);
                foreach (double part in Steps((to - from).Length))
                    for (int i = 0; i < Round; i++)
                        yield return from + (to - from) * part + turn.Rotate(new Vec3d(Math.Cos(i * 2 * Math.PI / Round), 0, Math.Sin(i * 2 * Math.PI / Round)) * Radius);
                yield break;
            }
            Vec3d size = to - from;
            foreach (double x in Steps(size.X))
                foreach (double y in Steps(size.Y))
                    foreach (double z in Steps(size.Z))
                        if (new[] { x, y, z }.Count(one => one == 0 || one == 1) >= 2) yield return from + new Vec3d(size.X * x, size.Y * y, size.Z * z);
        }

        private static double[] Steps(double length)
        {
            int count = Math.Max((int)Math.Ceiling(length / Between), 1);
            return Enumerable.Range(0, count + 1).Select(i => (double)i / count).ToArray();
        }
    }
}
