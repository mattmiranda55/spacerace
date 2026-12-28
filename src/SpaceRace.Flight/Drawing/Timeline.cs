using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SpaceRace.Flight
{
    /// <summary>One dot on the timeline of a flight. Times are seconds since the engines first lit.</summary>
    public readonly struct Milestone
    {
        public readonly double Time;
        public readonly string Name;
        public readonly MissionHalf Half;
        /// <summary>It has happened. If not, the time is a guess.</summary>
        public readonly bool Done;

        public Milestone(double time, string name, MissionHalf half, bool done)
        {
            Time = time; Name = name; Half = half; Done = done;
        }
    }

    /// <summary>
    /// What has happened in a flight and what comes next. The autopilot's flight of the same rocket says when things should
    /// happen. When the player is late, everything still to come moves back with them.
    /// </summary>
    public sealed class Timeline
    {
        public const string Liftoff = "LIFTOFF", MaxQ = "MAX-Q", Meco = "MECO", Parted = "STAGE SEP", Fairing = "FAIRING", Deploy = "DEPLOY",
            BoostBack = "BOOSTBACK", LandingBurn = "LANDING BURN", Landing = "LANDING", Crash = "CRASHED", BurnedOut = "BURNOUT", SecondBurn = "SES-2",
            TrunkGone = "TRUNK", HomeBurn = "DEORBIT", Drogues = "DROGUES", Mains = "MAINS", Splashdown = "SPLASHDOWN";

        /// <summary>Something that's due but hasn't happened stays this far ahead, in seconds.</summary>
        private const double Soon = 3;
        private const double LongestFlight = 1_500;
        /// <summary>A booster's burns above this height take it home, and below it they land it.</summary>
        private const double LandingBelow = 15_000;
        /// <summary>Pascals. Hops never get near it, and they don't need the dot.</summary>
        private const double LeastPeak = 5_000;

        private readonly IReadOnlyList<Milestone> _plan;
        private double _peak, _peakAt;
        private bool _peaked;
        private double _landingBurnAt = double.NaN;
        private int _boosterEventsSeen;

        /// <param name="plan">From <see cref="PlanFor"/> or <see cref="PlanHome"/>. Empty without an autopilot to ask.</param>
        public Timeline(IReadOnlyList<Milestone> plan) { _plan = plan; }

        /// <summary>Flies the whole launch on autopilot to see when everything happens. It takes about a second.</summary>
        public static IReadOnlyList<Milestone> PlanFor(Rocket rocket, double orbit, CancellationToken stop)
        {
            var mission = new Mission(rocket, CelestialBody.Earth, GroundSite.Homebase, GroundSite.LandingPad, orbit) { Autopilot = true };
            var seen = new Timeline(Array.Empty<Milestone>());
            while (mission.Time < LongestFlight && !mission.Over)
            {
                stop.ThrowIfCancellationRequested();
                mission.Step();
                seen.Watch(mission.Upper, mission.Booster);
            }
            return seen.Happened(mission.Upper, mission.Booster).Where(m => m.Name != Crash).ToList();
        }

        /// <summary>The same for a booster that's already been let go.</summary>
        public static IReadOnlyList<Milestone> PlanHome(Flight booster, CancellationToken stop)
        {
            var flight = new Flight(booster.Rocket, booster.Body, booster.State);
            var pilot = new BoosterPilot(GroundSite.LandingPad);
            var seen = new Timeline(Array.Empty<Milestone>());
            while (flight.State.Time < LongestFlight && flight.State.Phase == FlightPhase.Flying)
            {
                stop.ThrowIfCancellationRequested();
                flight.Step(pilot);
                seen.Watch(null, flight);
            }
            return seen.Happened(null, flight).Where(m => m.Name != Crash).ToList();
        }

        /// <summary>When the engines first lit, or null before that.</summary>
        public static double? Start(Flight flight)
        {
            foreach (FlightEvent what in flight.Events)
                if (what.Kind == FlightEventKind.Ignition) return what.Time;
            return null;
        }

        /// <summary>Notices what flights don't record: the most air pressure, and which burn is the landing. Call it often.</summary>
        public void Watch(Flight? upper, Flight? booster)
        {
            if (upper != null && !_peaked && booster == null && upper.State.Phase == FlightPhase.Flying)
            {
                double pressure = upper.Read().DynamicPressure;
                if (pressure > _peak) (_peak, _peakAt) = (pressure, upper.State.Time);
                else if (_peak > LeastPeak && pressure < _peak * 0.97) _peaked = true;
            }
            if (booster == null) return;
            for (; _boosterEventsSeen < booster.Events.Count; _boosterEventsSeen++)
            {
                FlightEvent what = booster.Events[_boosterEventsSeen];
                if (what.Kind == FlightEventKind.Ignition && double.IsNaN(_landingBurnAt) && booster.Altitude < LandingBelow) _landingBurnAt = what.Time;
            }
        }

        /// <summary>Everything that has happened, in order.</summary>
        /// <param name="upper">Null for a booster on its own. Its clock starts at 0.</param>
        public List<Milestone> Happened(Flight? upper, Flight? booster)
        {
            var all = new List<Milestone>();
            double start = upper == null ? 0 : Start(upper) ?? 0;
            if (upper != null)
            {
                int lit = 0, stopped = 0, parted = 0;
                bool second = false;
                foreach (FlightEvent what in upper.Events)
                {
                    string? name = what.Kind switch
                    {
                        FlightEventKind.Liftoff => Liftoff,
                        FlightEventKind.StageSeparation => ++parted == 1 ? Parted : parted == 2 ? Deploy : TrunkGone,
                        FlightEventKind.Ignition when parted > 2 => HomeBurn,
                        FlightEventKind.EngineCutoff or FlightEventKind.OutOfPropellant when parted > 2 => null,
                        FlightEventKind.Ignition when second => $"SES-{++lit}",
                        FlightEventKind.EngineCutoff or FlightEventKind.OutOfPropellant => second ? $"SECO-{++stopped}" : Meco,
                        FlightEventKind.FairingDropped => Fairing,
                        FlightEventKind.DroguesOut => Drogues,
                        FlightEventKind.MainsOut => Mains,
                        FlightEventKind.Landed when upper.State.AfloatSince <= what.Time => Splashdown,
                        FlightEventKind.Landed => Landing,
                        FlightEventKind.Crashed => Crash,
                        _ => null,
                    };
                    second |= what.Kind == FlightEventKind.StageSeparation;
                    if (name != null) Put(what.Time, name, MissionHalf.Upper);
                }
                if (_peaked) Put(_peakAt, MaxQ, MissionHalf.Upper);
            }
            if (booster != null)
                foreach (FlightEvent what in booster.Events)
                {
                    string? name = what.Kind switch
                    {
                        FlightEventKind.Ignition => what.Time >= _landingBurnAt ? LandingBurn : BoostBack,
                        FlightEventKind.Landed => Landing,
                        FlightEventKind.Crashed => Crash,
                        _ => null,
                    };
                    if (name != null) Put(what.Time, name, MissionHalf.Booster);
                }
            all.Sort((a, b) => a.Time.CompareTo(b.Time));
            return all;

            // An engine that's lit again and again, or a rocket that hops, gets one dot for it.
            void Put(double time, string name, MissionHalf half)
            {
                if (!all.Any(m => m.Name == name && m.Half == half)) all.Add(new Milestone(time - start, name, half, true));
            }
        }

        /// <summary>For a rocket from the VAB. Nobody knows when the player will fire its next stages, so those wait at even distances.</summary>
        public List<Milestone> Read(BuiltFlight rocket, double now)
        {
            const double apart = 40;
            var all = new List<Milestone>();
            double start = Start(rocket) ?? 0;
            foreach (FlightEvent what in rocket.Events)
            {
                string? name = what.Kind switch
                {
                    FlightEventKind.Liftoff => Liftoff,
                    FlightEventKind.OutOfPropellant => BurnedOut,
                    FlightEventKind.Landed => Landing,
                    FlightEventKind.Crashed => Crash,
                    _ => null,
                };
                if (name != null && (name == BurnedOut || !all.Any(m => m.Name == name))) all.Add(new Milestone(what.Time - start, name, MissionHalf.Upper, true));
            }
            for (int i = 0; i < rocket.StagesFiredAt.Count; i++) all.Add(new Milestone(rocket.StagesFiredAt[i] - start, $"STAGE {i + 1}", MissionHalf.Upper, true));
            if (rocket.State.Phase == FlightPhase.Crashed) return all;
            for (int i = rocket.State.NextStage; i < rocket.Built.StageCount; i++)
                all.Add(new Milestone(now + apart * (i - rocket.State.NextStage + 1), i == rocket.State.NextStage ? $"STAGE {i + 1}" : $"{i + 1}", MissionHalf.Upper, false));
            return all;
        }

        /// <summary>What has happened, and what's still to come after it.</summary>
        /// <param name="roundsOutIn">Seconds until the burn that rounds out the orbit, once that's known.</param>
        public List<Milestone> Read(Flight? upper, Flight? booster, double now, double? roundsOutIn = null)
        {
            List<Milestone> all = Happened(upper, booster);
            int happened = all.Count;
            double late = 0;
            if (upper != null) late = Add(MissionHalf.Upper, upper, 0, roundsOutIn);
            if (upper == null || booster != null || upper.State.Phase != FlightPhase.Crashed && upper.State.Stage == 0)
                Add(MissionHalf.Booster, booster, late, null);
            return all;

            // Gives back how many seconds behind the plan this half is.
            double Add(MissionHalf half, Flight? flight, double behind, double? secondBurnIn)
            {
                List<Milestone> plan = _plan.Where(m => m.Half == half).ToList();
                int next = 0;
                for (int i = 0; i < plan.Count; i++)
                    for (int j = 0; j < happened; j++)
                    {
                        if (all[j].Half != half || all[j].Name != plan[i].Name) continue;
                        next = i + 1;
                        behind = all[j].Time - plan[i].Time;
                    }
                if (flight != null && flight.State.Phase == FlightPhase.Crashed || next == plan.Count) return behind;
                int second = plan.FindIndex(m => m.Name == SecondBurn);
                if (secondBurnIn is double wait && next <= second) (next, behind) = (second, now + wait - plan[second].Time);
                behind = Math.Max(behind, now + Soon - plan[next].Time);
                for (int i = next; i < plan.Count; i++) all.Add(new Milestone(plan[i].Time + behind, plan[i].Name, half, false));
                return behind;
            }
        }
    }
}
