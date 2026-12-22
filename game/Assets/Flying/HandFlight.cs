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
        protected const string SharedKeys = "R  try again\nMouse  look, scroll to zoom\nEsc  free the mouse\n1 / 2  hopper / booster";

        private const double LookSpeed = 0.0025, ZoomSpeed = 0.05;
        private const double Nearest = 8, Farthest = 150;
        /// <summary>The camera stays at least this far above the ground, in meters.</summary>
        private const double CameraClearance = 1;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;
        [SerializeField] private Color _sky;

        private Rocket _rocket = null!;
        private RocketModel _model = null!;
        private PadModel _pad = null!;
        private GroundModel _ground = null!;
        private FlightView? _view;

        protected readonly Instruments Instruments = new Instruments();

        public FlightView View => _view!;
        public Flight.Flight Flight => View.Clock.Flight;
        /// <summary>Flies from this keyboard instead of whichever was used last. For measuring runs.</summary>
        public Keyboard? OnlyKeyboard;

        /// <summary>The flight at its start, new every time.</summary>
        protected abstract Flight.Flight NewFlight();
        protected abstract HandControls NewPilot();
        protected abstract HandControls Pilot { get; }
        /// <summary>The keys only this flight has.</summary>
        protected abstract void Press(Keyboard keys);
        protected abstract void DrawInstruments();
        protected abstract void Measure(string path);
        /// <summary>How many times faster than real time it runs.</summary>
        protected virtual double Pace => 1;

        protected void Begin(Rocket rocket, double cameraDistance)
        {
            _rocket = rocket;
            _model = new RocketModel(rocket, _paints);
            _pad = new PadModel(CelestialBody.Earth, GroundSite.Homebase, _paints);
            _ground = new GroundModel(CelestialBody.Earth, GroundSite.Homebase, _paints);
            StartOver();
            View.Chase.Distance = cameraDistance;
            View.Chase.Pitch = 0.2;

            Vec3d sun = _pad.At(View.Clock.Now.Time).Attitude.Rotate(new Vec3d(0.5, 1, 0.6));
            _sun.transform.rotation = Quaternion.LookRotation(-ToUnity.Vector(sun));

            string? path = RunInfo.PathAfter("-measure");
            if (path == null) Cursor.lockState = CursorLockMode.Locked;
            else Measure(path);
        }

        public void StartOver() => Fly(NewFlight());

        /// <summary>Starts again from a saved moment.</summary>
        public void FlyFrom(FlightState state) => Fly(new Flight.Flight(_rocket, CelestialBody.Earth, state));

        private void Fly(Flight.Flight flight)
        {
            var view = new FlightView(new FlightClock(flight, NewPilot()), _model, _pad, _ground, _lens);
            view.Chase.Focus = _model.Height / 2;
            if (_view != null)
            {
                view.Chase.Yaw = _view.Chase.Yaw;
                view.Chase.Pitch = _view.Chase.Pitch;
                view.Chase.Distance = _view.Chase.Distance;
            }
            _view = view;
        }

        private void LateUpdate()
        {
            Keyboard keys = OnlyKeyboard ?? Keyboard.current;
            if (keys.digit1Key.wasPressedThisFrame) SceneManager.LoadScene(HopperFlight.Scene);
            if (keys.digit2Key.wasPressedThisFrame) SceneManager.LoadScene(BoosterFlight.Scene);
            if (_view == null) return;
            Look(Mouse.current);
            Steer(keys);
            View.Frame(Time.deltaTime * Pace);
            Atmosphere air = CelestialBody.Earth.Air;
            _lens.backgroundColor = Color.Lerp(Color.black, _sky, (float)(air.Density(Flight.Altitude) / air.Density(0)));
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
            DrawInstruments();
        }
    }
}
