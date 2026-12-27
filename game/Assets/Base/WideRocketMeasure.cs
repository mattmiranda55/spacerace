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
    /// <summary>Takes the medium launcher through the VAB and flies it until its satellites are out. Saves pictures, times frames and quits.</summary>
    public sealed class WideRocketMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed InTheVab = new FrameTimer.Speed(), LiftOff = new FrameTimer.Speed();
            public double Height, NoseOpen, Triangles;
            public bool OnThePad, LiftedOff, StageParted, NoseStayedOn, SatellitesOut, LostFocus, Passed;
        }

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return AtVab();
            Shop.Open(CraftFile.FromDesign(CareerGame.Parts.Design(RocketPlan.Medium), CareerGame.Parts, 3));
            yield return Frames(200);
            results.Triangles = FindObjectsByType<MeshFilter>().Where(mesh => mesh.GetComponentInParent<Canvas>() == null).Sum(mesh => (double)mesh.sharedMesh.triangles.Length / 3);
            yield return Picture("01 in the VAB");
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            for (float t = 0; t < 4; t += Time.unscaledDeltaTime)
            {
                yield return null;
                timer.Tick();
            }
            results.InTheVab = timer.Read();
            RealTime(false);
            yield return ClickWithMouse("Split rocket");
            yield return Frames(200);
            yield return Picture("02 split apart");
            yield return ClickWithMouse("Icon stack");
            yield return ToThePad();
            results.Height = Built.Rocket.Built.Height;
            results.OnThePad = Rocket.State.Phase == FlightPhase.Grounded && Math.Abs(Rocket.FootAltitude) < 0.01;
            yield return Picture("03 on the pad");
            RealTime(true);
            yield return Frames(3);
            yield return Press(Key.X);
            timer = new FrameTimer();
            while (Flight!.Countdown.Running || Built.Time < 8)
            {
                yield return null;
                timer.Tick();
            }
            results.LiftOff = timer.Read();
            yield return Picture("04 lifting off");
            results.LiftedOff = Rocket.FootAltitude > 5 && Rocket.EnginesLit == 9;
            RealTime(false);
            while (Rocket.State.EngineOn) yield return null;
            yield return FlyTo(Built.Time + 5);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 1.2);
            BuiltFlight booster = Built.Pieces.Single();
            bool dark = Rocket.EnginesLit == 0;
            results.NoseOpen = JawsSpec.Openness(booster.State.Time - booster.State.JawsOpenedAt);
            results.NoseStayedOn = booster.Built.Parts.Where((part, i) => part.Spec.Shell != null && booster.State.Shells[i]).Count() == 1;
            yield return FlyTo(Built.Time + 2.6);
            // It only lights once it's out of the nose.
            results.StageParted = dark && Rocket.EnginesLit == 1;
            yield return Picture("05 out of the open nose");
            yield return FlyTo(Built.Time + 8);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 2);
            results.SatellitesOut = Built.Pieces.Count == 2;
            yield return Picture("06 satellites let go");

            results.LostFocus = LostFocus;
            results.Passed = results.OnThePad && results.LiftedOff && results.StageParted && results.NoseStayedOn && results.NoseOpen > 0.9 && results.SatellitesOut;
            results.Save(SavePath);
            Debug.Log($"Medium launcher {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }
    }
}
