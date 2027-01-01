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
        }

        public static string Write(Station station) => JsonConvert.SerializeObject(new Data
        {
            Time = station.Time,
            Position = Of(station.Position),
            Velocity = Of(station.Velocity),
            Parts = station.Parts.Select(part => new Part { Id = part.Spec.Id, At = Of(part.Pose.At), Turn = new[] { part.Pose.Turn.W, part.Pose.Turn.X, part.Pose.Turn.Y, part.Pose.Turn.Z } }).ToList(),
        }, Formatting.Indented);

        /// <exception cref="Exception">It can't be read.</exception>
        public static Station Read(string json, Catalog catalog, CelestialBody body)
        {
            Data data = JsonConvert.DeserializeObject<Data>(json) ?? throw new JsonException("The station's file is empty.");
            return new Station(body, data.Parts.Select(part => new StationPart(catalog.Part(part.Id), new Pose(Of(part.At), new Quatd(part.Turn[0], part.Turn[1], part.Turn[2], part.Turn[3])), true)),
                Of(data.Position), Of(data.Velocity), data.Time);
        }

        private static double[] Of(Vec3d v) => new[] { v.X, v.Y, v.Z };
        private static Vec3d Of(double[] v) => new Vec3d(v[0], v[1], v[2]);
    }
}
