using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>A whole launch: the satellite goes to orbit and the booster comes back to the pad. The player flies one and can swap.</summary>
    public sealed class LaunchFlight : HandFlight
    {
        public const string Scene = "Launch";

        /// <summary>Seconds the camera takes to look at the middle of what's left when part of the rocket goes.</summary>
        private const double FocusLag = 0.5;
        /// <summary>Going faster stops this long before the next burn, in seconds.</summary>
        private const double SlowBeforeBurn = 10;

        private Rocket _rocket = null!;
        private RocketModel _upper = null!, _booster = null!;
        private LaunchPanel _panel = null!;
        private bool _fast;

        public Mission? Mission { get; private set; }
        protected override HandControls Pilot => Mission!.Hands;
        protected override double Pace => _fast ? FastPace : 1;

        private void Start()
        {
            _rocket = StockParts.Load().Build("OR-1");
            _upper = new RocketModel(_rocket, Paints);
            _booster = new RocketModel(_rocket.Alone(0), Paints);
            _panel = new LaunchPanel(GroundSite.Homebase);
            Begin(45);
        }

        protected override FlightView NewView()
        {
            _panel.Restart();
            Mission = new Mission(_rocket, CelestialBody.Earth, GroundSite.Homebase, Mission?.AscentAssist != false, Mission?.LandingAssist != false);
            return new MissionView(new MissionClock(Mission), _upper, _booster, Pad, Ground, Lens);
        }

        protected override void Measure(string path) => gameObject.AddComponent<LaunchMeasure>().Begin(this, path);

        protected override void Press(Keyboard keys)
        {
            Mission mission = Mission!;
            if (keys.tabKey.wasPressedThisFrame) Swap();
            if (keys.pKey.wasPressedThisFrame) mission.Autopilot = !mission.Autopilot;
            if (keys.hKey.wasPressedThisFrame) mission.Assist = !mission.Assist;
            if (keys.xKey.wasPressedThisFrame && mission.Flown == MissionHalf.Upper) mission.Separate();
            if (mission.Flown == MissionHalf.Booster && !mission.Assist && !mission.Autopilot) BoosterFlight.PressBoosterKeys(keys, mission.Current);
            _fast = keys.tKey.isPressed && !keys.spaceKey.isPressed && NothingToDo(mission);

            ChaseCamera chase = View.Chase;
            chase.Focus += (View.Rocket.Middle(Flight.State) - chase.Focus) * (1 - Math.Exp(-Time.deltaTime / FocusLag));
        }

        private void Swap()
        {
            Mission mission = Mission!;
            if (!mission.SwitchTo(mission.Flown == MissionHalf.Upper ? MissionHalf.Booster : MissionHalf.Upper)) return;
            _panel.Restart();
            WriteTextNow();
            View.Chase.Focus = View.Rocket.Middle(Flight.State);
            Face(mission.Flown == MissionHalf.Upper ? Ascent.Ahead(Flight.State) : Touchdown.Predict(Flight).MissTo(GroundSite.Homebase, Flight));
        }

        private static bool NothingToDo(Mission mission)
        {
            if (mission.Booster == null || mission.Upper.State.EngineOn || mission.Booster.State.EngineOn) return false;
            bool boosterWaits = mission.Booster.State.Phase != FlightPhase.Flying || mission.Booster.Altitude > BoosterPanel.LongFallAbove;
            bool upperWaits = mission.Upper.State.Phase == FlightPhase.Crashed || Ascent.InOrbit(mission.Upper)
                || Ascent.SecondsToRounding(mission.Upper) > SlowBeforeBurn;
            return boosterWaits && upperWaits;
        }

        protected override void DrawMarks() => _panel.DrawMarks(View, Mission!, Instruments);

        protected override void DrawInstruments()
        {
            if (Mission != null) _panel.Write(Mission, Instruments, _fast ? FastText : "");
        }
    }
}
