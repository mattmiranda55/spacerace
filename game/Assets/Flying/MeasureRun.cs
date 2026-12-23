using System;
using System.Collections;
using System.IO;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceRace.Flying
{
    /// <summary>Flies by pressing keys on a pretend keyboard, so a run goes through everything a player does.</summary>
    public abstract class MeasureRun : MonoBehaviour
    {
        /// <summary>The run going on now. It takes over flights that start while it does.</summary>
        public static MeasureRun? Going { get; private set; }

        private HandFlight? _flight;
        private Keyboard _keyboard = null!;
        protected Keyboard PretendKeyboard => _keyboard;
        private bool _lostFocus;

        protected string SavePath { get; private set; } = "";
        /// <summary>Another window was in front, at some point or all along.</summary>
        protected bool LostFocus => _lostFocus || !Application.isFocused;

        protected void Begin(HandFlight flight, string path)
        {
            Prepare(path);
            Take(flight);
            StartCoroutine(Run());
        }

        /// <summary>For a run that starts before there's a flight.</summary>
        protected void Begin(string path)
        {
            Prepare(path);
            StartCoroutine(Run());
        }

        public virtual void Take(HandFlight flight)
        {
            _flight = flight;
            flight.OnlyKeyboard = _keyboard;
        }

        private void Prepare(string path)
        {
            Going = this;
            SavePath = path;
            // Before the keyboard, because Unity switches off a keyboard that's added while another window is in front.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keyboard = InputSystem.AddDevice<Keyboard>("Pretend keyboard");
            Application.focusChanged += focused => _lostFocus |= !focused;
        }

        protected abstract IEnumerator Run();

        protected string LastEvent() => Last(_flight!.Flight);

        protected static string Last(Flight.Flight flight)
        {
            FlightEvent last = flight.Events[flight.Events.Count - 1];
            return $"{last.Kind}: {last.Detail}";
        }

        /// <summary>Real time at the screen's pace for timing frames, or quickly for everything else.</summary>
        protected static void RealTime(bool on)
        {
            Time.captureDeltaTime = on ? 0 : 1 / 30f;
            RunInfo.PaceToScreen(on);
        }

        protected void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        protected IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            if (!_keyboard[key].isPressed) throw new InvalidOperationException($"The game didn't get the {key} key.");
            Hold();
            yield return null;
            yield return null;
        }

        protected IEnumerator Picture(string name)
        {
            if (_flight != null) _flight.WriteTextNow();
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes($"{Path.ChangeExtension(SavePath, null)} {name}.png", picture.EncodeToPNG());
            Destroy(picture);
        }
    }
}
