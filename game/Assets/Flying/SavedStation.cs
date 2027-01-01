using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The player's station, which stays up there between flights.</summary>
    public static class SavedStation
    {
        /// <summary>A measuring run has its own, next to its results.</summary>
        public static string SavePath => RunInfo.PathAfter("-measure") is string path
            ? Path.ChangeExtension(path, ".station.json") : Path.Combine(Application.persistentDataPath, "station.json");

        public static void Save(Station station) => CareerGame.Write(SavePath, StationSave.Write(station));

        /// <summary>The station at the moment of a launch from a pad, or null if there isn't one or it can't be read.</summary>
        public static Station? ForLaunch(GroundSite pad, out string? problem)
        {
            problem = null;
            if (!File.Exists(SavePath)) return null;
            try
            {
                return StationSave.Read(File.ReadAllText(SavePath), CareerGame.Parts, CelestialBody.Earth).ForLaunch(pad);
            }
            catch (Exception e) when (e is JsonException || e is KeyNotFoundException || e is InvalidOperationException || e is ArgumentException || e is IndexOutOfRangeException)
            {
                Debug.LogException(e);
                string kept = Path.ChangeExtension(SavePath, ".old.json");
                File.Copy(SavePath, kept, true);
                problem = $"The station can't be read. Its file is kept as {Path.GetFileName(kept)}.";
                return null;
            }
        }
    }
}
