using System.Collections.Generic;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>A satellite someone wants in orbit, as written in data/contracts.json. Meters and dollars.</summary>
    public sealed class Contract
    {
        /// <summary>How far off the orbit can be at its highest and lowest, as a share of its height.</summary>
        public const double Tolerance = 0.15;

        [JsonProperty(Required = Required.Always)] public string Id { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public string Name { get; set; } = "";
        [JsonProperty(Required = Required.Always)] public string Customer { get; set; } = "";
        /// <summary>Height of the orbit.</summary>
        [JsonProperty(Required = Required.Always)] public double Orbit { get; set; }
        [JsonProperty(Required = Required.Always)] public double Pays { get; set; }
        /// <summary>Parts, from the bottom up. They belong to the customer.</summary>
        [JsonProperty(Required = Required.Always)] public List<string> Satellite { get; set; } = new List<string>();

        public double Lowest => Orbit * (1 - Tolerance);
        public double Highest => Orbit * (1 + Tolerance);

        /// <summary>The satellite has been let go, and it's where the customer wants it.</summary>
        public bool Met(Mission mission) => mission.SatelliteInOrbit
            && Ascent.Periapsis(mission.Upper) >= Lowest && Ascent.Apoapsis(mission.Upper) <= Highest;

        private sealed class File { [JsonProperty(Required = Required.Always)] public List<Contract> Contracts { get; set; } = new List<Contract>(); }

        /// <summary>In the order they come up.</summary>
        public static IReadOnlyList<Contract> FromJson(string json) => JsonConvert.DeserializeObject<File>(json, Catalog.Strict)!.Contracts;
    }
}
