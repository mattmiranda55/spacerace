using System.Linq;
using System.Threading;

namespace SpaceRace.Flight
{
    /// <summary>What the autopilot manages with a rocket from the VAB, found by flying the whole launch beforehand.</summary>
    public sealed class ClimbPlan
    {
        private const double LongestFlight = 6_000;
        /// <summary>Shares of its propellant that a booster might keep to land with. The first that's enough is used.</summary>
        private static readonly double[] Reserves = { 0.05, 0.1, 0.15, 0.2, 0.25, 0.3, 0.35, 0.4 };
        /// <summary>Seconds of full power without moving, after which it isn't going to.</summary>
        private const double Stuck = 8;

        /// <summary>Why it can't reach orbit. Null if it can.</summary>
        public readonly string? Problem;
        /// <summary>Share of its propellant that a stage keeps for landing.</summary>
        public readonly double Reserve;
        /// <summary>Every booster that could land does.</summary>
        public readonly bool BoostersLand;

        private ClimbPlan(string? problem, double reserve, bool boostersLand) { Problem = problem; Reserve = reserve; BoostersLand = boostersLand; }

        /// <summary>From the pad. It takes a few seconds.</summary>
        /// <param name="altitude">How high it goes. Left out, that depends on what it carries.</param>
        public static ClimbPlan For(BuiltRocket rocket, CelestialBody body, GroundSite landing, CancellationToken stop, double? altitude = null)
        {
            ClimbPlan all = Try(rocket, body, landing, altitude, 0, stop);
            if (all.Problem != null || all.BoostersLand) return all;
            foreach (double reserve in Reserves)
            {
                ClimbPlan plan = Try(rocket, body, landing, altitude, reserve, stop);
                if (plan.Problem != null) break;
                if (plan.BoostersLand) return plan;
            }
            // It takes everything its boosters have, so they're lost.
            return all;
        }

        /// <summary>From wherever it is now.</summary>
        public static ClimbPlan From(BuiltFlight now, double altitude, double reserve, CancellationToken stop)
        {
            var rocket = new BuiltFlight(now.Built, now.Body, now.State);
            var pilot = new ClimbPilot(altitude, reserve);
            var watch = new Watch();
            for (double end = rocket.State.Time + LongestFlight; rocket.State.Time < end && !watch.Over(rocket, pilot.Done);)
            {
                stop.ThrowIfCancellationRequested();
                rocket.Step(pilot);
            }
            return new ClimbPlan(watch.Problem(rocket), reserve, true);
        }

        private static ClimbPlan Try(BuiltRocket rocket, CelestialBody body, GroundSite landing, double? altitude, double reserve, CancellationToken stop)
        {
            var launch = new BuiltLaunch(rocket, body, landing, altitude: altitude);
            launch.FlyUp(reserve);
            launch.Rocket.NextStage();
            var watch = new Watch();
            while (launch.Time < LongestFlight)
            {
                stop.ThrowIfCancellationRequested();
                launch.Step();
                bool over = watch.Over(launch.Rocket, !launch.Autopilot);
                if (over && watch.Problem(launch.Rocket) != null) break;
                var landers = Enumerable.Range(1, launch.Pieces.Count).Where(piece => launch.SpotOf(piece) != null).Select(launch.Of).ToList();
                // One without enough left to come home on isn't sent anywhere.
                bool lost = landers.Any(piece => piece.State.Phase == FlightPhase.Crashed) || Enumerable.Range(1, launch.Pieces.Count).Any(piece => launch.SpotOf(piece) == null && launch.Of(piece).MadeToLand);
                if (lost) { if (over) return new ClimbPlan(null, reserve, false); }
                else if (over && landers.All(piece => piece.State.Phase == FlightPhase.Grounded)) return new ClimbPlan(null, reserve, true);
            }
            return new ClimbPlan(watch.Problem(launch.Rocket), reserve, false);
        }

        /// <summary>Keeps an eye on a flight for what goes wrong with it.</summary>
        private sealed class Watch
        {
            private double _stoodSince = double.NaN;
            private bool _tooHeavy, _tipped;

            public bool Over(BuiltFlight rocket, bool done)
            {
                FlightState s = rocket.State;
                if (s.Phase == FlightPhase.Crashed || done) return true;
                if (s.Phase == FlightPhase.Grounded)
                {
                    if (double.IsNaN(_stoodSince)) _stoodSince = s.Time;
                    return _tooHeavy = s.Time - _stoodSince > Stuck;
                }
                Readings now = rocket.Read();
                _tipped |= now.DynamicPressure > 1_000 && now.AngleOfAttack > 90 * Constants.Degree;
                return _tipped;
            }

            public string? Problem(BuiltFlight rocket) =>
                rocket.State.Phase == FlightPhase.Flying && Ascent.InOrbit(rocket) ? null
                : !rocket.HasEngines && rocket.State.Phase == FlightPhase.Grounded ? "it has no engine"
                : !rocket.Guided ? "nothing aboard can steer it"
                : _tooHeavy ? "it's too heavy to lift off"
                : _tipped ? "it would tip over"
                : rocket.CanPush() ? "it's too weak to reach orbit" : "it would run out of fuel before orbit";
        }
    }
}
