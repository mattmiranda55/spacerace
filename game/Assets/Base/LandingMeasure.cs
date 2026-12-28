using System;
using System.Collections;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>
    /// Brings the large ship down twice with the real keys, and films it: by itself to the tower that has already caught its booster, and on
    /// its legs with a player who holds the throttle up. Both skip the climb: once the booster is off, the ship is put in orbit.
    /// </summary>
    public sealed class LandingMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed OnTheEngines = new FrameTimer.Speed(), Hanging = new FrameTimer.Speed();
            public string Catch = "", Landing = "";
            public double BoosterFromPad, RoomToTower = double.PositiveInfinity, FromMiddle, TonsLeft;
            public bool Caught, Landed, LostFocus, Passed;
        }

        private readonly Results _results = new Results();
        private bool Down => Rocket.State.Phase != FlightPhase.Flying;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            yield return ToOrbit(RocketPlan.Heavy);
            while (Built.Pieces[0].State.Phase == FlightPhase.Flying) yield return null;
            yield return Back(700);
            double until = double.PositiveInfinity;
            yield return Film("film a catch", 1, () =>
            {
                if (Down && double.IsInfinity(until)) until = Built.Time + 7;
                return Built.Time < until;
            }, () =>
            {
                if (!Down) _results.RoomToTower = Math.Min(_results.RoomToTower, CatchTower.Room(Rocket));
                Around(Rocket.HeightLeft, 110, -92);
            });
            _results.Caught = Rocket.State.Caught;
            _results.Catch = Rocket.Events[Rocket.Events.Count - 1].Detail;
            yield return From("1 pin on the rail", 24, 0.2, Rocket.Middle, -95);
            yield return Timed(timed => _results.Hanging = timed);
            BuiltFlight booster = Built.Pieces[0];
            _results.BoosterFromPad = (CelestialBody.Earth.PointAbove(GroundSite.LandingPad, 0, booster.State.Time) - booster.State.Position).Without(CelestialBody.Up(booster.State.Position)).Length;
            yield return From("2 booster on the landing pad", 560, 0.12, 20, 170);
            if (Environment.GetCommandLineArgs().Contains("-onlycatch"))
            {
                Finish(_results.Caught && _results.BoosterFromPad < 1 && _results.RoomToTower > 7);
                yield break;
            }

            yield return Press(Key.B);
            yield return Until("the title", () => !LoadingScreen.Covering && Flight == null);
            yield return Frames(30);
            yield return ToOrbit(RocketPlan.HeavyOnLegs);
            yield return Back(6_000);
            yield return Press(Key.P);
            if (Built.Home != null || !Rocket.State.BellyFirst) throw new InvalidOperationException("P didn't hand over the ship belly first.");
            Time.captureDeltaTime = 0.1f;
            while (Rocket.HeightLeft > 520) yield return null;
            yield return Film("film b flip by hand", 1, () => Rocket.HeightLeft > 90 && !Down, () =>
            {
                Around(Rocket.HeightLeft, 80, 60);
                if (!(Built.ComesDown?.FlipHeight(Rocket) is double flip) || Rocket.HeightLeft > flip) return;
                Hold(Key.Space);
            });
            yield return Timed(timed => _results.OnTheEngines = timed);
            until = double.PositiveInfinity;
            yield return Film("film c legs", 1, () =>
            {
                if (Down && double.IsInfinity(until)) until = Built.Time + 5;
                return Built.Time < until;
            }, () => Around(Rocket.HeightLeft, 80, 60));
            Hold();
            _results.Landed = Rocket.State.Phase == FlightPhase.Grounded;
            _results.Landing = Rocket.Events[Rocket.Events.Count - 1].Detail;
            _results.FromMiddle = (CelestialBody.Earth.PointAbove(Built.SpotOf(0)!.Value, 0, Rocket.State.Time) - Rocket.State.Position).Without(CelestialBody.Up(Rocket.State.Position)).Length;
            _results.TonsLeft = Rocket.Supply.left / 1000;
            yield return From("3 on its legs", 60, 0.12, Rocket.Middle - 8, 35);
            Finish(_results.Caught && _results.Landed && _results.BoosterFromPad < 1 && _results.RoomToTower > 7 && _results.FromMiddle < 8);
        }

        private void Finish(bool passed)
        {
            _results.LostFocus = LostFocus;
            _results.Passed = passed;
            _results.Save(SavePath);
            Debug.Log($"Landing the ship {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        private IEnumerator ToOrbit(string design)
        {
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(design).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
            yield return Press(Key.X);
            while (Flight!.Countdown.Running) yield return null;
            yield return FlyTo(12);
            Rocket.State.Propellant[0] = Rocket.Built.FullTank(0) * 0.3;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return FlyTo(Built.Time + 6);
            yield return Press(Key.LeftCtrl);
            Rocket.CutOff();
            Orbit();
        }

        /// <summary>Lets it fly itself home, down to some meters above where it's going.</summary>
        private IEnumerator Back(double height)
        {
            yield return Press(Key.P);
            if (Built.Home == null) throw new InvalidOperationException("P didn't start the way home.");
            Hold(Key.T);
            while (Built.Home.BurnsAt > Built.Time + 60) yield return null;
            Hold();
            Time.captureDeltaTime = 0.3f;
            while (Rocket.HeightLeft > height + 200) yield return null;
            Time.captureDeltaTime = 0.1f;
            while (Rocket.HeightLeft > height) yield return null;
        }

        /// <summary>From one side, so the swing is seen from beside it. It comes closer on the way down.</summary>
        private void Around(double height, double near, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            chase.Distance = near + Math.Clamp(height, 0, 500) * 0.12;
            chase.Pitch = 0.1;
            chase.Yaw = turn * Constants.Degree;
        }

        private IEnumerator Timed(Action<FrameTimer.Speed> done)
        {
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 3)
            {
                yield return null;
                timer.Tick();
            }
            done(timer.Read());
            RealTime(false);
        }
    }
}
