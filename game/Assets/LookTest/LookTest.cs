using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SpaceRace.LookTest
{
    /// <summary>
    /// The launch site as it's meant to look, standing still. Start the app with -look to walk around it, or with
    /// "-look -measure results.json" to time it and quit.
    /// </summary>
    public sealed class LookTest : MonoBehaviour
    {
        public const string Scene = "LookTest";

        [Serializable]
        public sealed class View
        {
            public string Name = "";
            public Vector3 From, To;
        }

        public sealed class Results : RunInfo
        {
            public sealed class At
            {
                public string View = "";
                public FrameTimer.Speed Timing = new FrameTimer.Speed();
            }

            public bool LostFocus;
            public bool Passed;
            public List<At> Views = new List<At>();
            /// <summary>Graphics chip milliseconds a frame at the first view, with one thing turned off.</summary>
            public Dictionary<string, double?> GpuMsWithout = new Dictionary<string, double?>();
        }

        private const double WarmUp = 1, TimedSeconds = 5, ComparedSeconds = 3;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private ReflectionProbe _mirror = null!;
        [SerializeField] private ScriptableRendererFeature _creases = null!;
        [SerializeField] private Renderer[] _plants = null!;
        [SerializeField] private View[] _views = null!;

        private bool _measuring, _lostFocus;
        private float _yaw, _pitch;

        private void Start()
        {
            DynamicGI.UpdateEnvironment();
            _mirror.RenderProbe();
            Open(_views[0]);
            string? path = RunInfo.PathAfter("-measure");
            if (path != null) StartCoroutine(Measure(path));
        }

        private void OnApplicationFocus(bool focused) => _lostFocus |= !focused;

        private void Open(View view)
        {
            _lens.transform.position = view.From;
            _lens.transform.LookAt(view.To);
            _yaw = _lens.transform.eulerAngles.y;
            _pitch = Mathf.DeltaAngle(0, _lens.transform.eulerAngles.x);
        }

        private void Update()
        {
            if (_measuring) return;
            Keyboard keys = Keyboard.current;
            for (int i = 0; i < _views.Length; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) Open(_views[i]);
            Mouse mouse = Mouse.current;
            if (mouse.leftButton.isPressed)
            {
                Vector2 drag = mouse.delta.ReadValue();
                _yaw += drag.x * 0.12f;
                _pitch = Mathf.Clamp(_pitch - drag.y * 0.12f, -89, 89);
                _lens.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
            }
            float Push(Key more, Key less) => (keys[more].isPressed ? 1 : 0) - (keys[less].isPressed ? 1 : 0);
            var way = new Vector3(Push(Key.D, Key.A), Push(Key.E, Key.Q), Push(Key.W, Key.S));
            _lens.transform.position += _lens.transform.rotation * way * (Time.deltaTime * (keys.leftShiftKey.isPressed ? 40 : 10));
        }

        private void OnGUI()
        {
            if (_measuring) return;
            GUI.Label(new Rect(20, 20, 700, 60), $"Drag to look, W A S D to move, Q and E for down and up, Shift to go faster.\n1 to {_views.Length}: change view.");
        }

        private IEnumerator Measure(string path)
        {
            _measuring = true;
            RunInfo.RunFlatOut();
            RunInfo.PaceToScreen(true);
            var results = new Results();
            yield return Wait(WarmUp);
            _lostFocus = false;
            foreach (View view in _views)
            {
                Open(view);
                yield return Wait(0.5);
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(Path.GetFullPath(path), null) + $" {view.Name}.png");
                yield return Wait(0.5);
                var at = new Results.At { View = view.Name };
                yield return TimeIt(TimedSeconds, speed => at.Timing = speed);
                results.Views.Add(at);
            }

            Open(_views[0]);
            var pipeline = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            int smoothing = pipeline.msaaSampleCount;
            var without = new (string Name, Action<bool> Turn)[]
            {
                ("Nothing", _ => { }),
                ("Shadows", on => _sun.shadows = on ? LightShadows.Soft : LightShadows.None),
                ("Dark creases", _creases.SetActive),
                ("Smooth edges", on => pipeline.msaaSampleCount = on ? smoothing : 1),
                ("Plants", on => { foreach (Renderer plant in _plants) plant.enabled = on; }),
            };
            foreach ((string name, Action<bool> turn) in without)
            {
                turn(false);
                yield return TimeIt(ComparedSeconds, speed => results.GpuMsWithout[name] = speed.GpuMs);
                turn(true);
            }

            results.LostFocus = _lostFocus;
            results.Passed = results.Views.All(v => v.Timing.Slowest1PercentMs <= 1000 / 90.0);
            results.Save(path);
            Debug.Log($"Look test {(results.Passed ? "passed" : "FAILED")}: {path}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        private static IEnumerator TimeIt(double seconds, Action<FrameTimer.Speed> done)
        {
            yield return Wait(0.5);
            var timer = new FrameTimer();
            for (double t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
                timer.Tick();
            }
            done(timer.Read());
        }

        private static IEnumerator Wait(double seconds)
        {
            for (double t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }
}
