using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The career being played, its save file, and the contract being flown. It outlives scenes.</summary>
    public static class CareerGame
    {
        public const string BaseScene = "Base", TitleScene = "Title", WorkshopScene = "VAB", SiteScene = "On foot";

        /// <summary>Where a practice flight goes back to: whichever of those it was picked from.</summary>
        public static string Home = TitleScene;

        private static Catalog? _parts;
        private static IReadOnlyList<Contract>? _contracts;

        public static Catalog Parts => _parts ??= StockParts.Load();
        public static IReadOnlyList<Contract> Contracts => _contracts ??= Contract.FromJson(StockParts.Read("contracts.json"));
        public static Career? Career { get; private set; }
        /// <summary>Null for a practice flight.</summary>
        public static Contract? Flying { get; private set; }

        /// <summary>A measuring run saves next to its results, so it never touches the player's career.</summary>
        public static string SavePath => RunInfo.PathAfter("-measure") is string path
            ? Path.ChangeExtension(path, ".career.json") : Path.Combine(Application.persistentDataPath, "career.json");

        /// <summary>Reads the save, or starts a new career without one. A flight that was going on when the game closed is over.</summary>
        private static void Load()
        {
            Career = File.Exists(SavePath) ? Career.FromJson(File.ReadAllText(SavePath)) : new Career();
            Career.Leave();
        }

        /// <summary>Loads the career if it isn't yet. Gives back what's wrong with the save, or null if nothing is.</summary>
        public static string? TryLoad()
        {
            if (Career != null) return null;
            try
            {
                Load();
                return null;
            }
            catch (Exception e) when (e is JsonException || e is InvalidOperationException)
            {
                Debug.LogException(e);
                return e.Message;
            }
        }

        public static bool HasSave => File.Exists(SavePath);

        /// <summary>Starts again. The old save stays beside the new one, as career.old.json.</summary>
        public static void StartOver()
        {
            if (File.Exists(SavePath)) File.Copy(SavePath, Path.ChangeExtension(SavePath, ".old.json"), true);
            Career = new Career();
            Save();
        }

        public static Rocket Build(RocketPlan plan, Contract contract) => Parts.Build(plan.Design(Parts, contract));

        /// <summary>Buys the rocket and goes to the pad with it.</summary>
        public static void Launch(Contract contract, RocketPlan plan)
        {
            Career!.Launch(contract, plan, Build(plan, contract));
            Flying = contract;
            Save();
        }

        public static void Settle(Mission mission)
        {
            if (Career!.Settle(Flying!, mission)) Save();
        }

        /// <summary>Takes the rocket off the pad and gets the money back.</summary>
        public static void CallOff()
        {
            Career!.CallOff();
            Flying = null;
            Save();
        }

        public static void Leave()
        {
            Career!.Leave();
            Flying = null;
            Save();
        }

        public static Contract Find(string id) => Contracts.Single(c => c.Id == id);

        private static void Save() => Write(SavePath, Career!.ToJson());

        /// <summary>Puts a save on file. It's written beside the old one first, so a crash halfway can't leave half of it.</summary>
        public static void Write(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            string next = file + ".new";
            File.WriteAllText(next, text);
            if (File.Exists(file)) File.Replace(next, file, null);
            else File.Move(next, file);
        }
    }
}
