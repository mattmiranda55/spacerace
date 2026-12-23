using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Building
{
    /// <summary>The player's rockets, one file each, and whatever was left standing in the VAB.</summary>
    public static class SavedRockets
    {
        /// <summary>How high the bottom of a rocket hangs when it's opened.</summary>
        private const double Hangs = 3;

        private static string Folder => RunInfo.PathAfter("-measure") is string path
            ? Path.ChangeExtension(path, ".rockets") : Path.Combine(Application.persistentDataPath, "rockets");
        private static string Bench => Path.Combine(Folder, "in the VAB.json");
        private static string FileFor(string name) => Path.Combine(Folder, name + ".rocket.json");

        public static IReadOnlyList<string> Names => !Directory.Exists(Folder) ? new List<string>()
            : Directory.GetFiles(Folder, "*.rocket.json").Select(file => Path.GetFileName(file).Replace(".rocket.json", "")).OrderBy(name => name).ToList();

        /// <summary>What's wrong with a name, or null when it can be used.</summary>
        public static string? Problem(string name) => name.Trim() == "" ? "Give the rocket a name first."
            : name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains(":") || name.StartsWith(".", StringComparison.Ordinal) ? "A name can't start with a period or have / or : in it." : null;

        public static bool Exists(string name) => File.Exists(FileFor(name));
        public static void Save(Craft craft) => Write(FileFor(craft.Name), craft);
        public static Craft Open(string name) => Read(FileFor(name));
        public static Craft OpenStock(string id) => CraftFile.FromDesign(CareerGame.Parts.Design(id), CareerGame.Parts, Hangs);

        public static void LeaveStanding(Craft craft) => Write(Bench, craft);

        /// <summary>What was in the VAB last time, or null if nothing was or it can't be read.</summary>
        public static Craft? Standing(out string? problem)
        {
            problem = null;
            if (!File.Exists(Bench)) return null;
            try
            {
                return Read(Bench);
            }
            catch (Exception e) when (IsUnreadable(e))
            {
                Debug.LogException(e);
                File.Copy(Bench, Path.ChangeExtension(Bench, ".old.json"), true);
                problem = "The rocket that was in here can't be read. Its file is kept as \"in the VAB.old.json\".";
                return null;
            }
        }

        public static bool IsUnreadable(Exception e) => e is JsonException || e is KeyNotFoundException || e is ArgumentException || e is IndexOutOfRangeException;

        private static Craft Read(string file) => CraftFile.FromJson(File.ReadAllText(file), CareerGame.Parts);

        private static void Write(string file, Craft craft)
        {
            Directory.CreateDirectory(Folder);
            // Written beside the old one first, so a crash halfway can't leave half a rocket.
            string next = file + ".new";
            File.WriteAllText(next, CraftFile.ToJson(craft));
            if (File.Exists(file)) File.Replace(next, file, null);
            else File.Move(next, file);
        }
    }
}
