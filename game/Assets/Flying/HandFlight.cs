using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>A rocket flown by hand: the camera, the keys every flight shares, and starting again.</summary>
    public abstract class HandFlight : MonoBehaviour
    {
        public static string SharedKeys => $"{Controls.Name(Act.TryAgain)}  try again\nMouse  look, scroll to zoom\nEsc  pause\n{Controls.Name(Act.Sound)}  sound on or off\n"
            + $"1 / 2 / 3  hopper / booster / launch\n{Controls.Name(Act.Leave)}  back to {(CareerGame.Home == CareerGame.BaseScene ? "base" : "the title")}";

        protected const double FastPace = 5;
        protected static readonly string FastText = FormattableString.Invariant($"\n{FastPace:F0} times faster");

        private const double LookSpeed = 0.0025, ZoomSpeed = 0.05;
        /// <summary>This much more on the mouse setting looks around twice as fast.</summary>
        private const double MouseDoubles = 25;
        private const double Nearest = 8, Farthest = 150;
        /// <summary>The camera stays at least this far above the ground, in meters.</summary>
        private const double CameraClearance = 1;

        /// <summary>Seconds between writing the text. Every frame would leave so much garbage that collecting it drops frames.</summary>
        private const float TextEvery = 0.1f;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;

        private FlightView? _view;
        private Effects _effects = null!;
        private FlightSounds _sounds = null!;
        private float _writeTextAt;
        private MenuPages? _pause;

        protected readonly Instruments Instruments = new Instruments();
        protected Scenery Scenery { get; private set; } = null!;
        protected Paints Paints => _paints;

        public FlightView View => _view!;
        public Flight.Flight Flight => View.Flight;
        public FlightSounds Sounds => _sounds;
        /// <summary>Flies from this keyboard instead of whichever was used last. For measuring runs.</summary>
        public Keyboard? OnlyKeyboard;

        /// <summary>The flight at its start, new every time.</summary>
        protected abstract FlightView NewView();
        protected abstract HandControls Pilot { get; }
        /// <summary>How many rockets and pieces of them there can be at once.</summary>
        protected virtual int MostRockets => 2;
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
            Scenery = new Scenery(_lens, _sun, _paints);
            _sounds = _lens.gameObject.AddComponent<FlightSounds>();
            _effects = new Effects(CelestialBody.Earth, MostRockets, _paints);
            Show(NewView());
            View.Chase.Distance = cameraDistance;
            View.Chase.Pitch = 0.2;

            string? path = RunInfo.PathAfter("-measure");
            if (path == null) HoldMouse();
            else if (MeasureRun.Going != null) MeasureRun.Going.Take(this);
            else Measure(path);
        }

        /// <summary>For the key. It can ask first.</summary>
        public virtual void StartOver() => StartAgain();
        protected virtual void StartAgain() => Show(NewView());

        /// <summary>The scene this flight goes back to.</summary>
        protected virtual string Home => CareerGame.Home;
        /// <summary>What has to be settled before leaving.</summary>
        protected virtual void PackUp() { }
        protected virtual bool CanStartAgain => true;
        /// <summary>What starting again costs, or "".</summary>
        protected virtual string StartAgainNote => "";
        /// <summary>What leaving costs, or "".</summary>
        protected virtual string LeaveNote => "";
        /// <summary>Seconds since the engines first lit, or null before that.</summary>
        protected virtual double? SecondsIn => SinceIgnition(Flight, Flight.State.Time);

        protected static double? SinceIgnition(Flight.Flight flight, double now)
        {
            foreach (FlightEvent what in flight.Events)
                if (what.Kind == FlightEventKind.Ignition) return now - what.Time;
            return null;
        }

        protected void GoHome()
        {
            PackUp();
            LoadingScreen.Go(Home);
        }

        private void Pause()
        {
            Time.timeScale = 0;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            string when = SecondsIn is double seconds ? FormattableString.Invariant($"{(int)seconds / 60}:{(int)seconds % 60:00} into the flight") : "On the pad";
            var leaving = new List<(string, string, Action)>
            {
                (Home switch { CareerGame.BaseScene => "Back to base", CareerGame.WorkshopScene => "Back to the VAB", _ => "Back to title" }, LeaveNote, GoHome),
                ("Quit", LeaveNote, () => { PackUp(); Application.Quit(); }),
            };
            _pause = new MenuPages("Pause");
            _pause.Open(new PausePage(_pause, when, Resume, CanStartAgain ? ("Start again", StartAgainNote, () => { Resume(); StartAgain(); }) : ((string, string, Action)?)null, leaving));
        }

        private void Resume()
        {
            _pause!.Close();
            _pause = null;
            Time.timeScale = 1;
            AudioListener.pause = false;
            HoldMouse();
        }

        protected void Show(FlightView view)
        {
            view.Chase.Focus = view.Rocket.Middle(view.Flight);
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
            if (LoadingScreen.Showing)
            {
                View.Frame(0);
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (_pause == null) Pause();
                else if (!_pause.Back()) Resume();
            }
            if (_pause != null) return;
            GoElsewhere(keys);
            if (LoadingScreen.Showing) return;
            _effects.ShakeStrength = Settings.Shake.Strength;
            Look(Mouse.current);
            Steer(keys);
            View.Frame(Time.deltaTime * Pace);
            _sounds.Follow(View);
        }

        protected virtual void GoElsewhere(Keyboard keys)
        {
            if (keys.digit1Key.wasPressedThisFrame) LoadingScreen.Go(HopperFlight.Scene);
            if (keys.digit2Key.wasPressedThisFrame) LoadingScreen.Go(BoosterFlight.Scene);
            if (keys.digit3Key.wasPressedThisFrame) LoadingScreen.Go(LaunchFlight.Scene);
            if (keys.Pressed(Act.Leave)) GoHome();
        }

        /// <summary>Not in a measuring run, because someone else is using the computer.</summary>
        private static void HoldMouse()
        {
            if (RunInfo.PathAfter("-measure") == null) Cursor.lockState = CursorLockMode.Locked;
        }

        private void Look(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame) HoldMouse();
            ChaseCamera chase = View.Chase;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 moved = mouse.delta.ReadValue();
                double speed = LookSpeed * Math.Pow(2, (Settings.MouseSpeed.Value - Settings.MouseSpeed.Normal) / MouseDoubles);
                chase.Yaw -= moved.x * speed;
                chase.Pitch -= moved.y * speed * (Settings.InvertMouse.On ? -1 : 1);
                chase.Distance = Math.Clamp(chase.Distance * Math.Exp(-mouse.scroll.ReadValue().y * ZoomSpeed), Nearest, Farthest);
            }
            double focusHeight = Flight.Altitude - Flight.Mass.Center + chase.Focus;
            double lowest = Math.Asin(Math.Clamp((CameraClearance - focusHeight) / chase.Distance, -1, 1));
            chase.Pitch = Math.Clamp(chase.Pitch, Math.Max(lowest, -1.4), 1.5);
        }

        private void Steer(Keyboard keys)
        {
            if (keys.Pressed(Act.Sound)) Settings.Sound.On = !Settings.Sound.On;
            if (keys.Pressed(Act.TryAgain)) StartOver();
            Press(keys);
            Pilot.Right = Between(keys, Act.Left, Act.Right);
            Pilot.Forward = Between(keys, Act.Back, Act.Forward);
            Pilot.Climb = Between(keys, Act.Down, Act.Up);
            Pilot.Yaw = View.Chase.Yaw;
        }

        private static double Between(Keyboard keys, Act less, Act more) => (keys.Held(more) ? 1 : 0) - (keys.Held(less) ? 1 : 0);

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || LoadingScreen.Covering || _pause != null) return;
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
