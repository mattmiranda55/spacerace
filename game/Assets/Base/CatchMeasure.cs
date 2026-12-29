using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>
    /// Launches the heavy lifter, swaps to its booster and brings it home to the tower's arms with the keys a player would use. Saves pictures,
    /// times the last of the way down and quits.
    /// </summary>
    public sealed class CatchMeasure : VabRun
    {
        /// <summary>The share of the booster's propellant left when the ship goes.</summary>
        private const double Kept = 0.3;
        /// <summary>Seconds after lift-off that it's steered over the sea.</summary>
        private const double LeanFrom = 25, LeanTo = 37;
        private const double DecideEvery = 0.1, TimedFrom = 400;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Landing = new FrameTimer.Speed(), Lowering = new FrameTimer.Speed();
            public string Landed = "";
            public double LeanedOver, Aside, TonsLeft;
            public bool Swapped, Caught, SetDown, LostFocus, Passed;
        }

        private BuiltFlight _booster = null!;

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Heavy).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return ToShow ? FilmLaunch() : Press(Key.X);
            // Over the sea, like any rocket on its way to orbit.
            yield return FlyTo(LeanFrom);
            Hold(Key.D);
            yield return FlyTo(LeanTo);
            Hold();
            while (Rocket.State.Propellant[0] > Rocket.Built.FullTank(0) * Kept) yield return null;
            results.LeanedOver = Vec3d.Angle(Rocket.Nose, CelestialBody.Up(Rocket.State.Position)) / Constants.Degree;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return Press(Key.Tab);
            _booster = Built.Pieces.Single();
            results.Swapped = Built.Flown == 1 && Built.Hands is BoosterHandPilot { LandingAssist: true };
            yield return Frames(10);
            yield return Picture("00 turning round");
            yield return ComeDown(results);
            Hold();
            results.Caught = _booster.State.Caught;
            results.Landed = $"{_booster.Events.Last().Kind}, {_booster.Events.Last().Detail}";
            results.Aside = BoosterPlayer.ToPad(_booster, LaunchPad.Raised.Site).Length;
            results.TonsLeft = _booster.Supply.left / 1000;
            if (results.Caught) yield return AfterTheCatch(results);
            else yield return Picture("06 not caught");

            results.LostFocus = LostFocus;
            results.Passed = results.Swapped && results.Caught && results.SetDown;
            results.Save(SavePath);
            Debug.Log($"Catch {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>From the countdown until it has to lean over: the water, the engines lighting, from the ground, and from above.</summary>
        private IEnumerator FilmLaunch()
        {
            Flight!.ShowOverlay(false);
            // The steering keys go by the way the camera looks, so it has to look the usual way again after this.
            double usual = Flight.View.Chase.Yaw;
            Hold(Key.X);
            yield return null;
            Hold();
            yield return Film("launch", 1, () => Built.Time < LeanFrom - 0.1, () =>
            {
                double left = Flight.Countdown.Running ? Flight.Countdown.Left : 0, t = Built.Time;
                if (left > 0.2) Aim(40 - left, 0.24, 2, -40 - 2 * left);
                else if (t < 3.6) Aim(62 + 5 * t, 0.10, 16 + 3 * t, -40);
                else if (t < 15) AimFromGround(LaunchPad.Raised.Site, 330, -40, -4, 25);
                else Aim(230, 0.45 - 0.01 * (t - 15), 10, -40 + 2.5 * (t - 15));
            });
            (Flight.View.Chase.Stand, Flight.View.Chase.Yaw) = (null, usual);
        }

        /// <summary>The last of the way down, from the ground and then from beside the arms, with the keys still pressed.</summary>
        private IEnumerator FilmCatch(Action steer)
        {
            double until = double.PositiveInfinity;
            bool close = false;
            yield return Film("caught", 1, () =>
            {
                if (_booster.State.Phase != FlightPhase.Flying && double.IsInfinity(until)) until = Built.Time + 7;
                return Built.Time < until;
            }, () =>
            {
                steer();
                close |= _booster.HeightLeft < 28;
                if (close) Aim(85, 0.16, 42, -62);
                else AimFromGround(LaunchPad.Raised.Site, 300, -40, 10, 30);
            });
            Flight!.View.Chase.Stand = null;
        }

        private IEnumerator ComeDown(Results results)
        {
            var pilot = (BoosterHandPilot)Built.Hands;
            var player = new BoosterPlayer(LaunchPad.Raised.Site);
            double decideAt = 0, from = Built.Time;
            FrameTimer? timer = null;
            var pictures = new Queue<(string name, Func<bool> now, Func<IEnumerator>? look)>(new (string, Func<bool>, Func<IEnumerator>?)[]
            {
                ("01 burning back", () => _booster.State.EngineOn && Built.Time > from + 12, null),
                ("02 falling", () => pilot.ComingDown && _booster.Altitude < 12_000, null),
                ("03 over the tower", () => _booster.HeightLeft < 60 && _booster.State.EngineOn, () => From("03 over the tower", 190, 0.05, 20, -40)),
                ("04 between the arms", () => _booster.HeightLeft < 12, () => From("04 between the arms", 60, 0.35, 50, -60)),
                ("05 arms closing", () => _booster.HeightLeft < 5, () => From("05 arms closing", 60, 0.35, 50, -60)),
            });
            void Steer()
            {
                if (_booster.State.Time < decideAt || _booster.State.Phase != FlightPhase.Flying) return;
                decideAt = _booster.State.Time + DecideEvery;
                Hold(player.Keys(_booster, pilot, Flight!.View.Chase.Yaw));
            }
            while (_booster.State.Phase == FlightPhase.Flying)
            {
                Steer();
                if (ToShow && pilot.ComingDown && _booster.HeightLeft < 900)
                {
                    yield return FilmCatch(Steer);
                    yield break;
                }
                if (timer == null && pilot.ComingDown && _booster.HeightLeft < TimedFrom)
                {
                    RealTime(true);
                    yield return Frames(3);
                    timer = new FrameTimer();
                }
                bool pictured = pictures.Count > 0 && pictures.Peek().now();
                if (pictured)
                {
                    var (name, _, look) = pictures.Dequeue();
                    yield return look == null ? Picture(name) : look();
                    // The first frames after a picture are slow because of the picture.
                    yield return Frames(3);
                }
                yield return null;
                if (!pictured) timer?.Tick();
            }
            if (timer != null) results.Landing = timer.Read();
        }

        private IEnumerator AfterTheCatch(Results results)
        {
            double at = Built.Time;
            yield return From("06 caught", 60, 0.35, 50, -60);
            while (Built.Time < at + 4) yield return null;
            yield return From("07 pin on the rail", 24, 0.3, 56, -95);
            yield return From("08 hanging", 190, 0.03, 20, -40);
            // The first frames after a picture are slow because of the picture.
            yield return Frames(3);
            var timer = new FrameTimer();
            while (Built.Time < at + 14)
            {
                yield return null;
                timer.Tick();
            }
            results.Lowering = timer.Read();
            RealTime(false);
            while (!Built.Tower.SetDown && Built.Time < at + 90) yield return null;
            results.SetDown = Built.Tower.SetDown && Math.Abs(_booster.FootAltitude) < 0.01;
            yield return FlyTo(Built.Time + 1);
            yield return From("09 back on the pad", 34, 0.5, -2, -40);
            yield return From("10 whole", 190, 0.03, 40, -40);
        }
    }
}
