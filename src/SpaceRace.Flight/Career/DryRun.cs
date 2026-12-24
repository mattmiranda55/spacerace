using System.Threading;

namespace SpaceRace.Flight
{
    /// <summary>What the autopilot manages with a rocket, found by flying the whole thing.</summary>
    public sealed class DryRun
    {
        private const double LongestFlight = 1_500;

        public readonly bool ReachesOrbit, MeetsContract, BoosterLands;
        /// <summary>Propellant left in the booster after landing, in kilograms.</summary>
        public readonly double BoosterLeft;

        private DryRun(Contract contract, Mission mission)
        {
            ReachesOrbit = mission.SatelliteInOrbit;
            MeetsContract = contract.Met(mission);
            BoosterLands = mission.BoosterLanded;
            BoosterLeft = mission.Booster?.State.Propellant[0] ?? 0;
        }

        public static DryRun Fly(Rocket rocket, Contract contract, CancellationToken stop)
        {
            var mission = new Mission(rocket, CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad, contract.Orbit) { Autopilot = true };
            while (mission.Time < LongestFlight && !mission.Over)
            {
                stop.ThrowIfCancellationRequested();
                mission.Step();
            }
            return new DryRun(contract, mission);
        }
    }
}
