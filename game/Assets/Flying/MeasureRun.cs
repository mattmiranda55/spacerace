using System.Collections;
using System.IO;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceRace.Flying
{
    /// <summary>Flies by pressing keys on a pretend keyboard, so a run goes through everything a player does.</summary>
    public abstract class MeasureRun : MonoBehaviour
    {
        private HandFlight _flight = null!;
        private Keyboard _keyboard = null!;

        protected string SavePath { get; private set; } = "";
        protected bool LostFocus { get; private set; }

        protected void Begin(HandFlight flight, string path)
        {
            _flight = flight;
            SavePath = path;
            _keyboard = InputSystem.AddDevice<Keyboard>("Pretend keyboard");
            flight.OnlyKeyboard = _keyboard;
            // Otherwise clicking another window lets go of every key.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.focusChanged += focused => LostFocus |= !focused;
            StartCoroutine(Run());
        }

        protected abstract IEnumerator Run();

        protected string LastEvent()
        {
            FlightEvent last = _flight.Flight.Events[_flight.Flight.Events.Count - 1];
            return $"{last.Kind}: {last.Detail}";
        }

        protected void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        protected IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            Hold();
            yield return null;
            yield return null;
        }

        protected IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes($"{Path.ChangeExtension(SavePath, null)} {name}.png", picture.EncodeToPNG());
            Destroy(picture);
        }
    }
}
