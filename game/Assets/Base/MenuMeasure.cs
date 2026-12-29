using System.Collections;
using System.IO;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceRace.Base
{
    /// <summary>Opens every menu, changes a setting of each kind, and pauses a flight. Saves pictures, checks that each one worked, and quits.</summary>
    public sealed class MenuMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public int PosterFrames, Blinks, BrokenRockets;
            public bool SliderMoved, SwitchFlipped, ChoicePicked, KeyChanged, KeysSwapped, EscWentBack, PosterShown, PosterSteady, NewKeyWorks, HintsHidden, PauseHeld,
                PauseWasSilent, SettingsFromPause, Resumed, StartedAgain, Refunded, LostRocket, AskedFirst, KeptCareer, WentHome, ResetWorked, LostFocus, Passed;
        }

        private readonly Results _results = new Results();

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            yield return Wait(1.5f);
            yield return Watch(LaunchFlight.Scene, false);
            yield return Watch(CareerGame.BaseScene, true);
            yield return Watch(CareerGame.TitleScene, false);
            _results.PosterSteady = _results.Blinks == 0 && _results.BrokenRockets == 0;
            yield return Picture("01 title, no career");
            yield return ClickWithMouse("Practice");
            yield return Picture("02 practice");
            yield return ClickWithMouse("Back");

            yield return ClickWithMouse("Settings");
            yield return Wait(0.8f);
            yield return Picture("03 settings, sound");
            yield return ClickWithMouse(Everything<SliderInt>().ElementAt(1));
            _results.SliderMoved = Settings.Engines.Value > 40 && Settings.Engines.Value < 60;
            yield return ClickWithMouse(Everything<Button>().First(button => button.ClassListContains("switch")));
            _results.SwitchFlipped = !Settings.QuietInBackground.On;
            yield return Picture("04 settings, changed");
            yield return ClickWithMouse("Picture");
            yield return ClickWithMouse("60");
            _results.ChoicePicked = Settings.FrameLimit.Value == 60;
            yield return Picture("05 settings, picture");
            yield return ClickWithMouse("Flying");
            yield return ClickWithMouse(Everything<Button>().Last(button => button.ClassListContains("switch")));
            yield return Picture("06 settings, flying");
            yield return ClickWithMouse("Controls");
            yield return Picture("07 settings, controls");
            yield return ClickWithMouse("Change keys");
            yield return Wait(0.2f);
            yield return ClickWithMouse(Controls.Name(Act.Autopilot));
            yield return Picture("08 keys, waiting");
            yield return Press(Key.J);
            _results.KeyChanged = Controls.Name(Act.Autopilot) == "J";
            yield return ClickWithMouse(Controls.Name(Act.Assist));
            yield return Press(Key.J);
            _results.KeysSwapped = Controls.Name(Act.Assist) == "J" && Controls.Name(Act.Autopilot) == "H";
            yield return Picture("09 keys");
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            _results.EscWentBack = Everything<Button>().Any(button => button.text == "Quit");

            yield return ClickWithMouse("New career");
            _results.PosterShown = LoadingScreen.Showing;
            while (Everything<Poster>().First().Flown < 0.45f) yield return null;
            yield return Picture("10 loading");
            yield return AtBase();
            yield return ForecastIsIn();
            yield return Picture("11 base");

            double money = Career.Money;
            yield return Launch();
            yield return Press(Key.Escape);
            yield return Wait(0.2f);
            yield return Picture("12 paused on the pad");
            yield return ClickWithMouse("Back to base");
            yield return AtBase();
            _results.Refunded = Career.Money == money && Career.Launches == 0;

            yield return Launch();
            yield return Press(Key.H);
            _results.NewKeyWorks = Mission.Autopilot;
            _results.HintsHidden = !Settings.Hints.On;
            while (Mission.Time < 24) yield return null;
            yield return Picture("13 flying without hints");
            yield return Press(Key.Escape);
            double stopped = Mission.Time;
            _results.PauseWasSilent = AudioListener.pause;
            yield return Wait(0.6f);
            _results.PauseHeld = Mission.Time == stopped;
            yield return Picture("14 paused");
            yield return ClickWithMouse("Settings");
            yield return Wait(0.2f);
            yield return ClickWithMouse("Flying");
            yield return ClickWithMouse(Everything<Button>().Last(button => button.ClassListContains("switch")));
            yield return Picture("15 settings from pause");
            _results.SettingsFromPause = Settings.Hints.On;
            yield return ClickWithMouse("Done");
            yield return ClickWithMouse("Controls");
            yield return Wait(0.2f);
            yield return Picture("16 keys from pause");
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            yield return Wait(0.3f);
            _results.Resumed = Mission.Time > stopped && !AudioListener.pause;
            yield return Picture("17 resumed");

            double before = Career.Money, cost = Career.Last!.Cost;
            yield return Press(Key.Escape);
            yield return ClickWithMouse("Start again");
            _results.StartedAgain = Career.Money == before - cost && Mission.Upper.State.Phase == FlightPhase.Grounded && Time.timeScale == 1;
            Mission.Autopilot = true;
            while (Mission.Time < 5) yield return null;
            yield return Press(Key.Escape);
            yield return ClickWithMouse("Back to base");
            yield return AtBase();
            _results.LostRocket = Career.Money == before - cost && Career.Launches == 2;

            yield return ClickWithMouse("Title screen");
            yield return Until("the title", () => FindAnyObjectByType<TitleScreen>() != null && !LoadingScreen.Showing);
            yield return Wait(0.5f);
            yield return Picture("18 title");
            yield return ClickWithMouse("New career");
            _results.AskedFirst = Career.Launches == 2 && !LoadingScreen.Showing;
            yield return Picture("19 sure about starting over");
            yield return ClickWithMouse("Keep this one");
            _results.KeptCareer = Everything<Button>().Any(button => button.text == "Continue") && Career.Launches == 2;
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Booster landing");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Stock).Name);
            yield return Until("the booster", () => FindAnyObjectByType<BoosterFlight>() != null && !LoadingScreen.Showing);
            yield return Wait(0.5f);
            yield return Press(Key.Escape);
            yield return Wait(0.2f);
            yield return Picture("20 paused in practice");
            yield return ClickWithMouse("Back to title");
            yield return Until("the title", () => FindAnyObjectByType<TitleScreen>() != null && !LoadingScreen.Showing);
            _results.WentHome = true;
            Settings.Reset();
            _results.ResetWorked = Settings.Engines.Value == 100 && Controls.Name(Act.Assist) == "H" && Controls.Name(Act.Autopilot) == "P";

            _results.LostFocus = LostFocus;
            _results.Passed = typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus")
                .All(check => (bool)check.GetValue(_results));
            _results.Save(SavePath);
            Debug.Log($"Menus {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        /// <summary>Goes to a scene and looks for anything that blinks, from the first frame of the poster until it's gone.</summary>
        /// <param name="paced">In step with the screen, or as fast as it goes.</param>
        private IEnumerator Watch(string scene, bool paced)
        {
            RunInfo.PaceToScreen(paced);
            var watch = new BlinkWatch();
            LoadingScreen.Go(scene);
            for (float left = 0.6f; left > 0; left -= LoadingScreen.Showing ? 0 : Time.unscaledDeltaTime)
            {
                yield return new WaitForEndOfFrame();
                watch.Keep(LoadingScreen.Showing ? Everything<Poster>().First().Rocket : (Vector2?)null);
                yield return null;
            }
            _results.PosterFrames += watch.Frames;
            string path = $"{Path.ChangeExtension(SavePath, null)} {scene}";
            _results.Blinks += watch.Count(path);
            _results.BrokenRockets += watch.CountBrokenRockets(path);
            RunInfo.PaceToScreen(false);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }
}
