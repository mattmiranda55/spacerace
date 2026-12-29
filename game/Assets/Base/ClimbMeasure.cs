using System.Collections;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceRace.Base
{
    /// <summary>Has the autopilot fly a rocket with both adapters in it to orbit, and asks it to fly one that's too heavy. Saves pictures and quits.</summary>
    public sealed class ClimbMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public string Orbit = "", Said = "";
            public bool TookOver, InOrbit, GaveBack, SaidNo, StayedPut, LostFocus, Passed;
        }

        private static readonly string[] Narrowing = { "cluster_sl_96", "tank_medium_96", "tank_medium_96", "tank_medium_96", "adapter_96_46", "decoupler_46", "engine_vac_46", "tank_medium_46", "guidance_46", "adapter_46_16", "nose_ogive_16" },
            TooHeavy = { "engine_sl_16", "tank_long_16", "tank_long_16", "tank_long_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_blunt_16" };

        private void Build(string[] parts) => Shop.Open(CraftFile.FromDesign(new DesignSpec { Id = "Test", Name = "Test", Stack = parts.Select(part => new StackEntry { Part = part }).ToList() }, CareerGame.Parts, 3));

        private static string Shown => string.Join(" ", Everything<Label>().Select(label => label.text));

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Sandbox");
            yield return AtVab();
            Build(Narrowing);
            yield return ClickWithMouse(Everything<Button>().First(button => button.name == "Couplers"));
            yield return Frames(200);
            yield return Picture("01 adapters in the VAB");
            yield return ToThePad();
            yield return Picture("02 on the pad");
            yield return Press(Key.P);
            yield return Until("the autopilot", () => Built.Autopilot);
            yield return FlyTo(6);
            results.TookOver = Built.Autopilot && Rocket.State.Phase == FlightPhase.Flying;
            yield return Picture("03 taking off");
            yield return FlyTo(60);
            yield return Picture("04 climbing");
            Time.captureDeltaTime = 0.1f;
            while (Built.Autopilot && Built.Time < 1_500) yield return null;
            RealTime(false);
            results.Orbit = $"{Ascent.Periapsis(Rocket) / 1000:F0} by {Ascent.Apoapsis(Rocket) / 1000:F0} km after {Built.Time:F0} s";
            results.InOrbit = Ascent.InOrbit(Rocket);
            results.GaveBack = !Built.Autopilot && Built.Hands is BuiltHandPilot;
            yield return Frames(10);
            yield return Picture("05 in orbit");
            yield return Press(Key.B);
            yield return AtVab();
            Build(TooHeavy);
            yield return Frames(200);
            yield return ToThePad();
            yield return Press(Key.P);
            yield return Until("an answer", () => Shown.Contains("autopilot can't"));
            results.Said = Everything<Label>().First(label => label.text.Contains("autopilot can't")).text;
            results.SaidNo = results.Said.Contains("too heavy");
            yield return Picture("06 too heavy");
            results.StayedPut = !Flight!.Countdown.Running && !Built.Autopilot && Rocket.State.NextStage == 0;

            results.LostFocus = LostFocus;
            results.Passed = results.TookOver && results.InOrbit && results.GaveBack && results.SaidNo && results.StayedPut;
            results.Save(SavePath);
            Debug.Log($"Autopilot {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }
    }
}
