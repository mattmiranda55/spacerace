using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace SpaceRace.Base
{
    /// <summary>Between flights: pick a contract, change the rocket to suit it, and launch.</summary>
    public sealed class BaseScreen : MonoBehaviour
    {
        [SerializeField] private UIDocument _document = null!;
        [SerializeField] private StyleSheet _style = null!;
        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;

        private readonly Forecast _forecast = new Forecast();
        private RocketStand _stand = null!;
        private VisualElement _page = null!;
        private Label? _forecastText;
        private RocketPlan _plan = null!;
        private Contract? _contract;
        private bool _sureAboutStartingOver;

        private void Start()
        {
            if (StartScene.Take() is string other)
            {
                SceneManager.LoadScene(other);
                enabled = false;
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            _stand = new RocketStand(_lens, _sun, _paints);
            _stand.Show(CareerGame.Parts.Build(RocketPlan.Stock));
            _page = _document.rootVisualElement;
            _page.styleSheets.Add(_style);
            if (MeasureRun.Going == null && RunInfo.PathAfter("-measure") is string path)
                new GameObject("Loop measure").AddComponent<LoopMeasure>().Begin(path);
            if (CareerGame.Career != null || TryLoad()) ShowCareer();
        }

        private void OnDestroy() => _forecast.Stop();

        private bool TryLoad()
        {
            try
            {
                CareerGame.Load();
                return true;
            }
            catch (Exception e) when (e is JsonException || e is InvalidOperationException)
            {
                Debug.LogException(e);
                VisualElement page = NewPage();
                page.Add(Text("The save can't be read", "title"));
                page.Add(Text($"{e.Message}\n\nThe file is {CareerGame.SavePath}. Starting a new career keeps it as career.old.json."));
                page.Add(Action("Start a new career", () => { CareerGame.StartOver(); ShowCareer(); }));
                return false;
            }
        }

        private void ShowCareer()
        {
            _plan = CareerGame.Career!.Plan.Copy();
            _contract = CareerGame.Career.Open(CareerGame.Contracts).FirstOrDefault();
            _sureAboutStartingOver = false;
            Show();
        }

        private void Show()
        {
            Career career = CareerGame.Career!;
            VisualElement page = NewPage();
            page.Add(Text(career.Money < 0 ? $"You owe the bank {Instruments.Dollars(-career.Money)}" : Instruments.Dollars(career.Money), "title"));
            if (career.Money < 0) page.Add(Text("There's no interest, and you can still launch.", "quiet"));
            if (career.Last != null) page.Add(Text(HowItWent(career.Last)));

            page.Add(Text("Contracts", "heading"));
            VisualElement row = Row();
            foreach (Contract contract in career.Open(CareerGame.Contracts))
                row.Add(Choice(Describe(contract), contract == _contract, () => _contract = contract, "contract"));
            page.Add(row);
            string done = string.Join(", ", career.Done.Select(id => CareerGame.Find(id).Name));
            if (done != "") page.Add(Text($"Done: {done}", "quiet"));
            if (_contract == null) page.Add(Text("Every contract is done. There are no more yet."));
            else ShowRocket(page, _contract);

            VisualElement foot = Row();
            foot.AddToClassList("foot");
            foot.Add(Text("Practice, free", "quiet"));
            foot.Add(Action("Hopper", () => SceneManager.LoadScene(HopperFlight.Scene)));
            foot.Add(Action("Booster landing", () => SceneManager.LoadScene(BoosterFlight.Scene)));
            foot.Add(Action("Whole launch", () => SceneManager.LoadScene(LaunchFlight.Scene)));
            VisualElement gap = new VisualElement();
            gap.AddToClassList("gap");
            foot.Add(gap);
            foot.Add(Action(_sureAboutStartingOver ? "Click again to give up this career" : "Start a new career", StartOver));
            page.Add(foot);
        }

        private void ShowRocket(VisualElement page, Contract contract)
        {
            page.Add(Text("Rocket", "heading"));
            page.Add(Tanks("First stage", RocketPlan.FirstStages, _plan.FirstStage, id => _plan.FirstStage = id));
            page.Add(Tanks("Second stage", RocketPlan.SecondStages, _plan.SecondStage, id => _plan.SecondStage = id));
            VisualElement row = Row();
            row.Add(Text("Booster"));
            row.Add(Choice("Comes back, with legs and fins", _plan.ComesBack, () => _plan.ComesBack = true));
            row.Add(Choice("Thrown away", !_plan.ComesBack, () => _plan.ComesBack = false));
            page.Add(row);

            Rocket rocket = CareerGame.Build(_plan, contract);
            _stand.Show(rocket);
            var bill = new Bill(rocket);
            string back = _plan.ComesBack ? $" Landing the booster gives back {Instruments.Dollars(bill.Booster * Career.GivenBackForBooster)}." : "";
            page.Add(Text($"First stage {Instruments.Dollars(bill.Booster)}, second stage {Instruments.Dollars(bill.SecondStage)}, propellant {Instruments.Dollars(bill.Propellant)}.{back}"));

            page.Add(Text("On autopilot", "heading"));
            _forecastText = Text("");
            page.Add(_forecastText);
            _forecast.Ask(rocket, contract, _plan);
            ShowForecast();

            VisualElement launch = Action($"Launch for {Instruments.Dollars(bill.Total)}", () =>
            {
                CareerGame.Launch(contract, _plan);
                SceneManager.LoadScene(LaunchFlight.Scene);
            });
            launch.name = "launch";
            launch.AddToClassList("launch");
            page.Add(launch);
        }

        private void Update()
        {
            if (_forecast.JustFinished()) ShowForecast();
        }

        private void ShowForecast()
        {
            DryRun? run = _forecast.Result;
            _forecastText!.EnableInClassList("warning", run != null && (!run.MeetsContract || _plan.ComesBack && !run.BoosterLands));
            _forecastText.text = run == null ? "Trying it out..." : SatelliteForecast(run) + BoosterForecast(run);
        }

        private string SatelliteForecast(DryRun run) => run.MeetsContract ? "The satellite reaches its orbit."
            : run.ReachesOrbit ? "The satellite reaches orbit, but not the one in the contract. Try more propellant."
            : "The satellite doesn't reach orbit. Try more propellant.";

        private string BoosterForecast(DryRun run) => !_plan.ComesBack ? ""
            : run.BoosterLands ? FormattableString.Invariant($" The booster lands with {run.BoosterLeft:F0} kg of propellant left.")
            : " The booster crashes. Try a bigger first stage or a smaller second one.";

        private static string Describe(Contract c)
        {
            double mass = c.Satellite.Sum(id => CareerGame.Parts.Part(id).Mass);
            return FormattableString.Invariant($"{c.Name}, for {c.Customer}\n{mass:F0} kg to {c.Orbit / 1000:F0} km\nPays ") + Instruments.Dollars(c.Pays);
        }

        private static string HowItWent(LaunchRecord last)
        {
            string name = CareerGame.Find(last.Contract).Name;
            string satellite = last.Paid > 0 ? $"paid {Instruments.Dollars(last.Paid)}" : "wasn't delivered";
            string booster = last.GivenBack > 0 ? $"the booster gave back {Instruments.Dollars(last.GivenBack)}" : "the booster was lost";
            return $"Last flight: {name} {satellite}, and {booster}. The rocket cost {Instruments.Dollars(last.Cost)}, so you {(last.Profit < 0 ? "lost" : "made")} {Instruments.Dollars(Math.Abs(last.Profit))}.";
        }

        private void StartOver()
        {
            if (_sureAboutStartingOver)
            {
                CareerGame.StartOver();
                ShowCareer();
                return;
            }
            _sureAboutStartingOver = true;
            Show();
        }

        private VisualElement Tanks(string name, IEnumerable<RocketPlan.Tanks> choices, string picked, Action<string> pick)
        {
            VisualElement row = Row();
            row.Add(Text(name));
            foreach (RocketPlan.Tanks tanks in choices) row.Add(Choice(tanks.Name, tanks.Id == picked, () => pick(tanks.Id)));
            return row;
        }

        private Button Choice(string text, bool picked, Action pick, string? style = null)
        {
            var button = new Button(() => { pick(); Show(); }) { text = text };
            button.AddToClassList("choice");
            if (style != null) button.AddToClassList(style);
            button.EnableInClassList("picked", picked);
            return button;
        }

        private static Button Action(string text, Action act)
        {
            var button = new Button(act) { text = text };
            button.AddToClassList("action");
            return button;
        }

        private static Label Text(string text, string? style = null)
        {
            var label = new Label(text) { enableRichText = false };
            if (style != null) label.AddToClassList(style);
            return label;
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            return row;
        }

        private VisualElement NewPage()
        {
            _page.Clear();
            var page = new VisualElement();
            page.AddToClassList("base");
            _page.Add(page);
            return page;
        }
    }
}
