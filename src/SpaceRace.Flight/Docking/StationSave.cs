using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>A station on file, so it's still up there for the next launch.</summary>
    public static class StationSave
    {
        private sealed class Data
        {
            public double Time { get; set; }
            public double[] Position { get; set; } = { };
            public double[] Velocity { get; set; } = { };
            public List<Part> Parts { get; set; } = new List<Part>();
        }

        private sealed class Part
        {
            public string Id { get; set; } = "";
            public double[] At { get; set; } = { };
            public double[] Turn { get; set; } = { };
            /// <summary>Where its robot arm stands. Null for a part without one.</summary>
            public Arm? Arm { get; set; }
        }

        private sealed class Arm
        {
            public double[] At { get; set; } = { };
            public double[] Turn { get; set; } = { };
            public double[] Angles { get; set; } = { };
        }

        public static string Write(Station station) => JsonConvert.SerializeObject(new Data
        {
            Time = station.Time,
            Position = Of(station.Position),
            Velocity = Of(station.Velocity),
            Parts = station.Parts.Select(part => new Part { Id = part.Spec.Id, At = Of(part.Pose.At), Turn = Of(part.Pose.Turn), Arm = Of(station.Arms.FirstOrDefault(arm => arm.Home == part)) }).ToList(),
        }, Formatting.Indented);

        /// <exception cref="Exception">It can't be read.</exception>
        public static Station Read(string json, Catalog catalog, CelestialBody body)
        {
            Data data = JsonConvert.DeserializeObject<Data>(json) ?? throw new JsonException("The station's file is empty.");
            List<StationPart> parts = data.Parts.Select(part => new StationPart(catalog.Part(part.Id), Pose(part.At, part.Turn), true)).ToList();
            var station = new Station(body, parts, Of(data.Position), Of(data.Velocity), data.Time);
            for (int i = 0; i < parts.Count; i++)
                if (data.Parts[i].Arm is Arm arm) station.Put(parts[i], Pose(arm.At, arm.Turn), arm.Angles);
            return station;
        }

        private static Arm? Of(RobotArm? arm) => arm == null ? null : new Arm { At = Of(arm.Foot.At), Turn = Of(arm.Foot.Turn), Angles = arm.Angles };
        private static Pose Pose(double[] at, double[] turn) => new Pose(Of(at), new Quatd(turn[0], turn[1], turn[2], turn[3]));
        private static double[] Of(Quatd q) => new[] { q.W, q.X, q.Y, q.Z };
        private static double[] Of(Vec3d v) => new[] { v.X, v.Y, v.Z };
        private static Vec3d Of(double[] v) => new Vec3d(v[0], v[1], v[2]);
    }
}
