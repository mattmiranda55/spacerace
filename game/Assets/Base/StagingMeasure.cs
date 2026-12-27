using System;
using System.Collections;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Flies one rocket that hot stages and one whose nose opens for its upper stage, and lets their boosters go. Saves pictures, times both and quits.</summary>
    public sealed class StagingMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Ring = new FrameTimer.Speed(), Jaws = new FrameTimer.Speed();
            public double RingApart, JawsApart;
            public bool LitInTheRing, RingLetGo, BoosterOff, NoseOpenFirst, ThrownOut, LitOutside, LostFocus, Passed;
        }

        private const double StageAbove = 40_000;

        private readonly Results _results = new Results();

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return AtVab();
            Shop.Open(new Craft("Hot", VabFlightMeasure.Stacked("cluster_sl_16", "tank_long_16", "tank_long_16", "tank_medium_16", "hot_ring_16", "engine_vac_16", "tank_medium_16", "guidance_16", "nose_blunt_16")));
            yield return Frames(30);
            yield return Picture("01 ring in the VAB");
            yield return HotRing();
            yield return Press(Key.Escape);
            yield return Frames(20);
            yield return Click("Back to the VAB");
            yield return AtVab();
            Shop.Open(CraftFile.FromDesign(CareerGame.Parts.Design("OR-2"), CareerGame.Parts, 3));
            yield return Jaws();

            _results.LostFocus = LostFocus;
            _results.Passed = typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus").All(check => (bool)check.GetValue(_results));
            _results.Save(SavePath);
            Debug.Log($"Staging {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        /// <summary>Straight up to thin air, with the first stage still burning.</summary>
        private IEnumerator Climb()
        {
            yield return Frames(30);
            yield return ToThePad();
            yield return Press(Key.X);
            while (Flight!.Countdown.Running) yield return null;
            while (Rocket.Altitude < StageAbove && Rocket.State.EngineOn) yield return null;
            RealTime(true);
            yield return Frames(30);
        }

        private IEnumerator HotRing()
        {
            yield return Climb();
            yield return Press(Key.X);
            double from = Built.Time;
            yield return FlyTo(from + 0.25);
            _results.LitInTheRing = Rocket.HotStaging && Rocket.Burns(0) && Built.Pieces.Count == 0;
            yield return Picture("02 lit in the ring");
            yield return FlyTo(from + 0.8);
            yield return Picture("03 out of the ring");
            var timer = new FrameTimer();
            yield return Timed(timer, from + 1.25);
            _results.RingLetGo = Built.Pieces.Count == 1 && Rocket.Burning && !Built.Pieces[0].Burning;
            yield return Picture("04 let go");
            yield return Timed(timer, from + 2);
            yield return Picture("05 pushed away");
            yield return Timed(timer, from + 4);
            _results.RingApart = Apart();
            _results.BoosterOff = _results.RingApart > 10;
            yield return Picture("06 well away");
            _results.Ring = timer.Read();
            RealTime(false);
        }

        private IEnumerator Jaws()
        {
            yield return Climb();
            yield return Press(Key.X);
            double from = Built.Time;
            yield return FlyTo(from + 0.6);
            _results.NoseOpenFirst = Built.Pieces.Count == 0 && !Rocket.Burning && Rocket.State.JawsOpenedAt <= Built.Time;
            yield return Picture("07 nose opening");
            var timer = new FrameTimer();
            yield return Timed(timer, from + 2);
            _results.ThrownOut = Built.Pieces.Count == 1 && !Rocket.Burning;
            yield return Picture("08 on its way out");
            yield return Timed(timer, from + 3.2);
            yield return Picture("09 out");
            while (!Rocket.Burning && Built.Time < from + 10) yield return null;
            _results.LitOutside = Rocket.Burning && Built.Time > from + 3;
            yield return Timed(timer, Built.Time + 0.4);
            yield return Picture("10 lit");
            yield return Timed(timer, from + 7);
            _results.JawsApart = Apart();
            yield return Picture("11 nose shutting");
            _results.Jaws = timer.Read();
            RealTime(false);
        }

        private double Apart() => Built.Pieces.Count == 0 ? 0 : (Rocket.State.Position - Built.Pieces[0].State.Position).Length;

        private IEnumerator Timed(FrameTimer timer, double until)
        {
            yield return Frames(3);
            while (Built.Time < until)
            {
                yield return null;
                timer.Tick();
            }
        }
    }
}
