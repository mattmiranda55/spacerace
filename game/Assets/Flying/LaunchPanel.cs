using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;

namespace SpaceRace.Flying
{
    /// <summary>What's on screen for a whole launch: the half being flown, how the other one is doing, and what to do next.</summary>
    public sealed class LaunchPanel
    {
        private static readonly (Act act, string does)[] AssistKeys = { (Act.Up, "Engine on"), (Act.Down, "Engine off") }, HandKeys = { (Act.Up, "Throttle up"), (Act.Down, "Throttle down") },
            LetGo = { (Act.LetGo, "Next stage") }, Swap = { (Act.Swap, "Swap") }, Nothing = { }, See = { (Act.View, "Inside or outside") },
            TrunkKey = { (Act.LetGo, "Drop trunk") }, HomeKey = { (Act.Autopilot, "Fly home") }, TakeOver = { (Act.Autopilot, "Take over") }, ShieldKey = { (Act.Fins, "Shield first") }, ChuteKey = { (Act.Legs, "Parachutes") }, FasterKey = { (Act.Faster, "Faster") }, AutopilotKey = { (Act.Autopilot, "Autopilot") }, GetUpKey = { (Act.Engines, "Get up") },
            ToStation = { (Act.Autopilot, "Dock") }, UndockKey = { (Act.LetGo, "Undock") }, UpDown = { (Act.Up, "Up"), (Act.Down, "Down") }, AssistKey = { (Act.Assist, "Assist") }, PortKey = { (Act.Engines, "Next port") };
        private readonly Marks _marks = new Marks();

        /// <summary>What the autopilot does next: it takes a capsule that still has its trunk to the station, and home after that.</summary>
        public static bool GoesToStation(Mission mission) => mission.CanMeet && !mission.Visited && !mission.Upper.HasShield;

        private readonly BoosterPanel _booster;
        private readonly Contract? _contract;

        /// <param name="contract">Null for practice.</param>
        public LaunchPanel(GroundSite pad, Contract? contract)
        {
            _booster = new BoosterPanel(pad);
            _contract = contract;
        }

        public void Restart() => _booster.Restart();

        /// <param name="station">Where it's drawn.</param>
        public void DrawMarks(FlightView view, Mission mission, Placement station)
        {
            if (mission.Flown == MissionHalf.Booster) _booster.DrawMarks(view);
            else if (mission.CanComeHome && mission.Home == null && mission.Dock is Dock dock && !mission.Upper.State.BellyFirst)
                _marks.Port(dock, station, view);
        }

        /// <param name="timeline">Belongs to this mission.</param>
        /// <param name="left">Seconds of the countdown to go.</param>
        /// <param name="counting">Whether it's running.</param>
        /// <param name="fast">How many times faster it's going, or "".</param>
        /// <param name="idle">Nothing to do for a while.</param>
        /// <param name="question">Shown instead of what to do next, unless it's "".</param>
        /// <param name="mayGetUp">The player can leave their seat.</param>
        public void Write(Mission mission, Timeline timeline, double left, bool counting, FlightOverlay overlay, string fast, bool idle, string question, bool mayGetUp)
        {
            bool goingUp = mission.Flown == MissionHalf.Upper;
            Flight.Flight upper = mission.Upper;
            string flying = mission.Autopilot || goingUp && mission.CapsuleAlone ? "AUTO" : mission.Assist ? "ASSIST" : "";
            bool beside = goingUp && mission.Beside;
            if (!beside) overlay.Docking.Hide();
            if (mission.Booster == null) WriteWhole(mission, overlay, flying);
            else
            {
                _booster.Write(mission.Booster, overlay.Left, goingUp ? "AUTO" : flying, mission.Hands as BoosterHandPilot);
                if (!beside) WriteUpper(mission, overlay.Right, goingUp ? flying : "AUTO", goingUp);
                else
                {
                    overlay.Right.Hide();
                    overlay.Docking.Show(mission.Dock!, upper, "CAPSULE", mission.Dock!.Free ? flying : "", (mission.Hands as CapsuleHandPilot)?.Upward ?? CapsuleVisitor.SeatUp);
                }
            }

            overlay.Timeline.Show(Today(mission, timeline, left), Now(mission, left), fast);

            (Act, string)[] swap = mission.Booster == null ? Nothing : Swap, see = upper.Rocket.Crewed && goingUp ? See : Nothing, faster = idle ? FasterKey : Nothing;
            if (beside)
            {
                bool docked = mission.Dock!.IsDocked, moves = mission.Moves;
                (Act, string)[] next = docked ? HomeKey : !moves ? Nothing : GoesToStation(mission) ? ToStation : HomeKey;
                overlay.Keys(Controls.Caps(moves ? new[] { (Controls.Lean, "Move") } : new (string, string)[] { }, moves ? UpDown : Nothing, moves ? AssistKey : Nothing, moves && mission.Dock.Station.Ports.Count > 1 ? PortKey : Nothing,
                    mission.Meeting != null ? TakeOver : next, docked ? UndockKey : Nothing, docked && mayGetUp ? GetUpKey : Nothing, See, faster));
            }
            else if (goingUp && mission.CanComeHome)
            {
                bool hasTrunk = !upper.HasShield, falls = upper.State.BellyFirst, alone = mission.CapsuleAlone, hangs = upper.UnderParachutes;
                overlay.Keys(Controls.Caps(alone || hangs ? new (string, string)[] { } : new[] { (Controls.Lean, "Steer") }, alone ? TakeOver : GoesToStation(mission) ? ToStation : HomeKey,
                    alone || falls || hangs ? Nothing : hasTrunk ? TrunkKey : HandKeys, alone || hasTrunk || hangs ? Nothing : upper.CanOpenParachutes ? ChuteKey : ShieldKey,
                    !alone && hangs && upper.CanOpenParachutes ? ChuteKey : Nothing, mayGetUp ? GetUpKey : Nothing, See, faster));
            }
            else if (mission.Autopilot) overlay.Keys(Controls.Caps(new (string, string)[] { }, TakeOver, swap, see, faster));
            else if (mission.Booster == null && upper.State.Phase == FlightPhase.Grounded && !upper.State.EngineOn) overlay.Keys(Controls.Caps(new (string, string)[] { }, AutopilotKey, see));
            else if (mission.Current.State.Phase != FlightPhase.Flying) overlay.Keys(Controls.Caps(new (string, string)[] { }, swap, see));
            else overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Steer") },
                goingUp ? mission.Assist ? AssistKeys : HandKeys : mission.Assist ? BoosterFlight.AssistKeys : BoosterFlight.HandKeys,
                goingUp ? LetGo : Nothing, AutopilotKey, swap, see, faster));
            overlay.Message(question != "" ? question : Message(mission, counting));
        }

        /// <summary>Seconds since the engines lit, or below zero before that.</summary>
        private static double Now(Mission mission, double left) => mission.Time - Timeline.Start(mission.Upper) ?? -left;

        /// <summary>Everything that has happened on this launch and that's still to come.</summary>
        /// <param name="left">Seconds to go on the countdown.</param>
        public static List<Milestone> Today(Mission mission, Timeline timeline, double left)
        {
            Flight.Flight upper = mission.Upper;
            bool coasting = upper.State.Stage == 1 && !upper.State.EngineOn && upper.State.Phase == FlightPhase.Flying
                && HighEnough(mission, Ascent.Apoapsis(upper)) && !Ascent.InOrbit(upper);
            return timeline.Read(upper, mission.Booster, Now(mission, left), coasting ? Ascent.SecondsToRounding(upper) : (double?)null);
        }

        /// <summary>Before the booster is let go, it does the flying and the second stage waits.</summary>
        private static void WriteWhole(Mission mission, FlightOverlay overlay, string tag)
        {
            Flight.Flight flight = mission.Upper;
            overlay.Left.Show(flight, "BOOSTER", tag, true);
            overlay.Left.Mark(flight, null);
            overlay.Left.HeightFoot(flight.State.Phase == FlightPhase.Flying ? Ascent.Apoapsis(flight) : (double?)null, null, null);
            overlay.Left.Fuel(flight.State.Propellant[0] / flight.Rocket.Stages[0].Propellant, mission.BoosterReserve);
            overlay.Right.Wait(flight, "STAGE 2", flight.Rocket.Bells(1));
        }

        private static void WriteUpper(Mission mission, CraftPanel panel, string tag, bool flown)
        {
            Flight.Flight flight = mission.Upper;
            double full = flight.Rocket.Stages[flight.State.Stage].Propellant, bottom = Ascent.Periapsis(flight);
            panel.Show(flight, flight.State.Stage == 1 ? "STAGE 2" : Payload(flight).ToUpperInvariant(), tag, flown);
            panel.Mark(flight, mission.OrbitAltitude);
            if (flight.State.Phase == FlightPhase.Crashed) panel.HeightFoot(null, null, null);
            else panel.HeightFoot(Ascent.Apoapsis(flight), bottom > 0 ? bottom : (double?)null, null);
            panel.Fuel(full > 0 ? flight.State.Propellant[flight.State.Stage] / full : -1, null);
        }

        private static bool Stopping(Mission mission) => !mission.Autopilot && mission.Hands is LaunchHandPilot { Stopping: true };

        /// <summary>High enough that the next burn is the one that rounds out the orbit.</summary>
        private static bool HighEnough(Mission mission, double top) => top > mission.OrbitAltitude * 0.95;

        private static string Kilometers(double meters) => FormattableString.Invariant($"{meters / 1000:F0}");

        private static string Name(Act act) => Controls.Name(act);

        private static string Name(Flight.Flight upper) => upper.State.Stage switch { 0 => "rocket", 1 => "second stage", _ => Payload(upper) };
        /// <summary>What the rocket takes to orbit.</summary>
        private static string Payload(Flight.Flight upper) => upper.Rocket.Crewed ? "capsule" : "satellite";

        /// <summary>When something gets to the station, or null if it isn't on its way there by itself.</summary>
        public static string? OnTheWay(StationPilot? meeting, Flight.Flight flight) => meeting?.LeavesAt is double leaves ? $"Leaving for the station in {InClock(leaves - flight.State.Time)}."
            : meeting?.ArrivesAt is double arrives ? $"At the station in {InClock(arrives - flight.State.Time)}." : null;

        private static string InClock(double seconds)
        {
            int left = Math.Max((int)seconds, 0);
            return left >= 3600 ? $"{left / 3600}:{left / 60 % 60:00}:{left % 60:00}" : $"{left / 60}:{left % 60:00}";
        }

        private string Message(Mission mission, bool counting)
        {
            if (mission.CanComeHome && mission.Flown == MissionHalf.Upper && (mission.CapsuleAlone || mission.Upper.HasShield || mission.Visited || mission.Beside))
            {
                if (OnTheWay(mission.Meeting, mission.Upper) is string when) return when;
                if (!(mission.Home is { Now: WayHome.Step.Wait, BurnsAt: double at })) return "";
                return $"Heading home in {InClock(at - mission.Upper.State.Time)}.";
            }
            string? up = UpperOutcome(mission), down = mission.Booster == null ? null : _booster.Outcome(mission.Booster);
            if (up != null && (down != null || mission.Booster == null))
                return $"{up}{(down == null ? "" : "\nBooster " + char.ToLowerInvariant(down[0]) + down.Substring(1))}\n{Earned(mission)}";
            bool goingUp = mission.Flown == MissionHalf.Upper;
            if ((goingUp ? up : down) is string done) return $"{done}\nPress {Name(Act.Swap)} to fly the {(goingUp ? "booster" : Name(mission.Upper))}.";
            if (mission.Autopilot) return $"The autopilot is flying. Press {Name(Act.Autopilot)} to take over.";
            if (!goingUp) return _booster.Hint(mission.Current, (BoosterHandPilot)mission.Hands);
            if (!mission.Assist || !Settings.Hints.On) return "";
            return mission.Upper.State.Stage switch
            {
                0 => FirstStageHint(mission, counting),
                1 => SecondStageHint(mission),
                _ => $"The {Payload(mission.Upper)} was let go too low, so it will fall back.",
            };
        }

        /// <summary>What the flight brought in, and where to go from here.</summary>
        private string Earned(Mission mission)
        {
            if (_contract == null) return $"Press {Name(Act.TryAgain)} to fly again.";
            LaunchRecord record = CareerGame.Career!.Last!;
            string paid = record.Paid > 0 ? $"{_contract.Customer} paid {Instruments.Dollars(record.Paid)}."
                : mission.SatelliteInOrbit ? $"{_contract.Customer} won't pay: the orbit has to stay between {Kilometers(_contract.Lowest)} and {Kilometers(_contract.Highest)} km."
                : $"{_contract.Customer} still wants it in orbit.";
            string back = record.GivenBack > 0 ? $" The booster gives back {Instruments.Dollars(record.GivenBack)}." : "";
            return $"{paid}{back}\nPress {Name(Act.Leave)} to go back to base{(record.Paid > 0 ? "" : $", or {Name(Act.TryAgain)} to buy another rocket for {Instruments.Dollars(record.Cost)}")}.";
        }

        /// <summary>How the satellite's half ended, or null if it hasn't yet.</summary>
        private static string? UpperOutcome(Mission mission)
        {
            Flight.Flight upper = mission.Upper;
            if (upper.State.Phase == FlightPhase.Crashed)
                return $"The {Name(upper)} crashed: {upper.Events.Last(e => e.Kind == FlightEventKind.Crashed).Detail}.";
            if (mission.CapsuleHome)
            {
                double away = (upper.Body.PointAbove(GroundSite.Splashdown, 0, upper.State.Time) - upper.State.Position).Length;
                return $"{(upper.State.AfloatSince <= upper.State.Time ? "Splashdown" : "Landed")} at {upper.Touch.down * 3.6:F0} km/h, {Instruments.Distance(away)} from the spot.";
            }
            return mission.SatelliteInOrbit
                ? $"{(upper.Rocket.Crewed ? "Capsule" : "Satellite")} in orbit, {Instruments.Distance(Ascent.Periapsis(upper))} up at its lowest and {Instruments.Distance(Ascent.Apoapsis(upper))} at its highest."
                : null;
        }

        private static string FirstStageHint(Mission mission, bool counting)
        {
            Flight.Flight flight = mission.Upper;
            FlightState state = flight.State;
            double top = Ascent.Apoapsis(flight);
            if (state.Phase == FlightPhase.Grounded) return state.EngineOn || counting ? "" : $"Tap {Name(Act.Up)} to launch.";
            if (flight.Parting) return "";
            if (Stopping(mission)) return "The engine stops when the air is thin enough.";
            if (state.EngineOn)
            {
                if (top > Ascent.StagingApoapsis) return $"Press {Name(Act.Down)} to stop the engine.";
                if (state.Propellant[0] < flight.Rocket.Stages[0].Propellant * mission.BoosterReserve)
                    return mission.BoosterReserve == Mission.ReserveToLand ? $"Press {Name(Act.Down)} to stop the engine. The booster needs the rest to get home." : $"Press {Name(Act.Down)} to stop the engine before it runs dry.";
                return $"Stop the engine with {Name(Act.Down)} when the path tops out at 60 km.";
            }
            if (flight.Read().DynamicPressure < Ascent.ThinAir) return $"Press {Name(Act.LetGo)} to let the booster go.";
            return "Wait for the air to thin.";
        }

        private static string SecondStageHint(Mission mission)
        {
            Flight.Flight flight = mission.Upper;
            double top = Ascent.Apoapsis(flight);
            bool inAir = flight.Altitude < flight.Body.Air.Top;
            // It lights by itself.
            if (flight.Parting) return "";
            if (flight.State.EngineOn)
            {
                if (((LaunchHandPilot)mission.Hands).Rounding) return "Rounding out the orbit. The engine stops itself.";
                return top > mission.OrbitAltitude ? $"Press {Name(Act.Down)} to stop the engine." : $"Stop the engine with {Name(Act.Down)} when the path tops out at {Kilometers(mission.OrbitAltitude)} km.";
            }
            if (Ascent.InOrbit(flight)) return $"In orbit. Press {Name(Act.LetGo)} to let the {Payload(flight)} go.";
            if (flight.State.Propellant[1] <= 0) return "Out of propellant before reaching orbit.";
            if (!HighEnough(mission, top)) return $"Tap {Name(Act.Up)} to light the engine.";
            double wait = Ascent.SecondsToRounding(flight);
            if (inAir || wait > 15) return $"Coast to the top. Hold {Name(Act.Faster)} to go faster.";
            return wait > 0 ? $"Get ready to tap {Name(Act.Up)}." : $"Tap {Name(Act.Up)} to round out the orbit.";
        }
    }
}
