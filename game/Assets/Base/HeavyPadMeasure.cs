using System;
using System.Collections;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Launches the heavy lifter from its raised pad, looks at the pad from all sides, and starts again. Saves pictures and quits.</summary>
    public sealed class HeavyPadMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public bool OnThePad, WaterRuns, ClearedTheTower, StoodUpAgain, LostFocus, Passed;
        }

        /// <summary>Seconds since the engines lit.</summary>
        private double? Lit => Rocket.State.Time - Timeline.Start(Rocket);
        private bool Standing => Rocket.State.Phase == FlightPhase.Grounded && Math.Abs(Rocket.FootAltitude) < 0.01;

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Heavy).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
            results.OnThePad = Standing && Built.Pad == LaunchPad.Raised;
            yield return Picture("00 standing");
            yield return From("01 deck", 34, 0.5, -2, -40);
            yield return From("02 tunnel", 60, 0.02, 7, 70);
            yield return From("03 arms", 34, 0.25, 68, -75);
            Flight!.ShowOverlay(false);
            yield return From("04 whole", 175, 0.02, 48, -40);
            yield return From("05 from the first pad", 220, 0.15, 40, 175);
            yield return Press(Key.X);
            while (Flight.Countdown.Left > 0.4) yield return null;
            results.WaterRuns = Flight.View.Effects!.Deluge.Falling;
            yield return From("06 water", 26, 0.3, 1, -40);
            while (Flight.Countdown.Running || !(Lit > 0.6)) yield return null;
            yield return From("07 letting go", 60, 0.15, 14, -40);
            while (Lit < 1.3) yield return null;
            yield return From("08 fuel arm away", 45, 0.3, 58, 130);
            while (Lit < 2.5) yield return null;
            yield return From("09 fire", 150, 0.06, 32, -40);
            while (Rocket.FootAltitude < 60) yield return null;
            yield return From("10 past the tower", 220, 0.04, 40, -40);
            while (Lit < 7) yield return null;
            results.ClearedTheTower = Rocket.State.Phase == FlightPhase.Flying;
            yield return From("11 cloud", 220, 0.25, -60, -40);
            Flight.ShowOverlay(true);
            yield return Press(Key.R);
            yield return Frames(20);
            results.StoodUpAgain = Standing;
            yield return Picture("12 standing again");

            results.LostFocus = LostFocus;
            results.Passed = results.OnThePad && results.WaterRuns && results.ClearedTheTower && results.StoodUpAgain;
            results.Save(SavePath);
            Debug.Log($"Raised pad {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>A picture from somewhere round the rocket. It looks at a height above the rocket's engines, in meters, and the turn is in degrees.</summary>
        private IEnumerator From(string name, double distance, double pitch, double height, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            // The flight moves the camera's middle back every frame, so it's set for as long as the picture takes.
            void Hold()
            {
                chase.Distance = distance;
                chase.Pitch = pitch;
                chase.Yaw = turn * Constants.Degree;
                chase.Focus = height;
            }
            for (int i = 0; i < 2; i++) { Hold(); yield return null; }
            Hold();
            yield return Picture(name);
        }
    }
}
