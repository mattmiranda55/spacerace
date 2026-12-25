using System;
using System.Collections;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Flies whole launches by pressing keys, swapping to whichever half is busy: once quickly to save pictures, then
    /// again with lift-off, the halves parting and the landing in real time to time the frames. Quits when it's done.
    /// </summary>
    public sealed class LaunchMeasure : MeasureRun
    {
        private sealed class Flown
        {
            public string Upper = "", Booster = "";
            public double LowestKm, HighestKm, BoosterFromPad, Seconds;
            public bool Worked;
        }

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed LiftOff = new FrameTimer.Speed(), Parting = new FrameTimer.Speed(), Landing = new FrameTimer.Speed();
            public Flown WithPictures = new Flown(), Timed = new Flown();
            public double EngineSoundLevel;
            public bool WentFaster, KeysWork, LostFocus, Passed;
        }

        private const double DecideEvery = 0.25, TimedLiftOff = 15, TimedAfterParting = 12, LandingFrom = 6_000, OnThePad = 7, TooLong = 700;
        /// <summary>The booster's burn home is over by now, in seconds after lift-off, so the other half gets a turn.</summary>
        private const double BoosterBusyUntil = 135;

        private LaunchFlight _launch = null!;
        private BoosterPlayer _boosterPlayer = new BoosterPlayer();
        private double _decideAt;

        private Mission Mission => _launch.Mission!;

        public void Begin(LaunchFlight launch, string path)
        {
            _launch = launch;
            base.Begin(launch, path);
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            var results = new Results();

            RealTime(false);
            yield return Press(Key.R);
            Restart();
            var pictures = new Queue<(string name, Func<bool> now)>(new (string, Func<bool>)[]
            {
                ("01 on the pad", () => true),
                ("02 water first", () => _launch.Countdown.Left < 0.3),
                ("03 engines lit", () => Mission.Time > 2),
                ("04 lifting off", () => Mission.Time > 6),
                ("05 leaning over", () => Mission.Time > 45),
                // The air is so thin by then for the medium launcher that it stops at once.
                ("06 stopping", () => Mission.Hands is LaunchHandPilot { Stopping: true } || !Mission.Upper.State.EngineOn),
                ("07 coasting", () => !Mission.Upper.State.EngineOn && Mission.Upper.Read().DynamicPressure < 1_500),
                ("08 parted", () => Mission.Booster != null && Mission.Booster.State.Time > Parted + 1.5),
                ("09 flying the booster", () => Mission.Flown == MissionHalf.Booster && Mission.Booster!.State.EngineOn && Mission.Time > Parted + 9),
                ("10 back on the second stage", () => Mission.Flown == MissionHalf.Upper && Mission.Time > BoosterBusyUntil + 2),
                ("11 rounding out", () => Mission.Upper.State.Stage == 1 && Mission.Upper.State.EngineOn && Mission.Upper.Altitude > 95_000),
                ("12 in orbit", () => Ascent.InOrbit(Mission.Upper) && !Mission.Upper.State.EngineOn),
                ("13 booster falling", () => Mission.Flown == MissionHalf.Booster && Mission.Time > BoosterBusyUntil && Mission.Booster!.Altitude < 5_000),
                ("14 landing burn", () => Mission.Booster!.FootAltitude < 150),
                ("15 touching down", () => Mission.Booster!.FootAltitude < 4),
            });
            while (!Over())
            {
                Play();
                double before = Mission.Time;
                if (pictures.Count > 0 && pictures.Peek().now()) yield return Picture(pictures.Dequeue().name);
                yield return null;
                results.WentFaster |= Mission.Time - before > 0.15;
            }
            Hold();
            yield return null;
            yield return Picture("16 over");
            results.WithPictures = HowItWent();

            _launch.StartOver();
            yield return Press(Key.H);
            bool assistOff = !Mission.Assist;
            yield return Press(Key.H);
            bool assistOn = Mission.Assist;
            yield return Press(Key.P);
            results.KeysWork = assistOff && assistOn && Mission.Autopilot && pictures.Count == 0;
            while (Mission.Time < 20) yield return null;
            results.KeysWork &= Mission.Upper.State.EngineOn && Mission.Upper.Altitude > 100;
            yield return Picture("17 autopilot");

            // R and not StartOver, because a key already down when a flight starts doesn't light the engine.
            yield return Press(Key.R);
            Restart();
            yield return Timed(() => Mission.Time < TimedLiftOff, speed => results.LiftOff = speed);
            // Unity's first two readings of a sound are always 0.
            for (int i = 0; i < 20; i++)
            {
                Play();
                results.EngineSoundLevel = Math.Max(results.EngineSoundLevel, _launch.Sounds.EngineLevel() / SettingsAtWork.Whisper);
                yield return null;
            }
            while (Mission.Upper.State.EngineOn || Mission.Upper.Read().DynamicPressure > Ascent.ThinAir * 1.2) { Play(); yield return null; }
            yield return Timed(() => Mission.Booster == null || Mission.Time < Parted + TimedAfterParting, speed => results.Parting = speed);
            while (!Over() && (Mission.Booster!.Altitude > LandingFrom || Mission.Time < BoosterBusyUntil)) { Play(); yield return null; }
            yield return Timed(() => !Over(), speed => results.Landing = speed);
            Hold();
            results.Timed = HowItWent();

            results.LostFocus = LostFocus;
            results.Passed = results.WithPictures.Worked && results.Timed.Worked && results.WentFaster && results.KeysWork && results.EngineSoundLevel > 0.01;
            results.Save(SavePath);
            Debug.Log($"Launch {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>When the booster was let go.</summary>
        private double Parted { get; set; }

        private void Restart()
        {
            _decideAt = 0;
            _boosterPlayer = new BoosterPlayer();
            Parted = double.PositiveInfinity;
        }

        private IEnumerator Timed(Func<bool> going, Action<FrameTimer.Speed> done)
        {
            RealTime(true);
            // The first two frames still have what came before in them.
            for (int i = 0; i < 2; i++) { Play(); yield return null; }
            var timer = new FrameTimer();
            while (going()) { Play(); yield return null; timer.Tick(); }
            done(timer.Read());
            RealTime(false);
        }

        private bool Over()
        {
            bool upperDone = Mission.SatelliteInOrbit || Mission.Upper.State.Phase == FlightPhase.Crashed;
            return upperDone && Mission.Booster?.State.Phase != FlightPhase.Flying;
        }

        /// <summary>Four times a second, looks at the readouts and picks which keys to hold.</summary>
        private void Play()
        {
            if (Mission.Time > TooLong) throw new InvalidOperationException($"The launch still wasn't over after {TooLong} s.");
            if (Mission.Booster != null && double.IsInfinity(Parted)) Parted = Mission.Time;
            if (Mission.Time < _decideAt) return;
            _decideAt = Mission.Time + DecideEvery;
            bool boosterBusy = Mission.Booster != null && (Mission.SatelliteInOrbit || Mission.Time < BoosterBusyUntil);
            if (boosterBusy != (Mission.Flown == MissionHalf.Booster)) Hold(Key.Tab);
            else if (Mission.Hands is BoosterHandPilot landing) Hold(_boosterPlayer.Keys(Mission.Current, landing, _launch.View.Chase.Yaw));
            else if (GoUp(Mission) is Key key) Hold(key);
            else Hold();
        }

        private static Key? GoUp(Mission mission)
        {
            Flight.Flight f = mission.Upper;
            FlightState s = f.State;
            double top = Ascent.Apoapsis(f);
            bool inAir = f.Altitude < f.Body.Air.Top, inOrbit = Ascent.InOrbit(f);
            if (s.EngineOn)
                return !inOrbit && mission.Hands is LaunchHandPilot { Rounding: false } && top > (s.Stage == 0 ? Ascent.StagingApoapsis : mission.OrbitAltitude) ? Key.LeftCtrl : (Key?)null;
            if (s.Phase == FlightPhase.Grounded) return Key.Space;
            if (s.Stage == 0) return f.Read().DynamicPressure < Ascent.ThinAir ? Key.X : (Key?)null;
            if (inOrbit) return Key.X;
            bool light = inAir ? top < mission.OrbitAltitude * 0.98 : Ascent.SecondsToRounding(f) <= 0;
            return light ? Key.Space : Key.T;
        }

        private Flown HowItWent()
        {
            Flight.Flight upper = Mission.Upper, booster = Mission.Booster!;
            double fromPad = BoosterPlayer.ToPad(booster).Length;
            return new Flown
            {
                Upper = Mission.SatelliteInOrbit ? "Satellite in orbit" : Last(upper), Booster = Last(booster),
                LowestKm = Ascent.Periapsis(upper) / 1000, HighestKm = Ascent.Apoapsis(upper) / 1000,
                BoosterFromPad = fromPad, Seconds = Mission.Time,
                Worked = Mission.SatelliteInOrbit && Mission.BoosterLanded && fromPad < OnThePad,
            };
        }
    }
}
