using System.Collections;
using System.Collections.Generic;
using System.IO;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Flies the hopper by pressing keys on a pretend keyboard: once in real time to time the frames, then once
    /// quickly, and 1 km out, to save pictures along the way. Quits when it's done.
    /// </summary>
    public sealed class HopperMeasure : MonoBehaviour
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Timing = new FrameTimer.Speed();
            public string Landing = "";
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
        private Keyboard _keyboard = null!;
        private string _path = "";
        private bool _lostFocus;

        public void Begin(HopperFlight hopper, string path)
        {
            _hopper = hopper;
            _path = path;
            _keyboard = InputSystem.AddDevice<Keyboard>("Pretend keyboard");
            _hopper.OnlyKeyboard = _keyboard;
            // Otherwise clicking another window lets go of every key.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.focusChanged += focused => _lostFocus |= !focused;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;

            var results = new Results();
            var timer = new FrameTimer();
            foreach (var _ in Fly(Script(4))) { yield return null; timer.Tick(); }
            results.Timing = timer.Read();
            FlightEvent last = _hopper.Flight.Events[_hopper.Flight.Events.Count - 1];
            results.Landing = $"{last.Kind}: {last.Detail}";
            results.Passed = _hopper.Flight.State.Phase == FlightPhase.Grounded;

            Time.captureDeltaTime = 1 / 30f;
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

            results.LostFocus = _lostFocus;
            results.Save(_path);
            Debug.Log($"Hopper flight {(results.Passed ? "landed" : "FAILED")}: {_path}");
            Application.Quit(results.Passed ? 0 : 1);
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

        private void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            Hold();
            yield return null;
            yield return null;
        }

        private IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes($"{Path.ChangeExtension(_path, null)} {name}.png", picture.EncodeToPNG());
            Destroy(picture);
        }
    }
}
