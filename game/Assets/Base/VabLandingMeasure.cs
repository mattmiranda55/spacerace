using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Flies a stock rocket from the VAB with the assist on, lets its booster go, swaps to it, lands it and swaps back. Saves pictures, times the landing and quits.</summary>
    public sealed class VabLandingMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed LiftOff = new FrameTimer.Speed(), Landing = new FrameTimer.Speed();
            public double WorstLean, FromPad, PeriapsisKm, ApoapsisKm;
            public string Landed = "";
            public bool AssistOn, StayedUp, Waited, Parted, Swapped, OnThePad, RocketInOrbit, SwappedBack, LostFocus, Passed;
        }

        private const double DecideEvery = 0.25, TimedFrom = 1_500;

        private readonly Results _results = new Results();

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return AtVab();
            Shop.Open(Dart(false));
            yield return Frames(30);
            yield return Picture("01 no fins");
            Shop.Open(Dart(true));
            yield return Frames(30);
            yield return Picture("02 six fins");
            Shop.Open(CraftFile.FromDesign(CareerGame.Parts.Design("OR-1"), CareerGame.Parts, 3));
            yield return Frames(30);
            yield return Picture("03 stock");
            yield return ToThePad();
            _results.AssistOn = Built.Assist;
            yield return GoUp();
            yield return ComeHome();
            yield return GoBack();

            _results.LostFocus = LostFocus;
            _results.Passed = typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus").All(check => (bool)check.GetValue(_results));
            _results.Save(SavePath);
            Debug.Log($"VAB landing {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        private IEnumerator GoUp()
        {
            RealTime(true);
            yield return Frames(30);
            yield return Press(Key.X);
            while (Flight!.Countdown.Running) yield return null;
            var timer = new FrameTimer();
            double lit = Built.Time;
            while (Built.Time < lit + 5)
            {
                yield return null;
                timer.Tick();
            }
            _results.LiftOff = timer.Read();
            RealTime(false);
            // Hard over. Without the assist this tumbles it.
            Hold(Key.D);
            while (Built.Time < lit + 12) yield return Watch();
            yield return Picture("04 stick hard over");
            Hold();
            while (Ascent.Apoapsis(Rocket) < 80_000 && Rocket.State.EngineOn) yield return Watch();
            Hold(Key.LeftCtrl);
            while (Rocket.State.EngineOn)
            {
                if (!_results.Waited && Built.Hands is BuiltHandPilot { Stopping: true })
                {
                    _results.Waited = true;
                    yield return Picture("05 waiting to stop");
                }
                yield return Watch();
            }
            Hold();
            while (Rocket.Read().DynamicPressure > 1_000) yield return Watch();
            _results.StayedUp = _results.WorstLean < 45;
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + SpaceRace.Flight.Flight.LightsAfter + 0.3);
            _results.Parted = Built.Pieces.Count == 1 && Rocket.Burning;
            yield return Picture("06 booster let go");
        }

        /// <summary>One frame, remembering the furthest it leans while the air is thick.</summary>
        private IEnumerator Watch()
        {
            yield return null;
            if (Rocket.Read().DynamicPressure > 1_000) _results.WorstLean = Math.Max(_results.WorstLean, Vec3d.Angle(Rocket.Nose, Rocket.SurfaceVelocity) / Constants.Degree);
        }

        private IEnumerator ComeHome()
        {
            yield return Press(Key.Tab);
            _results.Swapped = Built.Flown == 1 && Flight!.Flight == Built.Pieces[0] && Built.Hands is BoosterHandPilot { LandingAssist: true };
            if (!_results.Swapped) yield break;
            yield return Frames(20);
            yield return Picture("07 swapped");
            BuiltFlight booster = Built.Current;
            var pilot = (BoosterHandPilot)Built.Hands;
            var player = new BoosterPlayer();
            double decideAt = 0, from = Built.Time;
            FrameTimer? timer = null;
            var pictures = new Queue<(string name, Func<bool> now)>(new (string, Func<bool>)[]
            {
                ("08 burning back", () => booster.State.EngineOn && Built.Time > from + 6),
                ("09 falling", () => pilot.ComingDown && booster.Altitude < 15_000),
            });
            while (booster.State.Phase == FlightPhase.Flying)
            {
                if (booster.State.Time >= decideAt)
                {
                    decideAt = booster.State.Time + DecideEvery;
                    Hold(player.Keys(booster, pilot, Flight!.View.Chase.Yaw));
                }
                if (pictures.Count > 0 && pictures.Peek().now()) yield return Picture(pictures.Dequeue().name);
                if (timer == null && pilot.ComingDown && booster.FootAltitude < TimedFrom)
                {
                    RealTime(true);
                    yield return Frames(3);
                    timer = new FrameTimer();
                }
                yield return null;
                timer?.Tick();
            }
            if (timer != null) _results.Landing = timer.Read();
            RealTime(false);
            Hold();
            yield return Frames(10);
            yield return Picture("10 landed");
            _results.Landed = Last(booster);
            _results.FromPad = BoosterPlayer.ToPad(booster).Length;
            _results.OnThePad = booster.State.Phase == FlightPhase.Grounded && _results.FromPad < 10;
        }

        private IEnumerator GoBack()
        {
            double from = Built.Time;
            while (!Ascent.InOrbit(Rocket) && Built.Time < from + 300) yield return null;
            yield return FlyTo(Built.Time + 5);
            _results.RocketInOrbit = Ascent.InOrbit(Rocket);
            _results.PeriapsisKm = Ascent.Periapsis(Rocket) / 1000;
            _results.ApoapsisKm = Ascent.Apoapsis(Rocket) / 1000;
            yield return Press(Key.Tab);
            _results.SwappedBack = Built.Flown == 0 && Flight!.Flight == Rocket;
            yield return Frames(30);
            yield return Picture("11 back with the rocket");
        }

        /// <summary>One engine, a tank and a nose, with fins or without.</summary>
        private static Craft Dart(bool fins)
        {
            List<CraftPart> parts = VabFlightMeasure.Stacked("engine_sl_16", "tank_medium_16", "nose_blunt_16");
            for (int around = 0; fins && around < 360; around += 60)
            {
                Quatd turn = VabFlightMeasure.Out(around);
                VabFlightMeasure.Add(parts, "fin_16", 2, parts[1].Pose.At + new Vec3d(0, 0.1, 0) + turn.Rotate(Fit.Front) * 0.9, turn, 1);
            }
            return new Craft("Dart", parts);
        }
    }
}
