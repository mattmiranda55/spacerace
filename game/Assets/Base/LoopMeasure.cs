using System;
using System.Collections;
using System.IO;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace SpaceRace.Base
{
    /// <summary>
    /// Plays the whole loop with a career of its own: changes the rocket, calls a launch off, flies a contract on
    /// autopilot, gets paid, crashes the next one and buys another. Saves pictures, checks the money, and quits.
    /// </summary>
    public sealed class LoopMeasure : MeasureRun
    {
        private sealed class Results : RunInfo
        {
            public double StartMoney, AfterFirst, AfterCrash;
            public string FirstOutcome = "", SecondOutcome = "";
            public bool PriceChanged, CalledOff, Paid, GaveBack, SaveMatches, CrashCost, BoughtAnother, ForecastWarned, LostFocus, Passed;
        }

        private const double TooLong = 700;
        private const float WaitAtMost = 15;

        private LaunchFlight? _launch;

        private static Career Career => CareerGame.Career!;
        private Mission Mission => _launch!.Mission!;

        public new void Begin(string path)
        {
            DontDestroyOnLoad(gameObject);
            if (File.Exists(CareerGame.SavePath)) File.Delete(CareerGame.SavePath);
            base.Begin(path);
        }

        public override void Take(HandFlight flight)
        {
            base.Take(flight);
            _launch = (LaunchFlight)flight;
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            var results = new Results { StartMoney = Career.Money };
            string price = Find("Launch for").text;
            yield return ClickWithMouse("1 medium tank");
            results.PriceChanged = Find("Launch for").text != price;
            yield return Click("1 short tank");
            yield return ForecastIsIn();
            yield return Picture("1 base");

            yield return Launch();
            RealTime(false);
            yield return Press(Key.B);
            yield return AtBase();
            results.CalledOff = Career.Money == results.StartMoney && Career.Launches == 0;

            yield return Launch();
            yield return Picture("2 on the pad");
            yield return Press(Key.P);
            Hold(Key.T);
            yield return UntilOver();
            Hold();
            yield return Picture("3 flown");
            results.FirstOutcome = $"{Last(Mission.Upper)} / {Last(Mission.Booster!)}";
            results.Paid = Career.Last!.Paid > 0;
            results.GaveBack = Career.Last.GivenBack > 0;
            yield return Press(Key.B);
            yield return AtBase();
            results.AfterFirst = Career.Money;
            results.SaveMatches = Flight.Career.FromJson(File.ReadAllText(CareerGame.SavePath)).ToJson() == Career.ToJson();
            yield return ForecastIsIn();
            yield return Picture("4 paid");

            yield return Click("Crop camera");
            yield return Click("1 long tank");
            yield return ForecastIsIn();
            results.ForecastWarned = Document.Query<Label>(className: "warning").ToList().Any(label => label.text.Contains("booster crashes"));
            yield return Picture("5 too small");
            yield return Launch();
            double before = Career.Money;
            yield return Press(Key.H);
            Hold(Key.Space);
            while (Mission.Time < 6) yield return null;
            Hold(Key.LeftCtrl);
            yield return UntilOver();
            Hold();
            yield return Picture("6 crashed");
            results.SecondOutcome = Last(Mission.Upper);
            results.CrashCost = Career.Money == before && Career.Last!.Paid == 0;
            double cost = Career.Last!.Cost;
            yield return Press(Key.R);
            results.BoughtAnother = Career.Money == before - cost && Mission.Time < 1 && Mission.Upper.State.Phase == FlightPhase.Grounded;
            yield return Press(Key.B);
            yield return AtBase();
            results.AfterCrash = Career.Money;

            results.LostFocus = LostFocus;
            results.Passed = results.PriceChanged && results.CalledOff && results.Paid && results.GaveBack && results.SaveMatches
                && results.ForecastWarned && results.CrashCost && results.BoughtAnother && results.AfterCrash == before;
            results.Save(SavePath);
            Debug.Log($"Loop {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        private static VisualElement Document => FindAnyObjectByType<UIDocument>().rootVisualElement;

        private static Button Find(string text) => Document.Query<Button>().ToList().First(button => button.text.StartsWith(text, StringComparison.Ordinal));

        private static IEnumerator Click(string text)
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

        private static IEnumerator ClickWithMouse(string text)
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>("Pretend mouse");
            VisualElement button = Find(text);
            Vector2 middle = button.worldBound.center * (Screen.height / button.panel.visualTree.worldBound.height);
            var at = new MouseState { position = new Vector2(middle.x, Screen.height - middle.y) };
            foreach (bool down in new[] { false, true, false })
            {
                InputSystem.QueueStateEvent(mouse, at.WithButton(MouseButton.Left, down));
                for (int i = 0; i < 3; i++) yield return null;
            }
            InputSystem.RemoveDevice(mouse);
        }

        private static IEnumerator ForecastIsIn() =>
            Until("the forecast", () => Document.Query<Label>().ToList().All(label => label.text != "Trying it out..."));

        private static IEnumerator Until(string what, Func<bool> done)
        {
            Debug.Log($"Waiting for {what}");
            int from = Time.frameCount;
            for (float started = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - started > WaitAtMost)
                    throw new InvalidOperationException($"Waited {WaitAtMost} s and {Time.frameCount - from} frames for {what}, in the {SceneManager.GetActiveScene().name} scene.");
                yield return null;
            }
        }

        private IEnumerator Launch()
        {
            _launch = null;
            yield return Click("Launch for");
            yield return Until("the pad", () => _launch != null && _launch.Mission != null);
            for (int i = 0; i < 3; i++) yield return null;
        }

        private static IEnumerator AtBase()
        {
            yield return Until("the base", () => FindAnyObjectByType<BaseScreen>() != null);
            for (int i = 0; i < 3; i++) yield return null;
        }

        private IEnumerator UntilOver()
        {
            while (!Mission.Over)
            {
                if (Mission.Time > TooLong) throw new InvalidOperationException($"The flight still wasn't over after {TooLong} s.");
                yield return null;
            }
            for (int i = 0; i < 3; i++) yield return null;
        }
    }
}
