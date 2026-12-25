using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    /// <summary>A rocket straight from the VAB, flown by hand from the pad.</summary>
    public sealed class VabFlight : HandFlight
    {
        public const string Scene = "VabFlight";
        /// <summary>Seconds the camera takes to look at the middle of what's left when part of the rocket goes.</summary>
        private const double FocusLag = 0.5;

        /// <summary>What to fly. The VAB sets it on the way here.</summary>
        public static BuiltRocket? Next;

        private static readonly (Act act, string does)[] Keys = { (Act.LetGo, "Next stage"), (Act.Up, "Throttle up"), (Act.Down, "Throttle down"), (Act.Engines, "Nine engines or one"),
            (Act.Legs, "Legs"), (Act.Fins, "Fins"), (Act.Faster, "Faster"), (Act.TryAgain, "Try again"), (Act.Leave, "Back to the VAB") };

        private BuiltRocket _rocket = null!;
        private FlyingModel[] _models = null!;
        private bool _fast;
        private Timeline _timeline = null!;

        protected override string Title => _rocket.Name;

        public BuiltLaunch Built { get; private set; } = null!;
        protected override HandControls Pilot => Built.Hands;
        protected override int MostRockets => _models.Length;
        protected override double Pace => _fast ? FastPace : 1;
        protected override string Home => CareerGame.WorkshopScene;

        private void Start()
        {
            _rocket = Next ?? throw new InvalidOperationException("There's no rocket to fly. Launch one from the VAB.");
            _models = BuiltModel.Of(_rocket, new PartShelf(Paints), Paints);
            Begin(Math.Clamp(_rocket.Height * 2.2, 20, 120));
        }

        protected override FlightView NewView()
        {
            _timeline = new Timeline(Array.Empty<Milestone>());
            Built = new BuiltLaunch(_rocket, CelestialBody.Earth, GroundSite.Homebase);
            return new BuiltView(new BuiltClock(Built), _models, Scenery);
        }

        protected override void Measure(string path) => throw new InvalidOperationException("A measuring run gets here through the VAB.");

        protected override void GoElsewhere(Keyboard keys)
        {
            if (keys.Pressed(Act.Leave)) GoHome();
        }

        protected override void Press(Keyboard keys)
        {
            BuiltFlight rocket = Built.Rocket;
            bool waiting = rocket.State.NextStage == 0 && rocket.State.Phase == FlightPhase.Grounded;
            if (waiting && keys.Pressed(Act.Down)) Countdown.Stop();
            if (keys.Pressed(Act.LetGo))
            {
                if (waiting) Countdown.Start();
                else rocket.NextStage();
            }
            if (keys.Pressed(Act.Engines)) rocket.State.LandingEngines = !rocket.State.LandingEngines;
            if (keys.Pressed(Act.Legs)) rocket.UnfoldLegs();
            if (keys.Pressed(Act.Fins)) rocket.PutGridFinsOut();
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && !rocket.Burning && rocket.State.Phase == FlightPhase.Flying;
            View.Chase.Focus += (rocket.Middle - View.Chase.Focus) * (1 - Math.Exp(-Time.deltaTime / FocusLag));
        }

        protected override void Launch() => Built.Rocket.NextStage();

        protected override void DrawInstruments()
        {
            BuiltFlight rocket = Built.Rocket;
            var (left, full) = rocket.Supply;
            double now = SecondsIn ?? -Countdown.Left;
            Overlay.Left.Show(rocket, "ROCKET", rocket.Guided ? "" : "NO GUIDANCE", true);
            Overlay.Left.Mark(rocket, null);
            Overlay.Left.Fuel(full > 0 ? left / full : -1, null);
            Overlay.Path.style.display = DisplayStyle.Flex;
            Overlay.Path.Show(rocket);
            Overlay.Timeline.Show(_timeline.Read(rocket, now), now, _fast ? FastText : "");
            Overlay.Keys(Controls.Caps(new[] { (Controls.Lean, "Steer") }, Keys));
            Overlay.Message(Message(rocket));
        }

        private string Message(BuiltFlight rocket)
        {
            if (Instruments.Outcome(rocket) is string outcome) return $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again.";
            if (rocket.State.Phase != FlightPhase.Grounded) return "";
            if (rocket.Burning) return rocket.State.Throttle == 1 ? "Too heavy to lift off." : "";
            return Settings.Hints.On && !Countdown.Running ? $"Press {Controls.Name(Act.LetGo)} to launch." : "";
        }
    }
}
