using System.Collections;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Films the heavy lifter's exhaust from close by on the way up. Saves pictures, times frames and quits.</summary>
    public sealed class ExhaustMeasure : VabRun
    {
        private static readonly double[] Heights = { 150, 3_000, 10_000, 20_000 };

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed CloseBy = new FrameTimer.Speed();
            public bool AllLit, LostFocus, Passed;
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
            yield return Press(Key.X);
            yield return Until("the engines", () => !Flight!.Countdown.Running && Rocket.EnginesLit == 16, 60);
            yield return FlyTo(Built.Time + 1);
            yield return From("00 on the pad", 70, 0.05, 5, 60);
            for (int i = 0; i < Heights.Length; i++)
            {
                while (Rocket.FootAltitude < Heights[i]) yield return null;
                string at = $"{i + 1:00} at {Heights[i] / 1000:00.0} km, ";
                yield return From(at + "bells", 30, -0.1, -5, 200);
                yield return From(at + "whole", 150, 0.1, -20, 200);
                yield return From(at + "below", 60, -0.9, -5, 200);
                if (i > 0) continue;
                // A few in a row show whether the gas moves, and then what less pressure does.
                for (int k = 0; k < 4; k++) yield return From($"01 moving {k}", 45, -0.1, -12, 200);
                Hold(Key.LeftCtrl);
                while (Rocket.State.Throttle > 0.4) yield return null;
                yield return From("01 throttled down", 45, -0.1, -12, 200);
                while (Rocket.EnginesLit > 0) yield return null;
                yield return FlyTo(Built.Time + 0.5);
                Hold(Key.Space);
                while (Rocket.EnginesLit == 0) yield return null;
                for (int k = 0; k < 6; k++)
                {
                    Hold(Key.Space);
                    yield return FlyTo(Built.Time + 0.1);
                    yield return From($"01 lighting {k}", 45, -0.1, -12, 200);
                }
                Hold(Key.Space);
                while (Rocket.State.Throttle < 1) yield return null;
                yield return FlyTo(Built.Time + 1);
                Hold();
                results.AllLit = Rocket.EnginesLit == 16;
                RealTime(true);
                yield return Frames(3);
                var timer = new FrameTimer();
                while (timer.Seconds < 5)
                {
                    Flight!.View.Chase.Distance = 30;
                    yield return null;
                    timer.Tick();
                }
                results.CloseBy = timer.Read();
                RealTime(false);
            }
            results.LostFocus = LostFocus;
            results.Passed = results.AllLit;
            results.Save(SavePath);
            Debug.Log($"Exhaust {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }
    }
}
