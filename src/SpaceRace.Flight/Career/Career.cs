using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace SpaceRace.Flight
{
    /// <summary>One paid launch, and what came of it.</summary>
    public sealed class LaunchRecord
    {
        [JsonProperty(Required = Required.Always)] public string Contract { get; set; } = "";
        public double Cost { get; set; }
        /// <summary>What the booster's parts cost.</summary>
        public double BoosterPrice { get; set; }
        /// <summary>From the customer. Zero until the satellite is where it should be.</summary>
        public double Paid { get; set; }
        /// <summary>For the booster. Zero until it has landed.</summary>
        public double GivenBack { get; set; }
        /// <summary>The player has left it.</summary>
        public bool Over { get; set; }

        public double Profit => Paid + GivenBack - Cost;
    }

    /// <summary>Everything that's kept between flights.</summary>
    public sealed class Career
    {
        public const double StartingMoney = 150_000;
        /// <summary>Share of a landed booster's price that comes back.</summary>
        public const double GivenBackForBooster = 0.9;
        /// <summary>How many unfinished contracts there are to pick from.</summary>
        private const int OnOffer = 2;
        private const int CurrentFormat = 1;

        [JsonProperty(Required = Required.Always)] public int Format { get; private set; } = CurrentFormat;
        [JsonProperty(Required = Required.Always)] public double Money { get; private set; } = StartingMoney;
        [JsonProperty(Required = Required.Always)] public int Launches { get; private set; }
        /// <summary>Contracts that have been paid for.</summary>
        [JsonProperty(Required = Required.Always)] public List<string> Done { get; private set; } = new List<string>();
        [JsonProperty(Required = Required.Always)] public RocketPlan Plan { get; private set; } = new RocketPlan();
        /// <summary>The flight going on now, or the last one.</summary>
        [JsonProperty(Required = Required.AllowNull)] public LaunchRecord? Last { get; private set; }

        public IEnumerable<Contract> Open(IEnumerable<Contract> all) => all.Where(c => !Done.Contains(c.Id)).Take(OnOffer);

        /// <summary>Pays for a rocket. It can put the player in debt, so nobody gets stuck.</summary>
        public void Launch(Contract contract, RocketPlan plan, Rocket rocket)
        {
            if (Done.Contains(contract.Id)) throw new InvalidOperationException($"'{contract.Id}' is already done.");
            var bill = new Bill(rocket);
            Leave();
            Plan = plan.Copy();
            Last = new LaunchRecord { Contract = contract.Id, Cost = bill.Total, BoosterPrice = bill.Booster };
            Money -= bill.Total;
            Launches++;
        }

        /// <summary>Undoes a launch that never left the pad.</summary>
        public void CallOff()
        {
            if (Last == null || Last.Over || Last.Paid > 0 || Last.GivenBack > 0) throw new InvalidOperationException("There's nothing on the pad.");
            Money += Last.Cost;
            Launches--;
            Last = null;
        }

        /// <summary>Settles whatever has been earned since the last time. Says if anything was.</summary>
        public bool Settle(Contract contract, Mission mission)
        {
            LaunchRecord now = Last!;
            if (now.Over || now.Contract != contract.Id) throw new InvalidOperationException($"'{contract.Id}' isn't being flown.");
            double before = Money;
            if (now.Paid == 0 && contract.Met(mission))
            {
                now.Paid = contract.Pays;
                Money += now.Paid;
                Done.Add(contract.Id);
            }
            if (now.GivenBack == 0 && mission.BoosterLanded)
            {
                now.GivenBack = now.BoosterPrice * GivenBackForBooster;
                Money += now.GivenBack;
            }
            return Money != before;
        }

        /// <summary>Walks away from the flight. What hasn't been earned by now is gone.</summary>
        public void Leave() { if (Last != null) Last.Over = true; }

        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented);

        public static Career FromJson(string json)
        {
            Career career = JsonConvert.DeserializeObject<Career>(json, Catalog.Strict) ?? throw new InvalidOperationException("This save is empty.");
            if (career.Format != CurrentFormat) throw new InvalidOperationException($"This save is format {career.Format}, and the game reads {CurrentFormat}.");
            return career;
        }
    }
}
