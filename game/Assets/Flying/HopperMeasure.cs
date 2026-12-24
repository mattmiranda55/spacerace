using System.Collections;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Flies the hopper by pressing keys on a pretend keyboard: once in real time to time the frames, then once
    /// quickly, and 1 km out, to save pictures along the way. Quits when it's done.
    /// </summary>
    public sealed class HopperMeasure : MeasureRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Timing = new FrameTimer.Speed();
            public string Landing = "";
            /// <summary>Frames looked at for overlay shapes that go missing, and how many times one did.</summary>
            public int OverlayFrames, OverlayBlinks;
            /// <summary>The overlay is hidden for one frame on purpose at the end of each look, to show the check would notice.</summary>
            public bool CaughtPlanted = true;
            public bool LostFocus;
            public bool Passed;
        }

        private static (double seconds, Key[] keys)[] Script(double secondsForward) => new[]
        {
            (1, new Key[0]),
            (5, new[] { Key.Space }),
            (4, new[] { Key.Space, Key.D }),
            (secondsForward, new[] { Key.W }),
            (3, new Key[0]),
        };

        private HopperFlight _hopper = null!;

        public void Begin(HopperFlight hopper, string path)
        {
            _hopper = hopper;
            base.Begin(hopper, path);
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;

            var results = new Results();
            var timer = new FrameTimer();
            RealTime(true);
            foreach (var _ in Fly(Script(4))) { yield return null; timer.Tick(); }
            results.Timing = timer.Read();
            results.Landing = LastEvent();
            results.Passed = _hopper.Flight.State.Phase == FlightPhase.Grounded;

            yield return LookForBlinks(false, results);
            yield return LookForBlinks(true, results);
            results.Passed &= results.OverlayBlinks == 0 && results.CaughtPlanted;

            RealTime(false);
            yield return Press(Key.R);
            int step = -1;
            foreach (int now in Fly(Script(70)))
            {
                if (now != step && step >= 0) yield return Picture($"{step}");
                step = now;
                yield return null;
            }
            yield return Picture("landed");
            yield return Press(Key.H);
            yield return Picture("assist off");
            yield return Press(Key.H);

            results.LostFocus = LostFocus;
            results.Save(SavePath);
            Debug.Log($"Hopper flight {(results.Passed ? "landed" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <param name="paced">In step with the screen, or as fast as it goes.</param>
        private IEnumerator LookForBlinks(bool paced, Results results)
        {
            RealTime(true);
            RunInfo.PaceToScreen(paced);
            yield return Press(Key.R);
            var watch = new OverlayWatch(System.IO.Path.ChangeExtension(SavePath, null) + (paced ? " paced" : " flat out"));
            Hold(Key.Space);
            for (float t = 0; t < 8; t += Time.unscaledDeltaTime)
            {
                yield return new WaitForEndOfFrame();
                watch.Keep();
                yield return null;
            }
            results.OverlayFrames += watch.Frames;
            results.OverlayBlinks += watch.Blinks;
            for (int i = 0; i < 9; i++)
            {
                _hopper.ShowOverlay(i != 4);
                yield return new WaitForEndOfFrame();
                watch.Keep();
                yield return null;
            }
            results.CaughtPlanted &= watch.BlinkedIn == (1 << OverlayWatch.AreaCount) - 1;
            Hold();
        }

        /// <summary>Holds the script's keys down, then Ctrl until it's on the ground. Gives the step it's on, once a frame.</summary>
        private IEnumerable<int> Fly((double seconds, Key[] keys)[] script)
        {
            for (int i = 0; i < script.Length; i++)
            {
                Hold(script[i].keys);
                for (double t = 0; t < script[i].seconds; t += Time.deltaTime) yield return i;
            }
            Hold(Key.LeftCtrl);
            for (double t = 0; t < 60 && _hopper.Flight.State.Phase == FlightPhase.Flying; t += Time.deltaTime) yield return script.Length;
            Hold();
            yield return script.Length;
        }
    }
}
