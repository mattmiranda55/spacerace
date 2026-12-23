using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;

namespace SpaceRace.Flying
{
    /// <summary>What's on screen for a whole launch: the half being flown, how the other one is doing, and what to do next.</summary>
    public sealed class LaunchPanel
    {
        private const string AssistKeys = "Space  light the engine\nCtrl  stop the engine\nW A S D  steer off the path\n";
        private const string HandKeys = "Space / Ctrl  throttle up / down\nW A S D  swing the nose\n";
        private const string OtherKeys = "P  autopilot on or off\nH  assist on or off\nT  hold to go faster between burns\n" + HandFlight.SharedKeys;

        private readonly BoosterPanel _booster;

        public LaunchPanel(GroundSite pad) { _booster = new BoosterPanel(pad); }

        public void Restart() => _booster.Restart();

        public void DrawMarks(FlightView view, Mission mission, Instruments instruments)
        {
            if (mission.Flown == MissionHalf.Booster) _booster.DrawMarks(view, instruments);
        }

        public void Write(Mission mission, Instruments instruments, string fast)
        {
            bool goingUp = mission.Flown == MissionHalf.Upper;
            string more = $"\n{(goingUp ? "Ascent" : "Landing")} assist  {(mission.Assist ? "on" : "off")}\nAutopilot  {(mission.Autopilot ? "on" : "off")}";
            if (mission.Booster != null) more += "\n\n" + (goingUp ? HowBoosterIs(mission) : HowUpperIs(mission));
            if (goingUp) WriteAscent(mission, instruments, more + fast);
            else _booster.Write(mission.Current, instruments, more + fast);

            string keys = goingUp ? "X  let the next stage go\n" + (mission.Assist ? AssistKeys : HandKeys)
                : mission.Assist ? BoosterFlight.AssistKeys : BoosterFlight.HandKeys;
            instruments.Keys((mission.Booster == null ? "" : $"Tab  fly the {(goingUp ? "booster" : Name(mission.Upper))}\n") + keys + OtherKeys);
            instruments.Message(Message(mission));
        }

        private static void WriteAscent(Mission mission, Instruments instruments, string more)
        {
            Flight.Flight flight = mission.Upper;
            FlightState state = flight.State;
            double top = Ascent.Apoapsis(flight), bottom = Ascent.Periapsis(flight);
            string readouts = "";
            if (flight.Engine != null)
                readouts += $"Engine  {Instruments.Throttle(flight)}{(Stopping(mission) ? ", stopping when the air is thin enough" : "")}\n";
            readouts += $"Path tops out at  {Instruments.Distance(top)}\nPath bottoms out  {(bottom < 0 ? "underground" : "at  " + Instruments.Distance(bottom))}";
            if (flight.Altitude < flight.Body.Air.Top) readouts += $"\nDynamic pressure  {Pressure(flight.Read().DynamicPressure)}";
            if (state.Stage == 1 && !state.EngineOn && HighEnough(top) && !Ascent.InOrbit(flight))
                readouts += FormattableString.Invariant($"\nNext burn in  {Ascent.SecondsToRounding(flight):F0} s");
            float end = instruments.Readouts(flight, readouts + more);
            if (state.Stage == 0)
                instruments.Bar(instruments.Line, end + instruments.Line * 0.5f, state.Propellant[0] / flight.Rocket.Stages[0].Propellant,
                    Mission.BoosterReserve, "Leave what's left of the line for the booster");
        }

        private static string Pressure(double pascals) => pascals < 1_000
            ? FormattableString.Invariant($"{pascals:F0} Pa") : FormattableString.Invariant($"{pascals / 1000:F1} kPa");

        private static bool Stopping(Mission mission) => !mission.Autopilot && mission.Hands is LaunchHandPilot { Stopping: true };

        /// <summary>High enough that the next burn is the one that rounds out the orbit.</summary>
        private static bool HighEnough(double top) => top > Mission.OrbitAltitude * 0.95;

        private static string Name(Flight.Flight upper) => upper.State.Stage switch { 0 => "rocket", 1 => "second stage", _ => "satellite" };

        private string HowBoosterIs(Mission mission)
        {
            Flight.Flight booster = mission.Booster!;
            if (booster.State.Phase == FlightPhase.Flying) return "Booster  " + Doing(booster);
            return $"Booster  {(booster.State.Phase == FlightPhase.Crashed ? "crashed" : "landed")}, {Instruments.Distance(_booster.FromPad(booster))} from the middle of the pad";
        }

        private static string HowUpperIs(Mission mission)
        {
            string name = mission.Upper.State.Stage == 1 ? "Second stage" : "Satellite";
            if (mission.Upper.State.Phase == FlightPhase.Crashed) return $"{name}  crashed";
            return $"{name}  {(Ascent.InOrbit(mission.Upper) ? "in orbit" : Doing(mission.Upper))}";
        }

        private static string Doing(Flight.Flight flight)
        {
            double climbing = Vec3d.Dot(flight.SurfaceVelocity, CelestialBody.Up(flight.State.Position));
            return $"engine {(flight.State.EngineOn ? "on" : "off")}, {Instruments.Distance(flight.Altitude)} up, " +
                FormattableString.Invariant($"{(climbing < 0 ? "falling" : "climbing")} at {Math.Abs(climbing):F0} m/s");
        }

        private string Message(Mission mission)
        {
            string? up = UpperOutcome(mission), down = mission.Booster == null ? null : _booster.Outcome(mission.Booster);
            if (up != null && (down != null || mission.Booster == null))
                return $"{up}{(down == null ? "" : "\nBooster " + char.ToLowerInvariant(down[0]) + down.Substring(1))}\nPress R to fly again.";
            bool goingUp = mission.Flown == MissionHalf.Upper;
            if ((goingUp ? up : down) is string done) return $"{done}\nPress Tab to fly the {(goingUp ? "booster" : Name(mission.Upper))}.";
            if (mission.Autopilot) return "The autopilot is flying. Press P to take over.";
            if (!goingUp) return _booster.Hint(mission.Current, (BoosterHandPilot)mission.Hands);
            if (!mission.Assist) return "";
            return mission.Upper.State.Stage switch
            {
                0 => FirstStageHint(mission),
                1 => SecondStageHint(mission),
                _ => "The satellite was let go too low, so it will fall back. Press R to try again.",
            };
        }

        /// <summary>How the satellite's half ended, or null if it hasn't yet.</summary>
        private static string? UpperOutcome(Mission mission)
        {
            Flight.Flight upper = mission.Upper;
            if (upper.State.Phase == FlightPhase.Crashed)
                return $"The {Name(upper)} crashed: {upper.Events.Last(e => e.Kind == FlightEventKind.Crashed).Detail}.";
            return mission.SatelliteInOrbit
                ? $"Satellite in orbit, {Instruments.Distance(Ascent.Periapsis(upper))} up at its lowest and {Instruments.Distance(Ascent.Apoapsis(upper))} at its highest."
                : null;
        }

        private static string FirstStageHint(Mission mission)
        {
            Flight.Flight flight = mission.Upper;
            FlightState state = flight.State;
            double top = Ascent.Apoapsis(flight);
            if (state.Phase == FlightPhase.Grounded) return state.EngineOn ? "" : "Tap Space to light the engine.";
            if (Stopping(mission)) return "The engine stops when the air is thin enough.";
            if (state.EngineOn)
            {
                if (top > Ascent.StagingApoapsis) return "Press Ctrl to stop the engine.";
                if (state.Propellant[0] < flight.Rocket.Stages[0].Propellant * Mission.BoosterReserve)
                    return "Press Ctrl to stop the engine. The booster needs the rest to get home.";
                return "Stop the engine with Ctrl when the path tops out at 60 km.";
            }
            if (flight.Read().DynamicPressure < Ascent.ThinAir) return "Press X to let the booster go.";
            return "Let the booster go when dynamic pressure is below 800 Pa.";
        }

        private static string SecondStageHint(Mission mission)
        {
            Flight.Flight flight = mission.Upper;
            double top = Ascent.Apoapsis(flight);
            bool inAir = flight.Altitude < flight.Body.Air.Top;
            if (flight.State.EngineOn)
            {
                if (((LaunchHandPilot)mission.Hands).Rounding(flight)) return "Rounding out the orbit. The engine stops itself.";
                return top > Mission.OrbitAltitude ? "Press Ctrl to stop the engine." : "Stop the engine with Ctrl when the path tops out at 100 km.";
            }
            if (Ascent.InOrbit(flight)) return "In orbit. Press X to let the satellite go.";
            if (flight.State.Propellant[1] <= 0) return "Out of propellant before reaching orbit. Press R to try again.";
            if (!HighEnough(top)) return "Tap Space to light the engine.";
            double wait = Ascent.SecondsToRounding(flight);
            if (inAir || wait > 15) return "Coast to the top. Hold T to go faster.";
            return wait > 0 ? "Get ready to tap Space." : "Tap Space to round out the orbit.";
        }
    }
}
