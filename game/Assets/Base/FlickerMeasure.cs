using System.Collections;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Base
{
    /// <summary>Films the heavy lifter on its pad with a still camera and a slowly turning one, to see what flickers. local/blinks.py reads the pictures.</summary>
    public sealed class FlickerMeasure : VabRun
    {
        private const int Pictures = 14;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Near = new FrameTimer.Speed();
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

            foreach (var (view, distance, pitch, height, turn, turns) in new[] { ("still near", 38.0, 0.24, 2.0, -42.0, 0.0), ("still far", 175.0, 0.05, 48.0, -40.0, 0.0), ("turning near", 38.0, 0.24, 2.0, -42.0, 0.033) })
            {
                int at = 0;
                yield return Film(view, 1, () => at < Pictures, () => Aim(distance, pitch, height, turn + turns * at++));
            }
            Aim(38, 0.24, 2, -42);
            yield return TimeFrames(timed => results.Near = timed);
            results.LostFocus = LostFocus;
            results.Passed = true;
            results.Save(SavePath);
            Application.Quit(0);
        }
    }
}
