using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>Goes to another scene behind a poster. The scene stands still until the poster is gone.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        /// <summary>Seconds the rocket takes to fly its path when nothing holds it up, so the poster never only flashes by.</summary>
        private const float ShortestFlight = 1.4f;
        /// <summary>How far the rocket gets before the new scene starts.</summary>
        private const float BeforeStarting = 0.8f;
        private const float FadeSeconds = 0.3f, LongestFrame = 0.02f;

        private static readonly Func<string>[] Tips =
        {
            () => "Let the booster go only once the air is thin. In thick air it tumbles.",
            () => "A booster that lands gives back 90% of its price, wherever it lands.",
            () => $"Press {Controls.Name(Act.Swap)} to fly the other half. The autopilot takes over the one you leave.",
            () => "Nothing saves a landing burn that starts too late.",
            () => "You can owe the bank. There's no interest, and you can always launch again.",
            () => $"Hold {Controls.Name(Act.Faster)} to go faster on the long coasts.",
            () => "Booster legs take 8 m/s straight down. Any faster is a crash.",
        };

        private static LoadingScreen? _screen;
        private static int _tip;
        private static Func<bool> _ready = () => true;

        private VisualElement _page = null!;
        private Poster _poster = null!;
        private Label _tipText = null!;
        private float _lastFrame;

        /// <summary>The poster is up. Flights don't move and take no keys.</summary>
        public static bool Showing { get; private set; }
        /// <summary>The poster is up or still fading.</summary>
        public static bool Covering { get; private set; }

        /// <summary>For a new scene that needs more time after it starts.</summary>
        public static void WaitFor(Func<bool> ready) => _ready = ready;

        public static void Go(string scene)
        {
            if (Showing) return;
            Showing = Covering = true;
            if (_screen == null)
            {
                UIDocument document = MenuLook.NewScreen("Loading", 100);
                DontDestroyOnLoad(document.gameObject);
                _screen = document.gameObject.AddComponent<LoadingScreen>();
                _screen.Build(document.rootVisualElement);
            }
            _screen.StartCoroutine(_screen.Load(scene));
        }

        private void Build(VisualElement root)
        {
            _poster = new Poster();
            _tipText = Widgets.Text("", "tip");
            VisualElement foot = Widgets.Box("loading-foot", _tipText, Widgets.Text("Loading", "loading"));
            foot.pickingMode = PickingMode.Ignore;
            _page = Widgets.Box("page", _poster, foot);
            root.Add(_page);
        }

        private IEnumerator Load(string scene)
        {
            Time.timeScale = 1;
            AudioListener.pause = true;
            _ready = () => true;
            _tipText.text = Tips[_tip++ % Tips.Length]();
            _poster.Flown = 0;
            _page.pickingMode = PickingMode.Position;
            _page.style.filter = StyleKeyword.None;
            _page.style.display = DisplayStyle.Flex;
            _lastFrame = Time.realtimeSinceStartup;
            yield return null;

            AsyncOperation load = SceneManager.LoadSceneAsync(scene);
            load.allowSceneActivation = false;
            // Unity stops at 0.9 until it's allowed to switch scenes.
            while (load.progress < 0.9f || _poster.Flown < BeforeStarting)
            {
                Fly(load.progress / 0.9f * BeforeStarting);
                yield return null;
            }
            load.allowSceneActivation = true;
            while (!load.isDone) yield return null;
            yield return null;
            while (!_ready()) yield return null;
            while (_poster.Flown < 1)
            {
                Fly(1);
                yield return null;
            }

            Showing = false;
            AudioListener.pause = false;
            _page.pickingMode = PickingMode.Ignore;
            for (float left = FadeSeconds; left > 0; left -= FrameTime())
            {
                if (Showing) yield break;
                _page.style.filter = Faded(left / FadeSeconds);
                yield return null;
            }
            _page.style.display = DisplayStyle.None;
            Covering = false;
        }

        /// <summary>Fades the finished picture. Plain opacity fades each shape, and the ones behind show through.</summary>
        private static List<FilterFunction> Faded(float opacity)
        {
            var fade = new FilterFunction(FilterFunctionType.Opacity);
            fade.AddParameter(new FilterParameter(opacity));
            return new List<FilterFunction> { fade };
        }

        private void Fly(float limit) => _poster.Flown = Mathf.Max(_poster.Flown, Mathf.Min(limit, _poster.Flown + FrameTime() / ShortestFlight));

        /// <summary>A frame that took long counts as a short one, so the rocket never jumps.</summary>
        private float FrameTime()
        {
            float now = Time.realtimeSinceStartup, took = Mathf.Min(now - _lastFrame, LongestFrame);
            _lastFrame = now;
            return took;
        }
    }
}
