using System;
using System.Collections;
using System.IO;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceRace.Base
{
    /// <summary>
    /// Plays the whole loop with a career of its own: changes the rocket, calls a launch off, flies a contract on
    /// autopilot, gets paid, crashes the next one and buys another. Saves pictures, checks the money, and quits.
    /// </summary>
    public sealed class LoopMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public double StartMoney, AfterFirst, AfterCrash;
            public string FirstOutcome = "", SecondOutcome = "";
            public bool PriceChanged, CalledOff, Paid, GaveBack, SaveMatches, CrashCost, BoughtAnother, ForecastWarned, LostFocus, Passed;
        }

        private const double TooLong = 700;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            yield return Click("New career");
            yield return AtBase();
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
            results.ForecastWarned = Everything<Label>().Any(label => label.ClassListContains("warning") && label.text.Contains("booster crashes"));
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
