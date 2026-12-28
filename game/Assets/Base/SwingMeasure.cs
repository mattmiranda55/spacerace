using System;
using System.Collections;
using System.IO;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>
    /// Films the heavy lifter's engines swinging, with a camera bolted to the rocket: the check on the pad, steering on the way up, and
    /// turning its booster round. With -ship, only the ship's own engines after staging. Every film is a folder of pictures, 60 for each second. Times frames in between and quits.
    /// </summary>
    public sealed class SwingMeasure : VabRun
    {
        private const float Pace = 1 / 60f;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Steering = new FrameTimer.Speed();
            /// <summary>Degrees.</summary>
            public double MostOnTheWayUp, MostTurningRound, MostOnTheShip;
            public bool LostFocus, Passed;
        }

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
            Flight!.ShowOverlay(false);
            if (Environment.GetCommandLineArgs().Contains("-ship"))
            {
                yield return FilmShip(results);
                yield break;
            }

            Hold(Key.X);
            yield return null;
            Hold();
            yield return Film("1 check from below", () => Flight.Countdown.Left > Countdown.Final - 0.5, () => Look(11, -0.75, 1.5, 60));
            yield return Press(Key.R);
            yield return Frames(5);
            Hold(Key.X);
            yield return null;
            Hold();
            yield return Film("2 check from the deck", () => Flight.Countdown.Left > Countdown.Final - 0.5, () => Look(21, 0.2, 3, 98));
            Flight.View.Chase.Eyes = null;
            while (Flight.Countdown.Running) yield return null;
            yield return FlyTo(24.5);
            yield return Film("3 steering", () => Built.Time < 31, () => { Steer(); Note(ref results.MostOnTheWayUp); Look(38, -0.12, -4, 200); });
            yield return Film("4 steering, whole exhaust", () => Built.Time < 38, () => { Steer(); Note(ref results.MostOnTheWayUp); Look(150, 0, -25, 200); });
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 5)
            {
                Steer();
                Look(38, -0.12, -4, 200);
                yield return null;
                timer.Tick();
            }
            results.Steering = timer.Read();
            RealTime(false);
            Hold();
            while (Rocket.State.Propellant[0] > Rocket.Built.FullTank(0) * 0.3) yield return null;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return Press(Key.Tab);
            Hold(Key.Space);
            double from = Built.Time;
            yield return Film("5 turning round", () => Built.Time < from + 12, () => { Note(ref results.MostTurningRound); Look(45, -0.1, 2, 200); });

            Finish(results, results.MostOnTheWayUp > 2 && results.MostTurningRound > 2);
        }

        /// <summary>Lifts off, drops the booster early, and steers the ship seen from below and close by.</summary>
        private IEnumerator FilmShip(Results results)
        {
            Hold(Key.X);
            yield return null;
            Hold();
            while (Flight!.Countdown.Running) yield return null;
            while (Rocket.State.Propellant[0] > Rocket.Built.FullTank(0) * 0.3) yield return null;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            double from = Built.Time;
            yield return Film("1 from below", () => Built.Time < from + 7, () => { Steer(); Note(ref results.MostOnTheShip); Look(17, -0.75, 0.5, 200); });
            yield return Film("2 whole exhaust", () => Built.Time < from + 14, () => { Steer(); Note(ref results.MostOnTheShip); Look(75, -0.1, -8, 200); });
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 5)
            {
                Steer();
                Look(17, -0.75, 0.5, 200);
                yield return null;
                timer.Tick();
            }
            results.Steering = timer.Read();
            Finish(results, results.MostOnTheShip > 2);
        }

        private void Finish(Results results, bool passed)
        {
            results.LostFocus = LostFocus;
            results.Passed = passed;
            results.Save(SavePath);
            Debug.Log($"Swinging {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>One way, the other way, and let go.</summary>
        private void Steer()
        {
            double t = Built.Time % 7;
            if (t > 4 && t < 5.5) Hold(Key.D);
            else if (t > 5.5 || t < 0.5) Hold(Key.A);
            else if (t > 1.5 && t < 2.5) Hold(Key.W);
            else Hold();
        }

        private void Note(ref double most)
        {
            most = Math.Max(most, Math.Asin(Built.Current.SwingOf(LowestEngines).Length) / Constants.Degree);
        }

        /// <summary>The lowest part with engines that's still on, by its number.</summary>
        private int LowestEngines
        {
            get
            {
                BuiltFlight flown = Built.Current;
                return Enumerable.Range(0, flown.Built.Parts.Count).First(part => flown.Built.Parts[part].Spec.Engine != null && flown.Has(part));
            }
        }

        /// <summary>Bolts the camera to the rocket. It looks at a height above the engines' mouths, from so many meters and up or down from there.</summary>
        private void Look(double distance, double pitch, double height, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            Quatd way = Quatd.FromAxisAngle(Vec3d.UnitY, turn * Constants.Degree) * Quatd.FromAxisAngle(Vec3d.UnitX, -pitch);
            chase.Eyes = (new Vec3d(0, Built.Current.Built.Parts[LowestEngines].Pose.At.Y + height, 0) + way.Rotate(new Vec3d(0, 0, distance)), way);
        }

        private IEnumerator Film(string name, Func<bool> on, Action aim)
        {
            string folder = $"{Path.ChangeExtension(SavePath, null)} {name}";
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            aim();
            yield return null;
            Time.captureDeltaTime = Pace;
            for (int i = 0; on(); i++)
            {
                aim();
                yield return new WaitForEndOfFrame();
                Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"{folder}/{i:0000}.jpg", picture.EncodeToJPG(92));
                Destroy(picture);
                yield return null;
            }
            RealTime(false);
        }
    }
}
