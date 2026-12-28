using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>What the player changed on the stock launcher.</summary>
    public sealed class RocketPlan
    {
        public const string Stock = "OR-1", Medium = "OR-2", Heavy = "OR-3", HeavyOnLegs = "OR-5", Crew = "OR-4";
        /// <summary>Dollars per kilogram.</summary>
        public const double PropellantPrice = 1;

        /// <summary>Tanks for one stage, from the bottom up.</summary>
        public sealed class Tanks
        {
            public readonly string Id, Name;
            public readonly IReadOnlyList<string> Parts;

            public Tanks(string id, string name, params string[] parts) { Id = id; Name = name; Parts = parts; }
        }

        // Three long tanks make a booster too heavy for the landing pilot to stop.
        public static readonly IReadOnlyList<Tanks> FirstStages = new[]
        {
            new Tanks("long", "1 long tank", "tank_long_16"),
            new Tanks("long_medium", "1 long, 1 medium", "tank_long_16", "tank_medium_16"),
            new Tanks("long_long", "2 long tanks", "tank_long_16", "tank_long_16"),
            new Tanks("long_long_short", "2 long, 1 short", "tank_long_16", "tank_long_16", "tank_short_16"),
        };

        public static readonly IReadOnlyList<Tanks> SecondStages = new[]
        {
            new Tanks("short", "1 short tank", "tank_short_16"),
            new Tanks("medium", "1 medium tank", "tank_medium_16"),
            new Tanks("medium_short", "1 medium, 1 short", "tank_medium_16", "tank_short_16"),
        };

        public string FirstStage { get; set; } = "long_long";
        public string SecondStage { get; set; } = "short";
        /// <summary>The booster has the legs and fins it needs to come back.</summary>
        public bool ComesBack { get; set; } = true;

        public RocketPlan Copy() => (RocketPlan)MemberwiseClone();

        /// <summary>The stock launcher with those changes, carrying a contract's satellite.</summary>
        public DesignSpec Design(Catalog catalog, Contract contract)
        {
            var design = new DesignSpec { Id = Stock, Name = catalog.Design(Stock).Name };
            var tanks = new[] { Find(FirstStages, FirstStage), Find(SecondStages, SecondStage) };
            int stage = 0;
            bool tanksIn = false, satelliteIn = false;
            foreach (StackEntry entry in catalog.Design(Stock).Stack)
            {
                PartKind kind = catalog.Part(entry.Part).Kind;
                if (kind == PartKind.Tank)
                {
                    if (!tanksIn) design.Stack.AddRange(tanks[stage].Parts.Select(id => new StackEntry { Part = id }));
                    tanksIn = true;
                }
                else if (kind == PartKind.Satellite)
                {
                    if (!satelliteIn) design.Stack.AddRange(contract.Satellite.Select(id => new StackEntry { Part = id }));
                    satelliteIn = true;
                }
                else design.Stack.Add(new StackEntry
                {
                    Part = entry.Part,
                    Count = entry.Count,
                    Around = entry.Around.Where(side => ComesBack || !ForLanding(catalog.Part(side.Part))).ToList(),
                });
                if (kind != PartKind.Decoupler) continue;
                stage++;
                tanksIn = false;
            }
            return design;
        }

        private static bool ForLanding(PartSpec part) => part.Leg != null || part.GridFin != null;

        private static Tanks Find(IReadOnlyList<Tanks> choices, string id) =>
            choices.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException($"No tanks called '{id}'.");
    }

    /// <summary>What a rocket costs, in dollars. The satellite is the customer's.</summary>
    public readonly struct Bill
    {
        public readonly double Booster, SecondStage, Propellant;

        public Bill(Rocket rocket)
        {
            Booster = PartsOf(rocket, 0);
            SecondStage = PartsOf(rocket, 1);
            Propellant = rocket.FullTanks().Sum() * RocketPlan.PropellantPrice;
        }

        public double Total => Booster + SecondStage + Propellant;

        private static double PartsOf(Rocket rocket, int stage) =>
            rocket.Parts.Where(p => p.Stage == stage && p.Spec.Kind != PartKind.Satellite).Sum(p => p.Spec.Price * p.Count);
    }
}
