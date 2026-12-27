using System;
using System.Linq;
using SpaceRace.Flight;

namespace SpaceRace.Flying
{
    /// <summary>The scene asked for on the command line. The base is the first scene, and sends the player on once.</summary>
    public static class StartScene
    {
        private static bool _taken;

        /// <summary>Null to stay at the base.</summary>
        public static string? Take()
        {
            if (_taken) return null;
            _taken = true;
            string[] args = Environment.GetCommandLineArgs();
            if (args.Contains("-medium")) LaunchFlight.Design = RocketPlan.Medium;
            return args.Contains("-jitter") ? JitterTest.JitterTest.Scene : args.Contains("-hopper") || args.Contains(AstronautMeasure.Argument) ? HopperFlight.Scene
                : args.Contains("-booster") ? BoosterFlight.Scene : args.Contains("-launch") ? LaunchFlight.Scene : null;
        }
    }
}
