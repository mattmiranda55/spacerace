using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.JitterTest
{
    /// <summary>
    /// A rocket and a camera at several distances. Start the app with -jitter to look around, or with
    /// "-jitter -measure results.json" to measure the shake, time it, and quit.
    /// </summary>
    public sealed class JitterTest : MonoBehaviour
    {
        public const string Scene = "JitterTest";

        private const int Width = 1920, Height = 1080;
        private const double MostShake = 0.1;
        // Less than this from the old way would mean the test is blind. At Cape Hatteras its rounding steps are 3 cm, which is about 1 pixel.
        private const double LeastOldShake = 0.5;
        private const double WarmUp = 1, TimedSeconds = 4;
        private const int DotLayer = 8, SceneryLayer = 9;
        private const int FlickerFrames = 60;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;
        [SerializeField] private Material[] _dots = null!;

        private Catalog _parts = null!;
        private readonly List<RocketModel> _models = new List<RocketModel>();
        private readonly List<Transform> _dotted = new List<Transform>();
        private Place.Stage _stage = null!;
        private FlightView _view = null!;
        private Place _place = Place.All[0];
        private bool _measuring, _turning;
        private Effects _effects = null!;

        private void Start()
        {
            _parts = StockParts.Load();
            _stage = new Place.Stage(new Scenery(_lens, _sun, _paints), NewModel);
            foreach (Transform root in new[] { _stage.Scenery.Pad.Root, _stage.Scenery.HeavyPad.Root, _stage.Scenery.Ground.Root })
                foreach (Transform thing in root.GetComponentsInChildren<Transform>(true)) thing.gameObject.layer = SceneryLayer;
            _effects = new Effects(CelestialBody.Earth, 2, _paints);
            Open(_place);

            string? path = RunInfo.PathAfter("-measure");
            if (path != null) StartCoroutine(Measure(path));
        }

        private RocketModel NewModel(Rocket rocket)
        {
            var model = new RocketModel(rocket, _paints);
            _models.Add(model);
            return model;
        }

        /// <summary>Paints the dots on the rocket the camera is on, above anything it's about to let go of.</summary>
        private void PaintDots(FlightView view)
        {
            foreach (Transform dot in _dotted) Destroy(dot.gameObject);
            _dotted.Clear();
            Rocket rocket = view.Flight.Rocket;
            double bottom = rocket.Stages[view.Rockets.Count > 1 && rocket.Stages.Count > 1 ? 1 : 0].Bottom;
            // Between the legs and fins, which move and would cover them.
            for (int i = 0; i < _dots.Length; i++)
            {
                _dotted.Add(Shapes.Add(PrimitiveType.Sphere, _dots[i].name, view.Rocket.Root,
                    ToUnity.Vector(new Vec3d(0.57, bottom + (view.Rocket.Height - bottom) * (i + 0.5) / _dots.Length, 0.57)), Vector3.one * 0.5f, _dots[i]));
                _dotted[i].gameObject.layer = DotLayer;
            }
        }

        private void Open(Place place)
        {
            _place = place;
            _view = place.Start(_parts, _stage);
            foreach (RocketModel model in _models) model.Root.gameObject.SetActive(false);
            _stage.Scenery.Pad.Root.gameObject.SetActive(place.ShowsGround);
            _stage.Scenery.HeavyPad.Root.gameObject.SetActive(place.ShowsGround);
            _stage.Scenery.Ground.Root.gameObject.SetActive(place.ShowsGround);
            PaintDots(_view);
            _effects.Clear();
            _view.Effects = _effects;
            _view.Chase.Focus = _view.Rocket.Middle(_view.Flight);
            _view.Chase.Distance = 30;
            _view.Chase.Pitch = 0.2;
            _view.Frame(0);
        }

        /// <summary>Without flame, smoke or camera shake, which move on purpose.</summary>
        private void OpenPlain(Place place)
        {
            Open(place);
            _view.Effects = null;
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
            FlightState state = _view.Flight.State;
            string where = FormattableString.Invariant(
                $"{_place.Name}: {state.Position.Length / 1000:N0} km from Earth's center, {state.Velocity.Length:N0} m/s");
            string how = _view.Placed == OldWay.Placed ? "Drawn the old way, which shakes" : "Drawn the right way";
            GUI.Label(new Rect(20, 20, 700, 100), $"{where}\n{how}\n" +
                $"1 to {Place.All.Length}: change place. J: switch between the right way and the old way. Drag to look, scroll to zoom.");
        }

        private IEnumerator Measure(string path)
        {
            _measuring = true;
            RunInfo.RunFlatOut();
            var results = new Results { MostShakeAllowedPx = MostShake };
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
                at.ShakeFrames = place.Frames;
                at.MetersPerSecond = _view.Flight.SurfaceVelocity.Length;
                at.KmFromEarthCenter = _view.Flight.State.Position.Length / 1000;
                _lens.enabled = true;
                yield return TimeIt(at);
                at.EngineOn = _view.Flight.State.EngineOn;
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
            OpenPlain(Place.All[0]);
            _view.Chase.Bolted = true;
            double metersPerPixel = 2 * Math.Tan(_lens.fieldOfView * Constants.Degree / 2) * _view.Chase.Distance / Height;
            bool aside = false;
            _view.Placed = (point, camera) =>
                ToUnity.Position(point + _view.Chase.Attitude.Rotate(new Vec3d(aside ? MostShake * metersPerPixel : 0, 0, 0)), camera);
            using var picture = new PictureShake(Width, Height);
            SeeOnly(1 << DotLayer);
            for (int i = 0; i < 20; i++)
            {
                aside = !aside;
                _view.Frame(0.01);
                picture.FindDots(_lens);
            }
            SeeEverything();
            return picture.Shake;
        }

        /// <summary>Some layers, on black.</summary>
        private void SeeOnly(int layers)
        {
            _lens.cullingMask = layers;
            _lens.clearFlags = CameraClearFlags.SolidColor;
            _lens.backgroundColor = Color.black;
        }

        private void SeeEverything()
        {
            _lens.cullingMask = -1;
            _lens.clearFlags = CameraClearFlags.Skybox;
        }

        private Results.Shaking Shake(Place place, Func<Vec3d, Vec3d, Vector3> placed, string? picturePath)
        {
            var shaking = new Results.Shaking();

            OpenPlain(place);
            _view.Placed = placed;
            var points = new PointShake(_view);
            foreach (double seconds in UnevenFrames(place.Frames))
            {
                TurnCamera(seconds);
                _view.Frame(seconds);
                points.Sample(Width, Height);
            }
            shaking.MovingCameraShakePx = points.Shake;
            shaking.MovingCameraErrorPx = points.Error;

            OpenPlain(place);
            _view.Placed = placed;
            _view.Chase.Bolted = true;
            using var picture = new PictureShake(Width, Height);
            int frame = 0;
            foreach (double seconds in UnevenFrames(place.Frames))
            {
                _view.Frame(seconds);
                SeeOnly(1 << DotLayer);
                picture.FindDots(_lens);
                if (frame++ >= FlickerFrames) continue;
                SeeOnly(~(1 << SceneryLayer | 1 << DotLayer));
                picture.FindFlicker(_lens);
            }
            SeeEverything();
            shaking.PictureShakePx = picture.Shake;
            shaking.PictureWanderPx = picture.Wander;
            shaking.PictureFlickerPixels = picture.Flicker;
            if (picturePath != null) picture.Save(_lens, picturePath);
            return shaking;
        }

        /// <summary>Frames of 4 to 30 ms in the same order every run, because shake shows up when frames and flight steps don't line up.</summary>
        private static IEnumerable<double> UnevenFrames(int frames)
        {
            var random = new System.Random(1);
            for (int i = 0; i < frames; i++) yield return 0.004 + 0.026 * random.NextDouble();
        }

        private IEnumerator TimeIt(Results.At at)
        {
            _measuring = false;
            _turning = true;
            RunInfo.PaceToScreen(true);
            for (double t = 0; t < WarmUp; t += Time.unscaledDeltaTime) yield return null;
            var timer = new FrameTimer();
            for (double t = 0; t < TimedSeconds; t += Time.unscaledDeltaTime)
            {
                yield return null;
                timer.Tick();
            }
            RunInfo.PaceToScreen(false);
            _turning = false;
            _measuring = true;
            at.Timing = timer.Read();
        }
    }
}
