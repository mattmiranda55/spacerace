using System;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using SpaceRace.Walking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace SpaceRace.Base
{
    /// <summary>The first scene. It also sends measuring runs where they need to go.</summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        /// <summary>How far across the screen the rocket stands, beside the title and beside the wider settings.</summary>
        private const float BesideTitle = 0.725f, BesideSettings = 0.87f;
        private const float SlidesIn = 0.15f;

        [SerializeField] private Camera _lens = null!;
        [SerializeField] private Light _sun = null!;
        [SerializeField] private Paints _paints = null!;

        private MenuPages? _pages;
        private RocketStand? _stand;
        private float _across = BesideTitle;
        private string? _problem;

        private void Start()
        {
            if (StartScene.Take() is string other)
            {
                SceneManager.LoadScene(other);
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            CareerGame.Home = CareerGame.TitleScene;
            _stand = new RocketStand(_lens, _sun, _paints, 4.7, -0.14, 38);
            _stand.Show(CareerGame.Parts.Build(RocketPlan.Stock));
            Aim();
            if (MeasureRun.Going == null && RunInfo.PathAfter("-measure") is string path) ScreenMeasure.StartRun(path);
            _problem = CareerGame.TryLoad();
            _pages = new MenuPages("Title");
            _pages.Open(Main());
        }

        private void Update()
        {
            if (_pages == null || LoadingScreen.Showing) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) _pages.Back();
            float goal = _pages.Showing is TitlePage ? BesideTitle : BesideSettings;
            _across = Mathf.Lerp(_across, goal, 1 - Mathf.Exp(-Time.unscaledDeltaTime / SlidesIn));
            Aim();
        }

        /// <summary>Slides the picture sideways without turning the camera, which would lean the tower.</summary>
        private void Aim() => _stand!.Aim(_across);

        private VisualElement Main()
        {
            bool started = CareerGame.HasSave;
            var page = new TitlePage(Slip());
            if (started) page.Choices.Add(Widgets.Pill("Continue", "", GoToBase, "pick"));
            else page.Choices.Add(Widgets.Pill("New career", "", StartOver, "pick"));
            if (started) page.Choices.Add(Widgets.Pill("New career", "", () => _pages!.Open(SureAboutStartingOver())));
            page.Choices.Add(Widgets.Pill("Sandbox", "", () => LoadingScreen.Go(CareerGame.WorkshopScene)));
            page.Choices.Add(Widgets.Pill("Explore", "", () => LoadingScreen.Go(OnFoot.Scene)));
            page.Choices.Add(Widgets.Pill("Practice", "", () => _pages!.Open(Practice())));
            page.Choices.Add(Widgets.Pill("Settings", "", () => _pages!.Open(new SettingsPage(_pages))));
            page.Choices.Add(Widgets.Pill("Quit", "", Application.Quit));
            return page;
        }

        private VisualElement Practice()
        {
            var page = new TitlePage(null);
            page.Choices.Add(Widgets.Pill("Hopper", "", () => LoadingScreen.Go(HopperFlight.Scene), "pick"));
            page.Choices.Add(Widgets.Pill("Booster landing", "", () => _pages!.Open(WhichRocket(BoosterFlight.Scene))));
            page.Choices.Add(Widgets.Pill("Whole launch", "", () => _pages!.Open(WhichRocket(LaunchFlight.Scene))));
            page.Choices.Add(Widgets.Pill("Back", "", () => _pages!.Back()));
            return page;
        }

        private VisualElement WhichRocket(string scene)
        {
            var page = new TitlePage(null);
            foreach (string id in new[] { RocketPlan.Stock, RocketPlan.Medium })
                page.Choices.Add(Widgets.Pill(CareerGame.Parts.Design(id).Name, "", () =>
                {
                    LaunchFlight.Design = id;
                    LoadingScreen.Go(scene);
                }, id == RocketPlan.Stock ? new[] { "pick" } : new string[0]));
            if (scene == LaunchFlight.Scene)
                page.Choices.Add(Widgets.Pill(CareerGame.Parts.Design(RocketPlan.Crew).Name, "", () =>
                {
                    LaunchFlight.Design = RocketPlan.Crew;
                    LoadingScreen.Go(scene);
                }));
            // It stages while its engines burn, which only rockets from the VAB can do.
            if (scene == LaunchFlight.Scene)
                foreach (string id in new[] { RocketPlan.Heavy, RocketPlan.HeavyOnLegs })
                    page.Choices.Add(Widgets.Pill(CareerGame.Parts.Design(id).Name, "", () => VabFlight.Go(new BuiltRocket(SavedRockets.OpenStock(id)), CareerGame.TitleScene)));
            page.Choices.Add(Widgets.Pill("Back", "", () => _pages!.Back()));
            return page;
        }

        private VisualElement SureAboutStartingOver()
        {
            var page = new TitlePage(Slip());
            page.AddToClassList("warned");
            page.Add(Widgets.Text("This ends the career you have now. Its save is kept as career.old.json.", "warning"));
            page.Choices.Add(Widgets.Pill("Start a new career", "", StartOver));
            page.Choices.Add(Widgets.Pill("Keep this one", "", () => _pages!.Back(), "pick"));
            return page;
        }

        private static void GoToBase() => LoadingScreen.Go(CareerGame.BaseScene);

        private static void StartOver()
        {
            CareerGame.StartOver();
            GoToBase();
        }

        /// <summary>How the career stands, or null when there's none to show.</summary>
        private VisualElement? Slip()
        {
            if (!CareerGame.HasSave) return null;
            VisualElement paper = Widgets.Box("slip-paper", Widgets.Text(_problem == null ? "Your career" : "This save can't be read", "slip-title"));
            if (_problem == null)
            {
                Career career = CareerGame.Career!;
                paper.Add(Line(career.Money < 0 ? "Owed to the bank" : "In the bank", Instruments.Dollars(Math.Abs(career.Money))));
                paper.Add(Line("Launches", career.Launches.ToString()));
                if (career.Last != null) paper.Add(Line("Last contract", CareerGame.Find(career.Last.Contract).Name));
            }
            else paper.Add(Widgets.Text("Continue shows what's wrong.", "slip-name"));
            return Widgets.Box("slip", Widgets.Box("slip-shadow"), paper);
        }

        private static VisualElement Line(string name, string value) =>
            Widgets.Box("slip-row", Widgets.Text(name, "slip-name"), Widgets.Text(value, "slip-value"));

        /// <summary>The sign, the place and a column of choices, over the picture.</summary>
        private sealed class TitlePage : VisualElement
        {
            public readonly VisualElement Choices = Widgets.Box("title-choices");

            public TitlePage(VisualElement? slip)
            {
                Add(Widgets.Sign("Space Race", "title-sign"));
                Add(Widgets.Box("star", new Drawn(DrawStar)));
                Add(Widgets.Text("Cape Hatteras, North Carolina", "place"));
                Add(Choices);
                if (slip != null) Add(slip);
                Add(Widgets.Text(Application.version, "version"));
            }

            private static void DrawStar(Painter2D painter, Vector2 size)
            {
                const float tip = 58, dent = 7;
                Drawn.Polygon(painter, MenuLook.Mustard, new[]
                {
                    new Vector2(0, -tip), new Vector2(dent, -dent), new Vector2(tip, 0), new Vector2(dent, dent),
                    new Vector2(0, tip), new Vector2(-dent, dent), new Vector2(-tip, 0), new Vector2(-dent, -dent),
                }.Select(corner => corner + size / 2).ToArray());
            }
        }
    }
}
