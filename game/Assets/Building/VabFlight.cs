using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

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

        private static string Keys => $"{Controls.Name(Act.LetGo)}  next stage\n{Controls.Name(Act.Up)} / {Controls.Name(Act.Down)}  throttle up / down\n{Controls.Lean}  swing the nose\n"
            + $"{Controls.Name(Act.Engines)}  nine engines or one\n{Controls.Name(Act.Legs)}  legs down\n{Controls.Name(Act.Fins)}  fins out\n{Controls.Name(Act.Faster)}  hold to go faster\n"
            + $"{Controls.Name(Act.TryAgain)}  try again\n{Controls.Name(Act.Leave)}  back to the VAB";

        private BuiltRocket _rocket = null!;
        private FlyingModel[] _models = null!;
        private bool _fast;

        public BuiltLaunch Launch { get; private set; } = null!;
        protected override HandControls Pilot => Launch.Hands;
        protected override int MostRockets => _models.Length;
        protected override double Pace => _fast ? FastPace : 1;
        protected override string Home => CareerGame.WorkshopScene;

        private void Start()
        {
            _rocket = Next ?? throw new InvalidOperationException("There's no rocket to fly. Launch one from the VAB.");
            _models = BuiltModel.Of(_rocket, new PartShelf(Paints), Paints);
            Begin(Math.Max(20, _rocket.Height * 2.2));
        }

        protected override FlightView NewView()
        {
            Launch = new BuiltLaunch(_rocket, CelestialBody.Earth, GroundSite.Homebase);
            return new BuiltView(new BuiltClock(Launch), _models, Scenery);
        }

        protected override void Measure(string path) => throw new InvalidOperationException("A measuring run gets here through the VAB.");

        protected override void GoElsewhere(Keyboard keys)
        {
            if (keys.Pressed(Act.Leave)) GoHome();
        }

        protected override void Press(Keyboard keys)
        {
            BuiltFlight rocket = Launch.Rocket;
            if (keys.Pressed(Act.LetGo)) rocket.NextStage();
            if (keys.Pressed(Act.Engines)) rocket.State.LandingEngines = !rocket.State.LandingEngines;
            if (keys.Pressed(Act.Legs)) rocket.UnfoldLegs();
            if (keys.Pressed(Act.Fins)) rocket.PutGridFinsOut();
            _fast = keys.Held(Act.Faster) && !keys.Held(Act.Up) && !rocket.Burning && rocket.State.Phase == FlightPhase.Flying;
            View.Chase.Focus += (rocket.Middle - View.Chase.Focus) * (1 - Math.Exp(-Time.deltaTime / FocusLag));
        }

        protected override void DrawInstruments()
        {
            BuiltFlight rocket = Launch.Rocket;
            double bottom = Ascent.Periapsis(rocket);
            var (left, full) = rocket.Supply;
            string more = $"Engines  {(rocket.State.EngineOn ? Instruments.Throttle(rocket) : rocket.Burning ? "solid boosters only" : "off")}\nStage  {rocket.State.NextStage} / {rocket.Built.StageCount}\n"
                + $"Path tops out at  {Instruments.Distance(Math.Max(Ascent.Apoapsis(rocket), 0))}\nPath bottoms out  {(bottom < 0 ? "underground" : "at  " + Instruments.Distance(bottom))}";
            if (!rocket.Guided) more += "\nNothing aboard to steer it";
            Instruments.Readouts(rocket, left, full, more + (_fast ? FastText : ""));
            Instruments.Keys(Keys);
            Instruments.Message(Message(rocket));
        }

        private static string Message(BuiltFlight rocket)
        {
            if (Instruments.Outcome(rocket) is string outcome) return $"{outcome} Press {Controls.Name(Act.TryAgain)} to try again.";
            if (rocket.State.Phase != FlightPhase.Grounded) return "";
            if (rocket.Burning) return rocket.State.Throttle == 1 ? "Too heavy to lift off." : "";
            return Settings.Hints.On ? $"Press {Controls.Name(Act.LetGo)} to launch." : "";
        }
    }
}
