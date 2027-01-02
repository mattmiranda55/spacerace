using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace SpaceRace.Base
{
    /// <summary>A run that starts at the title with no save and clicks its way through the menus.</summary>
    public abstract class ScreenMeasure : MeasureRun
    {
        private const float WaitAtMost = 15;

        private LaunchFlight? _launch;

        protected static Career Career => CareerGame.Career!;
        protected Mission Mission => _launch!.Mission!;

        public static void StartRun(string path)
        {
            var thing = new GameObject("Measure");
            DontDestroyOnLoad(thing);
            foreach (string save in new[] { CareerGame.SavePath, SavedStation.SavePath }) if (File.Exists(save)) File.Delete(save);
            string[] args = Environment.GetCommandLineArgs();
            ScreenMeasure run = args.Contains("-drive") ? thing.AddComponent<DriveMeasure>() : args.Contains("-walk") ? (ScreenMeasure)thing.AddComponent<WalkMeasure>() : args.Contains("-menus") ? thing.AddComponent<MenuMeasure>() : args.Contains("-vab") ? thing.AddComponent<WorkshopMeasure>()
                : args.Contains("-wide") ? thing.AddComponent<WideRocketMeasure>()
                : args.Contains("-reentry") ? thing.AddComponent<ReentryMeasure>()
                : args.Contains("-shiplanding") ? thing.AddComponent<LandingMeasure>()
                : args.Contains("-cargo") ? thing.AddComponent<CargoMeasure>()
                : args.Contains("-flicker") ? thing.AddComponent<FlickerMeasure>()
                : args.Contains("-crash") ? thing.AddComponent<CrashMeasure>()
                : args.Contains("-swing") ? thing.AddComponent<SwingMeasure>()
                : args.Contains("-exhaust") ? thing.AddComponent<ExhaustMeasure>()
                : args.Contains("-heavy") ? thing.AddComponent<HeavyMeasure>()
                : args.Contains("-catch") ? thing.AddComponent<CatchMeasure>()
                : args.Contains("-crew") || args.Contains("-crewflight") || args.Contains("-crewdown") || args.Contains("-crewhome") || args.Contains("-crewship") || args.Contains("-crewout") || args.Contains("-crewdock") || args.Contains("-stationwalk") || args.Contains("-armroom") || args.Contains("-armride") ? thing.AddComponent<CrewMeasure>()
                : args.Contains("-arm") ? thing.AddComponent<ArmMeasure>()
                : args.Contains("-station") ? thing.AddComponent<StationMeasure>()
                : args.Contains("-climb") ? thing.AddComponent<ClimbMeasure>()
                : args.Contains("-heavypad") ? thing.AddComponent<HeavyPadMeasure>()
                : args.Contains("-staging") ? thing.AddComponent<StagingMeasure>()
                : args.Contains("-vablanding") ? thing.AddComponent<VabLandingMeasure>()
                : args.Contains("-vabflight") ? (ScreenMeasure)thing.AddComponent<VabFlightMeasure>() : thing.AddComponent<LoopMeasure>();
            run.Begin(path);
        }

        public override void Take(HandFlight flight)
        {
            base.Take(flight);
            _launch = flight as LaunchFlight;
        }

        /// <summary>Every label, button and so on that's on screen, whichever menu it's in.</summary>
        protected static IEnumerable<T> Everything<T>() where T : VisualElement =>
            FindObjectsByType<UIDocument>().SelectMany(document => document.rootVisualElement.Query<T>().ToList());

        protected static Button Find(string text)
        {
            Button? found = Everything<Button>().FirstOrDefault(button => button.name == text || button.text.StartsWith(text, StringComparison.Ordinal));
            return found ?? throw new InvalidOperationException($"No button says {text}. These do: {string.Join(", ", Everything<Button>().Select(button => button.text == "" ? button.name : button.text))}.");
        }

        protected static IEnumerator Click(string text)
        {
            Button button = Find(text);
            using (NavigationSubmitEvent press = NavigationSubmitEvent.GetPooled())
            {
                press.target = button;
                button.SendEvent(press);
            }
            // A button pressed from the keyboard stays down for a moment before it acts.
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) yield return null;
        }

        protected static IEnumerator ClickWithMouse(string text) => ClickWithMouse(Find(text));

        /// <summary>
        /// Clicks whatever is on top at a button's middle, and complains if that isn't the button. It goes straight to the
        /// screen, because Unity ignores the mouse while someone uses another window.
        /// </summary>
        protected static IEnumerator ClickWithMouse(VisualElement button)
        {
            Vector2 middle = button.worldBound.center;
            foreach (IPanel panel in FindObjectsByType<UIDocument>().OrderByDescending(document => document.panelSettings.sortingOrder).ThenByDescending(document => document.sortingOrder).Select(document => document.rootVisualElement.panel))
            {
                VisualElement? top = panel.Pick(middle);
                if (top == null) continue;
                if (top != button && !button.Contains(top)) throw new InvalidOperationException($"{top.GetType().Name} \"{top.name}\" covers the button at {middle}.");
                break;
            }
            using (PointerDownEvent down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = middle, clickCount = 1 })) button.panel.visualTree.SendEvent(down);
            for (int i = 0; i < 3; i++) yield return null;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = middle, clickCount = 1 })) button.panel.visualTree.SendEvent(up);
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>Drags something from its middle to a point of the panel.</summary>
        /// <param name="held">Runs with the button still down, or null.</param>
        protected static IEnumerator DragWithMouse(VisualElement thing, Vector2 to, Func<IEnumerator>? held = null)
        {
            Vector2 from = thing.worldBound.center;
            VisualElement tree = thing.panel.visualTree;
            using (PointerDownEvent down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = from, clickCount = 1 })) tree.SendEvent(down);
            for (int i = 1; i <= 10; i++)
            {
                yield return null;
                using (PointerMoveEvent move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseDrag, mousePosition = Vector2.Lerp(from, to, i / 10f) })) tree.SendEvent(move);
            }
            yield return null;
            if (held != null) yield return held();
            using (PointerUpEvent up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = to, clickCount = 1 })) tree.SendEvent(up);
            for (int i = 0; i < 3; i++) yield return null;
        }

        protected static IEnumerator ForecastIsIn() =>
            Until("the forecast", () => Everything<Label>().All(label => label.text != "Trying it out..."));

        protected static IEnumerator Until(string what, Func<bool> done, float atMost = WaitAtMost)
        {
            Debug.Log($"Waiting for {what}");
            int from = Time.frameCount;
            for (float started = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - started > atMost)
                    throw new InvalidOperationException($"Waited {atMost} s and {Time.frameCount - from} frames for {what}, in the {SceneManager.GetActiveScene().name} scene.");
                yield return null;
            }
        }

        protected IEnumerator Launch()
        {
            _launch = null;
            yield return Click("Launch for");
            yield return Until("the pad", () => _launch != null && _launch.Mission != null && !LoadingScreen.Showing);
            for (int i = 0; i < 3; i++) yield return null;
        }

        protected static IEnumerator AtBase()
        {
            yield return Until("the base", () => FindAnyObjectByType<BaseScreen>() != null && !LoadingScreen.Showing);
            for (int i = 0; i < 3; i++) yield return null;
        }
    }
}
