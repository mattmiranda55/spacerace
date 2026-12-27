using System;
using System.Collections;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Takes the heavy lifter through the VAB, launches it and stages it while its engines burn. Saves pictures, times frames and quits.</summary>
    public sealed class HeavyMeasure : VabRun
    {
        /// <summary>The share of the booster's propellant left when the ship goes.</summary>
        private const double Kept = 0.17;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed InTheVab = new FrameTimer.Speed(), LiftOff = new FrameTimer.Speed(), Staging = new FrameTimer.Speed();
            public double Height, Triangles, TippedAtMost, Apart;
            public bool FromPractice, OnThePad, LiftedOff, LitInTheRing, ShipParted, PanelsOut, LostFocus, Passed;
        }

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return Picture("00 practice");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Heavy).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            results.FromPractice = Rocket.State.Phase == FlightPhase.Grounded && Rocket.Built.Height > 100;
            yield return Press(Key.B);
            yield return Until("the title", () => FindAnyObjectByType<TitleScreen>() != null && !LoadingScreen.Covering);
            yield return Frames(30);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return AtVab();
            Shop.Open(CraftFile.FromDesign(CareerGame.Parts.Design(RocketPlan.Heavy), CareerGame.Parts, 3));
            yield return Frames(200);
            results.Triangles = FindObjectsByType<MeshFilter>().Where(mesh => mesh.GetComponentInParent<Canvas>() == null).Sum(mesh => (double)mesh.sharedMesh.triangles.Length / 3);
            yield return Picture("01 in the VAB");
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            yield return Timed(timer, () => timer.Seconds > 3);
            results.InTheVab = timer.Read();
            RealTime(false);
            yield return ToThePad();
            results.Height = Built.Rocket.Built.Height;
            results.OnThePad = Rocket.State.Phase == FlightPhase.Grounded && Math.Abs(Rocket.FootAltitude) < 0.01;
            yield return Picture("02 on the pad");
            RealTime(true);
            yield return Frames(3);
            yield return Press(Key.X);
            timer = new FrameTimer();
            yield return Timed(timer, () => !Flight!.Countdown.Running && Built.Time > 7);
            results.LiftOff = timer.Read();
            results.LiftedOff = Rocket.FootAltitude > 5 && Rocket.EnginesLit == 16;
            yield return Picture("03 lifting off");
            RealTime(false);
            yield return FlyTo(Built.Time + 40);
            yield return Picture("04 climbing");
            while (Rocket.State.Propellant[0] > Rocket.Built.FullTank(0) * Kept) yield return null;
            RealTime(true);
            Vec3d way = Rocket.Nose;
            yield return Press(Key.X);
            timer = new FrameTimer();
            double pressed = Built.Time;
            yield return Timed(timer, () => Built.Time > pressed + 0.6);
            results.LitInTheRing = Rocket.HotStaging && Rocket.EnginesLit == 4 + 6 && Built.Pieces.Count == 0;
            yield return Picture("05 lit in the ring");
            // The first frame after a picture is slow because of the picture.
            yield return Frames(2);
            yield return Timed(timer, () => Built.Time > pressed + 2.4);
            yield return Picture("06 letting go");
            yield return Frames(2);
            yield return Timed(timer, () => Built.Time > pressed + 5);
            results.Staging = timer.Read();
            BuiltFlight booster = Built.Pieces.Single();
            results.TippedAtMost = Vec3d.Angle(way, Rocket.Nose) / Constants.Degree;
            results.Apart = (Rocket.State.Position - booster.State.Position).Length;
            results.ShipParted = Rocket.EnginesLit == 4 && booster.EnginesLit == 0 && results.TippedAtMost < 10;
            yield return Press(Key.Tab);
            yield return Press(Key.F);
            yield return FlyTo(Built.Time + 2);
            results.PanelsOut = booster.State.GridFinsOut;
            yield return Picture("07 brake panels out");

            results.LostFocus = LostFocus;
            results.Passed = results.FromPractice && results.OnThePad && results.LiftedOff && results.LitInTheRing && results.ShipParted && results.PanelsOut;
            results.Save(SavePath);
            Debug.Log($"Heavy lifter {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        private static IEnumerator Timed(FrameTimer timer, Func<bool> done)
        {
            while (!done())
            {
                yield return null;
                timer.Tick();
            }
        }
    }
}
