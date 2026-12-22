using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.JitterTest
{
    /// <summary>
    /// A grey rocket and a camera at four distances. Run it plainly to look around, or with
    /// "-measure results.json" to measure the shake, time it, and quit.
    /// </summary>
    public sealed class JitterTest : MonoBehaviour
    {
        private const int Width = 1920, Height = 1080;
        private const int ShakeFrames = 300;
        private const double MostShake = 0.1;
        // Less than this from the old way would mean the test is blind.
        private const double LeastOldShake = 1;
        private const double WarmUp = 1, TimedSeconds = 5;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Material _light = null!, _dark = null!, _concrete = null!, _ground = null!;
        [SerializeField] private Material[] _dots = null!;

        private Rocket _rocket = null!;
        private RocketModel _model = null!;
        private PadModel _pad = null!;
        private FlightView _view = null!;
        private Place _place = Place.All[0];
        private bool _measuring, _turning;

        private void Start()
        {
            string data = Application.isEditor ? Path.Combine(Application.dataPath, "../../data") : Path.Combine(Application.streamingAssetsPath, "data");
            _rocket = Catalog.FromJson(File.ReadAllText(Path.Combine(data, "parts.json")), File.ReadAllText(Path.Combine(data, "designs.json"))).Build("OR-1");
            _model = new RocketModel(_rocket, _light, _dark);
            _pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, _concrete, _ground);
            for (int i = 0; i < _dots.Length; i++)
                Shapes.Add(PrimitiveType.Sphere, _dots[i].name, _model.Root,
                    ToUnity.Vector(new Vec3d(0, _model.Height * (i + 0.5) / _dots.Length, 0.8)), Vector3.one * 0.5f, _dots[i]);
            Open(_place);

            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-measure");
            if (at >= 0) StartCoroutine(Measure(args[at + 1]));
        }

        private void Open(Place place)
        {
            _place = place;
            _pad.Root.gameObject.SetActive(place.OnPad);
            _view = new FlightView(new FlightClock(place.Start(_rocket)), _model, _pad, _lens);
            _view.Chase.Focus = _model.Height / 2;
            _view.Chase.Distance = 30;
            _view.Chase.Pitch = 0.2;
            _view.Frame(0);
            // Over the camera's right shoulder, so flickering surfaces are lit well enough to see.
            Vec3d sun = CelestialBody.Upright(_view.Clock.Now.Base).Rotate(new Vec3d(0.6, 0.7, 1));
            _sun.transform.rotation = Quaternion.LookRotation(-ToUnity.Vector(sun));
        }

        private void LateUpdate()
        {
            if (_measuring) return;
            if (_turning) TurnCamera(Time.deltaTime);
            else Listen();
            _view.Frame(Time.deltaTime);
        }

        private void TurnCamera(double seconds)
        {
            _view.Chase.Yaw += 0.35 * seconds;
            _view.Chase.Pitch = 0.2 + 0.1 * Math.Sin(_view.Chase.Yaw * 3);
        }

        private void Listen()
        {
            Keyboard keys = Keyboard.current;
            for (int i = 0; i < Place.All.Length; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) Open(Place.All[i]);
            if (keys.jKey.wasPressedThisFrame)
                _view.Placed = _view.Placed == OldWay.Placed ? ToUnity.Position : (Func<Vec3d, Vec3d, Vector3>)OldWay.Placed;
            Mouse mouse = Mouse.current;
            if (mouse.leftButton.isPressed)
            {
                Vector2 drag = mouse.delta.ReadValue();
                _view.Chase.Yaw -= drag.x * 0.005;
                _view.Chase.Pitch = Math.Clamp(_view.Chase.Pitch - drag.y * 0.005, 0.02, 1.5);
            }
            _view.Chase.Distance = Math.Clamp(_view.Chase.Distance * Math.Exp(-mouse.scroll.ReadValue().y * 0.05), 5, 200);
        }

        private void OnGUI()
        {
            if (_measuring || _turning) return;
            FlightState state = _view.Clock.Flight.State;
            string where = FormattableString.Invariant(
                $"{_place.Name}: {state.Position.Length / 1000:N0} km from Earth's center, {state.Velocity.Length:N0} m/s");
            string how = _view.Placed == OldWay.Placed ? "Drawn the old way, which shakes" : "Drawn the right way";
            GUI.Label(new Rect(20, 20, 700, 100), $"{where}\n{how}\n" +
                "1 to 4: change place. J: switch between the right way and the old way. Drag to look, scroll to zoom.");
        }

        private IEnumerator Measure(string path)
        {
            _measuring = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(Width, Height, FullScreenMode.Windowed);
            var results = new Results { ShakeFrames = ShakeFrames, MostShakeAllowedPx = MostShake };
            yield return null;
            yield return null;
            _lens.enabled = false;
            _lens.aspect = (float)Width / Height;
            results.PictureReadsLimitAsPx = ReadKnownShake();
            foreach (Place place in Place.All)
            {
                var at = new Results.At { Place = place.Name };
                _lens.enabled = false;
                at.Shake = Shake(place, ToUnity.Position, Path.ChangeExtension(path, null) + $" {place.Name}.png");
                yield return null;
                at.OldWay = Shake(place, OldWay.Placed, null);
                yield return null;
                Open(place);
                at.KmFromEarthCenter = _view.Clock.Flight.State.Position.Length / 1000;
                _lens.enabled = true;
                yield return TimeIt(at.Timing);
                results.Places.Add(at);
            }
            bool sharp = Math.Abs(results.PictureReadsLimitAsPx - MostShake) <= MostShake / 2;
            results.Passed = sharp && results.Places.All(p =>
                p.Shake.MovingCameraShakePx <= MostShake && p.Shake.PictureShakePx <= MostShake && p.Shake.PictureWanderPx <= MostShake &&
                p.OldWay.MovingCameraShakePx >= LeastOldShake && p.OldWay.PictureShakePx >= LeastOldShake);
            results.Save(path);
            Debug.Log($"Jitter test {(results.Passed ? "passed" : "FAILED")}: {path}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>Moves the rocket sideways by exactly the limit and back, every other frame, to see what the pictures make of it.</summary>
        private double ReadKnownShake()
        {
            Open(Place.All[0]);
            _view.Chase.Bolted = true;
            double metersPerPixel = 2 * Math.Tan(_lens.fieldOfView * Constants.Degree / 2) * _view.Chase.Distance / Height;
            bool aside = false;
            _view.Placed = (point, camera) =>
                ToUnity.Position(point + _view.Chase.Attitude.Rotate(new Vec3d(aside ? MostShake * metersPerPixel : 0, 0, 0)), camera);
            using var picture = new PictureShake(Width, Height);
            for (int i = 0; i < 20; i++)
            {
                aside = !aside;
                _view.Frame(0.01);
                picture.Sample(_lens);
            }
            return picture.Shake;
        }

        private Results.Shaking Shake(Place place, Func<Vec3d, Vec3d, Vector3> placed, string? picturePath)
        {
            var shaking = new Results.Shaking();

            Open(place);
            _view.Placed = placed;
            var points = new PointShake(_view);
            foreach (double seconds in UnevenFrames())
            {
                TurnCamera(seconds);
                _view.Frame(seconds);
                points.Sample(Width, Height);
            }
            shaking.MovingCameraShakePx = points.Shake;
            shaking.MovingCameraErrorPx = points.Error;

            Open(place);
            _view.Placed = placed;
            _view.Chase.Bolted = true;
            using var picture = new PictureShake(Width, Height);
            foreach (double seconds in UnevenFrames())
            {
                _view.Frame(seconds);
                picture.Sample(_lens);
            }
            shaking.PictureShakePx = picture.Shake;
            shaking.PictureWanderPx = picture.Wander;
            shaking.PictureFlickerPixels = picture.Flicker;
            if (picturePath != null) picture.Save(picturePath);
            return shaking;
        }

        /// <summary>Frames of 4 to 30 ms in the same order every run, because shake shows up when frames and flight steps don't line up.</summary>
        private static IEnumerable<double> UnevenFrames()
        {
            var random = new System.Random(1);
            for (int i = 0; i < ShakeFrames; i++) yield return 0.004 + 0.026 * random.NextDouble();
        }

        private IEnumerator TimeIt(Results.Speed speed)
        {
            _measuring = false;
            _turning = true;
            for (double t = 0; t < WarmUp; t += Time.unscaledDeltaTime) yield return null;
            var frames = new List<double>();
            var gpu = new List<double>();
            var latest = new FrameTiming[1];
            for (double t = 0; t < TimedSeconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000.0);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, latest) == 1 && latest[0].gpuFrameTime > 0) gpu.Add(latest[0].gpuFrameTime);
            }
            _turning = false;
            _measuring = true;

            frames.Sort();
            speed.Width = Screen.width;
            speed.Height = Screen.height;
            speed.Frames = frames.Count;
            speed.AverageMs = frames.Average();
            speed.Fps = 1000 / speed.AverageMs;
            speed.Slowest1PercentMs = frames[(int)(frames.Count * 0.99)];
            speed.GpuMs = gpu.Average();
        }
    }
}
