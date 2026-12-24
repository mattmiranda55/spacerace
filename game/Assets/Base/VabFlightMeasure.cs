using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Base
{
    /// <summary>Launches three rockets from the VAB with key presses: a stock one, one with side boosters and one with solid boosters. Saves pictures, times frames and quits.</summary>
    public sealed class VabFlightMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed LiftOff = new FrameTimer.Speed(), Parting = new FrameTimer.Speed(), Solids = new FrameTimer.Speed();
            public double SteeredTo, StockHighestKm, BoosterApart;
            public bool EmptyStays, OnThePad, LiftedOff, Steered, StageParted, FairingGone, SatelliteGone, StillInTheVab, BoostersLit, BoostersParted, CoreLit, FlewStraight, BoostersCrashed, StartedAgain, SolidsStageFirst, SolidsLit, SolidsKeptBurning, SolidsBurntOut, SolidsParted, LostFocus, Passed;
        }

        private readonly Results _results = new Results();
        private VabFlight? _flight;
        private Workshop _shop = null!;

        private BuiltLaunch Built => _flight!.Built;
        private BuiltFlight Rocket => Built.Rocket;

        public override void Take(HandFlight flight)
        {
            base.Take(flight);
            _flight = flight as VabFlight;
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return AtVab();
            yield return ClickWithMouse("Launch");
            _results.EmptyStays = !LoadingScreen.Showing;
            yield return Picture("01 nothing to launch");
            _shop.Open(CraftFile.FromDesign(CareerGame.Parts.Design("OR-1"), CareerGame.Parts, 3));
            yield return Frames(30);
            yield return Picture("02 launch button");
            yield return ToThePad();
            _results.OnThePad = Rocket.State.Phase == FlightPhase.Grounded && Math.Abs(Rocket.FootAltitude) < 0.01;
            yield return Picture("03 stock on the pad");
            yield return Press(Key.X);
            double lit = Built.Time;
            yield return FlyTo(lit + 1.5);
            yield return Picture("04 stock lifting off");
            yield return FlyTo(lit + 2);
            _results.LiftedOff = Rocket.FootAltitude > 5 && Rocket.EnginesLit == 9;
            Vec3d nose = Rocket.Nose;
            // Early, while it's slow. A swing this hard tumbles it from 4 s after lift-off.
            Hold(Key.D);
            yield return FlyTo(lit + 4);
            Hold();
            yield return FlyTo(lit + 7);
            _results.SteeredTo = Vec3d.Angle(nose, Rocket.Nose) / Constants.Degree;
            _results.Steered = _results.SteeredTo > 15 && _results.SteeredTo < 25 && Rocket.State.TurnRate.Length < 0.05;
            yield return Picture("05 stock leaning");
            while (Rocket.State.EngineOn) yield return null;
            // Straight into the wind, so it doesn't tumble while it coasts up to thin air.
            yield return FlyTo(Built.Time + 1);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 1.5);
            _results.StageParted = Built.Pieces.Count == 1 && Rocket.EnginesLit == 1;
            yield return Picture("06 stock parted");
            yield return FlyTo(Built.Time + 5);
            yield return Press(Key.X);
            _results.FairingGone = !Rocket.State.Shells.Any(on => on);
            yield return FlyTo(Built.Time + 1);
            yield return Picture("07 fairing gone");
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 2);
            _results.SatelliteGone = Built.Pieces.Count == 2 && !Rocket.State.EngineOn;
            _results.StockHighestKm = Ascent.Apoapsis(Rocket) / 1000;
            yield return Picture("08 satellite let go");
            yield return Press(Key.Escape);
            yield return Frames(20);
            yield return Picture("09 paused");
            yield return Click("Back to the VAB");
            yield return AtVab();
            _results.StillInTheVab = _shop.Craft.Parts.Count > 20;

            _shop.Open(WithBoosters());
            yield return Frames(60);
            yield return Picture("10 boosters in the VAB");
            yield return ToThePad();
            yield return Picture("11 boosters on the pad");
            RealTime(true);
            yield return Frames(30);
            Vec3d up = Rocket.Nose;
            yield return Press(Key.X);
            var timer = new FrameTimer();
            while (Built.Time < 10)
            {
                yield return null;
                timer.Tick();
            }
            _results.LiftOff = timer.Read();
            _results.BoostersLit = Rocket.EnginesLit == 2;
            yield return Picture("12 boosters burning");
            yield return Frames(20);
            yield return Press(Key.X);
            double parted = Built.Time;
            timer = new FrameTimer();
            while (Built.Time < parted + 1)
            {
                yield return null;
                timer.Tick();
            }
            yield return Picture("13 boosters parting");
            yield return Frames(5);
            while (Built.Time < parted + 8)
            {
                yield return null;
                timer.Tick();
            }
            _results.Parting = timer.Read();
            _results.BoostersParted = Built.Pieces.Count == 2;
            _results.BoosterApart = Built.Pieces.Count < 2 ? 0 : (Built.Pieces[0].State.Position - Built.Pieces[1].State.Position).Length;
            _results.CoreLit = Rocket.EnginesLit == 1;
            _results.FlewStraight = Vec3d.Angle(up, Rocket.Nose) < 2 * Constants.Degree;
            RealTime(false);
            while (Built.Pieces.Any(piece => piece.State.Phase != FlightPhase.Crashed) && Built.Time < 400) yield return null;
            _results.BoostersCrashed = Built.Pieces.All(piece => piece.State.Phase == FlightPhase.Crashed);
            yield return Press(Key.R);
            yield return Frames(20);
            _results.StartedAgain = Built.Pieces.Count == 0 && Rocket.State.Phase == FlightPhase.Grounded && Rocket.State.NextStage == 0;
            yield return Picture("14 started again");
            yield return Solids();

            _results.LostFocus = LostFocus;
            _results.Passed = typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus").All(check => (bool)check.GetValue(_results));
            _results.Save(SavePath);
            Debug.Log($"VAB flight {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        private IEnumerator Solids()
        {
            yield return Press(Key.Escape);
            yield return Frames(20);
            yield return Click("Back to the VAB");
            yield return AtVab();
            _shop.Open(WithSolids());
            _results.SolidsStageFirst = _shop.Staging.Stages[0].Single().Spec.Engine!.Solid && _shop.Staging.Stages.Count == 2;
            yield return ClickWithMouse("Engines");
            yield return Frames(60);
            yield return Picture("15 solids in the VAB");
            yield return ClickWithMouse("Aero");
            yield return ClickWithMouse("Split rocket");
            yield return Frames(30);
            yield return Picture("16 solids apart");
            yield return ClickWithMouse("Icon stack");
            yield return ToThePad();
            yield return Picture("17 solids on the pad");
            RealTime(true);
            yield return Frames(30);
            Vec3d up = Rocket.Nose;
            yield return Press(Key.X);
            double lit = Built.Time;
            while (_flight!.Countdown.Running) yield return null;
            _results.SolidsLit = Rocket.EnginesLit == 2;
            var timer = new FrameTimer();
            while (Built.Time < lit + 3)
            {
                yield return null;
                timer.Tick();
            }
            yield return Picture("18 solids lifting off");
            yield return Frames(5);
            Hold(Key.LeftCtrl);
            while (Built.Time < lit + 10)
            {
                yield return null;
                timer.Tick();
            }
            Hold();
            _results.Solids = timer.Read();
            _results.SolidsKeptBurning = Rocket.EnginesLit == 2;
            yield return Picture("19 solids burning");
            RealTime(false);
            while (Rocket.Burning && Built.Time < lit + 60) yield return null;
            _results.SolidsBurntOut = Math.Abs(Built.Time - lit - 41.7) < 0.5;
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 0.7);
            _results.SolidsParted = Built.Pieces.Count == 2 && Rocket.EnginesLit == 9 && Vec3d.Angle(up, Rocket.Nose) < 2 * Constants.Degree;
            yield return Picture("20 solids parted");
        }

        private IEnumerator AtVab()
        {
            yield return Until("the VAB", () => FindAnyObjectByType<Workshop>() != null && !LoadingScreen.Covering);
            _shop = FindAnyObjectByType<Workshop>();
            yield return Frames(30);
        }

        private IEnumerator ToThePad()
        {
            _flight = null;
            yield return ClickWithMouse("Launch");
            yield return Until("the pad", () => _flight != null && _flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
        }

        private IEnumerator FlyTo(double time)
        {
            while (Built.Time < time) yield return null;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static Craft WithBoosters()
        {
            List<CraftPart> parts = Stacked("engine_sl_16", "tank_long_16", "guidance_16", "nose_blunt_16");
            foreach (int side in new[] { 1, -1 })
            {
                int first = parts.Count + 1;
                Add(parts, "side_coupler_16", 2, new Vec3d(0.95 * side, 6.05, 0), Out(side * 90), 1);
                Add(parts, "tank_medium_16", first, new Vec3d(1.9 * side, 4.9, 0), Quatd.Identity, 2);
                Add(parts, "engine_sl_16", first + 1, new Vec3d(1.9 * side, 3.5, 0), Quatd.Identity, 3);
                Add(parts, "nose_blunt_16", first + 1, new Vec3d(1.9 * side, 8.1, 0), Quatd.Identity, 4);
                foreach (int around in new[] { 0, 120, 240 })
                {
                    Quatd turn = Out(side * 90 + around);
                    Add(parts, "fin_16", first + 1, new Vec3d(1.9 * side, 4, 0) + turn.Rotate(Fit.Front) * 0.9, turn, 5);
                }
            }
            return new Craft("Boosters", parts);
        }

        private static Craft WithSolids()
        {
            List<CraftPart> parts = Stacked("cluster_sl_16", "tank_long_16", "tank_long_16", "guidance_16", "nose_ogive_16");
            foreach (int side in new[] { 1, -1 })
            {
                int first = parts.Count + 1;
                Add(parts, "side_coupler_16", 2, new Vec3d(0.95 * side, 9.4, 0), Out(side * 90), 1);
                Add(parts, "solid_long_16", first, new Vec3d(1.9 * side, 3, 0), Quatd.Identity, 2);
                Add(parts, "nose_cone_16", first + 1, new Vec3d(1.9 * side, 16, 0), Quatd.Identity, 3);
            }
            return new Craft("Solids", parts);
        }

        /// <summary>Parts from the bottom up, numbered from 1.</summary>
        private static List<CraftPart> Stacked(params string[] ids)
        {
            var parts = new List<CraftPart>();
            double height = 3;
            foreach (string id in ids)
            {
                Add(parts, id, parts.Count == 0 ? (int?)null : parts.Count, new Vec3d(0, height, 0), Quatd.Identity, 0);
                height += parts[parts.Count - 1].Spec.Length;
            }
            return parts;
        }

        private static Quatd Out(double degrees) => Quatd.FromAxisAngle(Vec3d.UnitY, -degrees * Constants.Degree);

        private static void Add(List<CraftPart> parts, string id, int? on, Vec3d at, Quatd turn, int set) =>
            parts.Add(new CraftPart(parts.Count + 1, CareerGame.Parts.Part(id), on, new Pose(at, turn), turn, set));
    }
}
