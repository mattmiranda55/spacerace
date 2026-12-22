using System;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SpaceRace.Flying
{
    /// <summary>The hopper, flown by hand from the pad.</summary>
    public sealed class HopperFlight : MonoBehaviour
    {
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
        private FlightView _view = null!;
        private readonly HandPilot _pilot = new HandPilot();
        private Instruments _instruments = null!;

        public Flight.Flight Flight => _view.Clock.Flight;
        /// <summary>Flies from this keyboard instead of whichever was used last. For measuring runs.</summary>
        public Keyboard? OnlyKeyboard;

        private void Start()
        {
            if (Environment.GetCommandLineArgs().Contains("-jitter"))
            {
                SceneManager.LoadScene(JitterTest.JitterTest.Scene);
                enabled = false;
                return;
            }
            CelestialBody earth = CelestialBody.Earth;
            _rocket = StockParts.Load().Build("HP-1");
            _model = new RocketModel(_rocket, _paints);
            _pad = new PadModel(earth, GroundSite.Homebase, _paints);
            _ground = new GroundModel(earth, GroundSite.Homebase, _paints);
            _instruments = new Instruments(_pilot);
            StartOver();
            _view.Chase.Distance = 20;
            _view.Chase.Pitch = 0.2;
            _view.Frame(0);

            Vec3d sun = CelestialBody.Upright(_view.Clock.Now.Base).Rotate(new Vec3d(0.5, 1, 0.6));
            _sun.transform.rotation = Quaternion.LookRotation(-ToUnity.Vector(sun));

            string? path = RunInfo.PathAfter("-measure");
            if (path == null) Cursor.lockState = CursorLockMode.Locked;
            else gameObject.AddComponent<HopperMeasure>().Begin(this, path);
        }

        private void StartOver()
        {
            var flight = new Flight.Flight(_rocket, CelestialBody.Earth, GroundSite.Homebase);
            var view = new FlightView(new FlightClock(flight, _pilot), _model, _pad, _ground, _lens);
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
            Look(Mouse.current);
            Steer(OnlyKeyboard ?? Keyboard.current);
            _view.Frame(Time.deltaTime);
            Atmosphere air = CelestialBody.Earth.Air;
            _lens.backgroundColor = Color.Lerp(Color.black, _sky, (float)(air.Density(Flight.Altitude) / air.Density(0)));
        }

        private void Look(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            ChaseCamera chase = _view.Chase;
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
            if (keys.hKey.wasPressedThisFrame) _pilot.HoverAssist = !_pilot.HoverAssist;
            _pilot.Right = keys.dKey.ReadValue() - keys.aKey.ReadValue();
            _pilot.Forward = keys.wKey.ReadValue() - keys.sKey.ReadValue();
            _pilot.Climb = keys.spaceKey.ReadValue() - Math.Max(keys.leftCtrlKey.ReadValue(), keys.rightCtrlKey.ReadValue());
            _pilot.Yaw = _view.Chase.Yaw;
        }

        private void OnGUI() => _instruments.Draw(Flight);
    }
}
