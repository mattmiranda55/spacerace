using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SpaceRace.Flying
{
    /// <summary>A rocket flown by hand: the camera, the keys every flight shares, and starting again.</summary>
    public abstract class HandFlight : MonoBehaviour
    {
        public const string SharedKeys = "R  try again\nMouse  look, scroll to zoom\nEsc  free the mouse\nM  sound on or off\n1 / 2 / 3  hopper / booster / launch\nB  back to base";

        protected const double FastPace = 5;
        protected static readonly string FastText = FormattableString.Invariant($"\n{FastPace:F0} times faster");

        private const double LookSpeed = 0.0025, ZoomSpeed = 0.05;
        private const double Nearest = 8, Farthest = 150;
        /// <summary>The camera stays at least this far above the ground, in meters.</summary>
        private const double CameraClearance = 1;

        /// <summary>Seconds between writing the text. Every frame would leave so much garbage that collecting it drops frames.</summary>
        private const float TextEvery = 0.1f;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;
        [SerializeField] private Color _sky;

        private const int MostRockets = 2;

        private FlightView? _view;
        private Effects _effects = null!;
        private FlightSounds _sounds = null!;
        private float _writeTextAt;

        protected readonly Instruments Instruments = new Instruments();
        protected PadModel Pad { get; private set; } = null!;
        protected GroundModel Ground { get; private set; } = null!;
        protected Camera Lens => _lens;
        protected Paints Paints => _paints;

        public FlightView View => _view!;
        public Flight.Flight Flight => View.Flight;
        public FlightSounds Sounds => _sounds;
        /// <summary>Flies from this keyboard instead of whichever was used last. For measuring runs.</summary>
        public Keyboard? OnlyKeyboard;

        /// <summary>The flight at its start, new every time.</summary>
        protected abstract FlightView NewView();
        protected abstract HandControls Pilot { get; }
        /// <summary>The keys only this flight has.</summary>
        protected abstract void Press(Keyboard keys);
        /// <summary>Draws signs that follow things in the picture. Runs every frame.</summary>
        protected virtual void DrawMarks() { }
        /// <summary>Writes the text. It stays up until the next time, a few frames later.</summary>
        protected abstract void DrawInstruments();
        protected abstract void Measure(string path);
        /// <summary>How many times faster than real time it runs.</summary>
        protected virtual double Pace => 1;

        protected void Begin(double cameraDistance)
        {
            Pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, _paints);
            Ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, _paints);
            _sounds = _lens.gameObject.AddComponent<FlightSounds>();
            _effects = new Effects(CelestialBody.Earth, MostRockets, _paints);
            Show(NewView());
            View.Chase.Distance = cameraDistance;
            View.Chase.Pitch = 0.2;

            Vec3d sun = Pad.At(View.Now.Time).Attitude.Rotate(new Vec3d(0.5, 1, 0.6));
            _sun.transform.rotation = Quaternion.LookRotation(-ToUnity.Vector(sun));

            string? path = RunInfo.PathAfter("-measure");
            if (path == null) Cursor.lockState = CursorLockMode.Locked;
            else if (MeasureRun.Going != null) MeasureRun.Going.Take(this);
            else Measure(path);
        }

        public virtual void StartOver() => Show(NewView());

        protected void Show(FlightView view)
        {
            view.Chase.Focus = view.Rocket.Middle(view.Flight.State);
            if (_view != null)
            {
                view.Chase.Yaw = _view.Chase.Yaw;
                view.Chase.Pitch = _view.Chase.Pitch;
                view.Chase.Distance = _view.Chase.Distance;
            }
            _effects.Clear();
            view.Effects = _effects;
            _view = view;
            WriteTextNow();
        }

        /// <summary>Writes the text again on this frame.</summary>
        public void WriteTextNow() => _writeTextAt = 0;

        /// <summary>Turns the camera to look along a direction over the ground.</summary>
        protected void Face(Vec3d way)
        {
            Vec3d position = Flight.State.Position;
            View.Chase.Yaw = Math.Atan2(-Vec3d.Dot(way, CelestialBody.East(position)), Vec3d.Dot(way, CelestialBody.North(position)));
        }

        private void LateUpdate()
        {
            Keyboard keys = OnlyKeyboard ?? Keyboard.current;
            if (_view == null) return;
            GoElsewhere(keys);
            Look(Mouse.current);
            Steer(keys);
            View.Frame(Time.deltaTime * Pace);
            _sounds.Follow(View);
            Atmosphere air = CelestialBody.Earth.Air;
            _lens.backgroundColor = Color.Lerp(Color.black, _sky, (float)(air.Density(Flight.Altitude) / air.Density(0)));
        }

        protected virtual void GoElsewhere(Keyboard keys)
        {
            if (keys.digit1Key.wasPressedThisFrame) SceneManager.LoadScene(HopperFlight.Scene);
            if (keys.digit2Key.wasPressedThisFrame) SceneManager.LoadScene(BoosterFlight.Scene);
            if (keys.digit3Key.wasPressedThisFrame) SceneManager.LoadScene(LaunchFlight.Scene);
            if (keys.bKey.wasPressedThisFrame) SceneManager.LoadScene(CareerGame.BaseScene);
        }

        private void Look(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            ChaseCamera chase = View.Chase;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 moved = mouse.delta.ReadValue();
                chase.Yaw -= moved.x * LookSpeed;
                chase.Pitch -= moved.y * LookSpeed;
                chase.Distance = Math.Clamp(chase.Distance * Math.Exp(-mouse.scroll.ReadValue().y * ZoomSpeed), Nearest, Farthest);
            }
            double focusHeight = Flight.Altitude - Flight.Mass.Center + chase.Focus;
            double lowest = Math.Asin(Math.Clamp((CameraClearance - focusHeight) / chase.Distance, -1, 1));
            chase.Pitch = Math.Clamp(chase.Pitch, Math.Max(lowest, -1.4), 1.5);
        }

        private void Steer(Keyboard keys)
        {
            if (keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (keys.mKey.wasPressedThisFrame) FlightSounds.On = !FlightSounds.On;
            if (keys.rKey.wasPressedThisFrame) StartOver();
            Press(keys);
            Pilot.Right = keys.dKey.ReadValue() - keys.aKey.ReadValue();
            Pilot.Forward = keys.wKey.ReadValue() - keys.sKey.ReadValue();
            Pilot.Climb = keys.spaceKey.ReadValue() - Math.Max(keys.leftCtrlKey.ReadValue(), keys.rightCtrlKey.ReadValue());
            Pilot.Yaw = View.Chase.Yaw;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Instruments.Begin();
            if (_view != null) DrawMarks();
            if (Time.unscaledTime >= _writeTextAt)
            {
                _writeTextAt = Time.unscaledTime + TextEvery;
                Instruments.Clear();
                DrawInstruments();
            }
            Instruments.Show();
        }
    }
}
