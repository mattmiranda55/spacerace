using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace SpaceRace.Base
{
    /// <summary>Builds a rocket in the VAB with a pretend mouse, saves pictures, checks that each step worked, and quits.</summary>
    public sealed class WorkshopMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Looking = new FrameTimer.Speed(), Placing = new FrameTimer.Speed();
            public bool FirstPartStands, EngineJoined, BoostersStuck, NosesMatched, FinsStuckAtOddHeight, LooseStaysLoose, CouplersHold, BoosterStraightOut, BoosterFins, TurnedInHand, PickedUpWithAll, PutBack, Copied, KeysBackAfterTyping, SavedWithPartInHand,
                Undone, Redone, Slid, TurnedByRing, StagedItself, PartJoinedStage, PartGotOwnStage, StageMoved, StagingUndone, NumbersSwapped, StagesSaved, Saved, Cleared, OpenedAgain, StockOpened, LeftStanding, LostFocus, Passed;
        }

        private readonly Results _results = new Results();
        private Workshop _shop = null!;
        private Mouse _mouse = null!;
        private Vector2 _at;

        private Craft Craft => _shop.Craft;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            _mouse = InputSystem.AddDevice<Mouse>("Pretend mouse");
            Workshop.OnlyMouse = _mouse;
            Workshop.OnlyKeyboard = PretendKeyboard;
            yield return Wait(1);
            yield return EnterVab();
            yield return Picture("01 empty");

            yield return Take("Tanks", "tank_medium_16");
            _results.FirstPartStands = Craft.Parts.Count == 1 && _shop.Hand == null;
            CraftPart core = Craft.Parts[0];
            yield return Take("Engines", "engine_sl_16");
            yield return Aim(core.Pose.At - new Vec3d(0.2, 0.9, 0));
            yield return Picture("02 engine in hand");
            yield return ClickHere();
            _results.EngineJoined = Craft.Parts.Count == 2 && Craft.Parts[1].On == core.Id && (Craft.Parts[1].Pose.At - core.Pose.At).Length < 1.401;

            yield return Take("Tanks", "tank_short_16");
            yield return Press(Key.X);
            yield return Aim(Facing(core, 1.234, 0.8));
            yield return Picture("03 two side tanks in hand");
            yield return ClickHere();
            List<CraftPart> boosters = Craft.Parts.Where(part => part.Spec.Id == "tank_short_16").ToList();
            _results.BoostersStuck = boosters.Count == 2 && boosters.All(part => part.On == core.Id) && (boosters[0].Pose.At + boosters[1].Pose.At - core.Pose.At * 2).Without(Vec3d.UnitY).Length < 1e-6;

            yield return Take("Aero", "nose_blunt_16");
            yield return Aim(boosters[0].Pose.Point(new Vec3d(0, 1.6 + 0.4, 0)));
            yield return ClickHere();
            _results.NosesMatched = Craft.Parts.Count(part => part.Spec.Id == "nose_blunt_16") == 2;

            yield return Take("Aero", "grid_fin_16");
            yield return Press(Key.X);
            yield return Press(Key.X);
            yield return Press(Key.C);
            yield return Aim(Facing(core, 2.87, 0.8, 0.31));
            yield return Picture("04 fins in hand");
            yield return ClickHere();
            List<CraftPart> fins = Craft.Parts.Where(part => part.Spec.Id == "grid_fin_16").ToList();
            _results.FinsStuckAtOddHeight = fins.Count == 4 && fins.All(part => part.On == core.Id);
            yield return Press(Key.C);

            yield return Take("Control", "guidance_16");
            _at = new Vector2(Screen.width * 0.42f, Screen.height * 0.72f);
            yield return Move(_at);
            yield return Press(Key.W);
            _results.TurnedInHand = Math.Abs(_shop.Hand!.Twist.Rotate(Vec3d.UnitY).Y) < 1e-6;
            yield return ClickHere();
            _results.LooseStaysLoose = Craft.Parts.Last().On == null && Craft.Rocket.Count == Craft.Parts.Count - 1;
            yield return Picture("05 loose part");

            int before = Craft.Parts.Count;
            yield return Orbit(new Vector2(260, -40));
            yield return Picture("06 from the other side");
            CraftPart near = Craft.Parts.Where(part => part.Spec.Id == "tank_short_16").OrderBy(part => Away(part.Middle)).First();
            yield return Aim(Facing(near, 0.5, 0.8, 0));
            yield return Picture("07 pointing at a side tank");
            yield return ClickHere();
            _results.PickedUpWithAll = _shop.Hand != null && _shop.Hand.Branch.Count == 2 && Craft.Parts.Count == before - 4;
            yield return Move(_at + new Vector2(260, 60));
            yield return Picture("08 side tank in hand");
            yield return Press(Key.Escape);
            _results.PutBack = Craft.Parts.Count == before && _shop.Hand == null;

            yield return Aim(Facing(near, 0.5, 0.8, 0));
            Hold(Key.LeftAlt);
            yield return ClickHere();
            Hold();
            yield return null;
            _results.Copied = _shop.Hand != null && Craft.Parts.Count == before;
            yield return Press(Key.Delete);

            yield return Press(Key.Digit2);
            yield return Aim(Facing(near, 0.5, 0.8, 0));
            yield return ClickHere();
            yield return null;
            double height = Craft.Find(near.Id).Pose.At.Y;
            yield return Move(_shop.Handles.Grip(1));
            yield return Picture("09 move handles");
            yield return Drag(_at + new Vector2(0, 90));
            _results.Slid = Craft.Find(near.Id).Pose.At.Y > height + 0.3 && Craft.Together(Craft.Find(near.Id)).Select(part => Math.Round(part.Pose.At.Y, 6)).Distinct().Count() == 1;
            yield return Press(Key.Digit3);
            yield return Aim(Facing(Craft.Find(near.Id), 0.5, 0.8, 0));
            yield return ClickHere();
            yield return null;
            Quatd turned = Craft.Find(near.Id).Pose.Turn;
            yield return Move(_shop.Handles.Grip(0));
            yield return Picture("10 turn handles");
            yield return Drag(_at + new Vector2(70, 70));
            _results.TurnedByRing = Vec3d.Angle(turned.Rotate(Vec3d.UnitY), Craft.Find(near.Id).Up) > 0.2;
            yield return Picture("11 turned");
            yield return Undo();
            _results.Undone = Vec3d.Angle(turned.Rotate(Vec3d.UnitY), Craft.Find(near.Id).Up) < 1e-6;
            yield return ClickWithMouse("Redo");
            _results.Redone = Vec3d.Angle(turned.Rotate(Vec3d.UnitY), Craft.Find(near.Id).Up) > 0.2;
            yield return Undo();
            yield return Press(Key.Digit1);

            int kept = Craft.Parts.Count;
            Everything<TextField>().Single().value = "Test rocket";
            yield return ClickWithMouse("Save");
            _results.Saved = SavedRockets.Exists("Test rocket");
            Everything<TextField>().Single().Focus();
            yield return null;
            yield return Aim(Facing(Craft.Find(near.Id), 0.5, 0.8, 0));
            yield return ClickHere();
            Quatd held = _shop.Hand!.Twist;
            yield return Press(Key.Q);
            _results.KeysBackAfterTyping = Vec3d.Angle(held.Rotate(Vec3d.UnitX), _shop.Hand.Twist.Rotate(Vec3d.UnitX)) > 1;
            yield return ClickWithMouse("Save");
            _results.SavedWithPartInHand = _shop.Hand == null && SavedRockets.Open("Test rocket").Parts.Count == kept;
            yield return ClickWithMouse("New");
            _results.Cleared = Craft.Parts.Count == 0;
            yield return SideBoosters();
            yield return ClickWithMouse("New");
            yield return ClickWithMouse("Open");
            yield return Wait(0.2f);
            yield return Picture("12 saved rockets");
            yield return ClickWithMouse("Test rocket");
            _results.OpenedAgain = Craft.Parts.Count == kept;
            yield return ClickWithMouse("Open");
            yield return Wait(0.2f);
            yield return ClickWithMouse("Satellite launcher");
            yield return Wait(1);
            _results.StockOpened = Craft.Rocket.Count == Craft.Parts.Count && Craft.Parts.Count > 20;
            yield return Picture("13 stock rocket");
            yield return Press(Key.V);
            yield return Picture("14 fairing off");
            yield return Press(Key.V);
            yield return Stage();

            RunInfo.PaceToScreen(true);
            yield return Wait(0.5f);
            var timer = new FrameTimer();
            for (float t = 0; t < 6; t += Time.unscaledDeltaTime)
            {
                Send(_at, new Vector2(3, 0), MouseButton.Right);
                yield return null;
                timer.Tick();
            }
            Send(_at);
            _results.Looking = timer.Read();
            yield return Wait(0.3f);
            yield return Take("Landing", "folding_leg_16");
            yield return Picture("16 leg from the list");
            yield return Wait(0.3f);
            timer = new FrameTimer();
            for (float t = 0; t < 6; t += Time.unscaledDeltaTime)
            {
                Send(new Vector2(Screen.width * 0.55f + Mathf.Sin(t * 3) * 60, Screen.height * (0.5f + 0.25f * Mathf.Sin(t))));
                yield return null;
                timer.Tick();
            }
            _results.Placing = timer.Read();
            RunInfo.PaceToScreen(false);
            yield return Press(Key.Escape);

            kept = Craft.Parts.Count;
            yield return ClickWithMouse("Leave");
            yield return Until("the title", () => FindAnyObjectByType<TitleScreen>() != null && !LoadingScreen.Showing);
            yield return Wait(0.5f);
            yield return Picture("15 title after");
            yield return EnterVab();
            _results.LeftStanding = Craft.Parts.Count == kept;

            _results.LostFocus = LostFocus;
            _results.Passed = typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus")
                .All(check => (bool)check.GetValue(_results));
            _results.Save(SavePath);
            Debug.Log($"VAB {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        /// <summary>Two boosters on side couplers, with fins.</summary>
        private IEnumerator SideBoosters()
        {
            int before = _shop.Copies;
            yield return Take("Tanks", "tank_long_16");
            CraftPart core = Craft.Parts[0];
            yield return Take("Control", "guidance_16");
            yield return Aim(core.Pose.Point(new Vec3d(0, 6.7, 0)));
            yield return ClickHere();
            yield return Take("Couplers", "side_coupler_16");
            while (_shop.Copies != 2) yield return Press(Key.X);
            yield return Aim(Facing(core, 2.5, 0.8, 0.9));
            yield return Picture("21 side couplers in hand");
            yield return ClickHere();
            CraftPart coupler = Craft.Parts.Where(part => part.Spec.Sideways).OrderBy(part => Away(part.Middle)).First();
            yield return Take("Tanks", "tank_medium_16");
            yield return Aim(coupler.Split.At + coupler.Pose.Turn.Rotate(new Vec3d(0.08, 0.1, 0)));
            yield return Picture("22 booster on a side coupler");
            yield return ClickHere();
            List<CraftPart> boosters = Craft.Parts.Where(part => part.Spec.Id == "tank_medium_16").ToList();
            _results.CouplersHold = boosters.Count == 2 && boosters.All(part => Craft.Find(part.On!.Value).Spec.Sideways) && _shop.Staging.Sections.Count == 3;
            _results.BoosterStraightOut = boosters.All(part => Math.Abs((part.Middle - core.Middle).Without(Vec3d.UnitY).Length - 1.9) < 1e-6);
            CraftPart near = boosters.OrderBy(part => Away(part.Middle)).First();
            yield return Take("Engines", "engine_sl_16");
            yield return Aim(near.Pose.Point(new Vec3d(0, -0.6, 0)));
            yield return ClickHere();
            yield return Take("Aero", "nose_blunt_16");
            yield return Aim(near.Pose.Point(new Vec3d(0, 3.6, 0)));
            yield return ClickHere();
            yield return Take("Aero", "fin_16");
            while (_shop.Copies != 3) yield return Press(Key.X);
            yield return Aim(Facing(near, 0.3, 0.8, 0.5));
            yield return Picture("23 fins in hand");
            yield return ClickHere();
            _results.BoosterFins = Craft.Parts.Count(part => part.Spec.Id == "fin_16") == 6 && _shop.Staging.Sections.Count == 3;
            yield return ClickWithMouse("Split rocket");
            yield return Wait(0.2f);
            yield return Picture("24 side boosters apart");
            yield return ClickWithMouse("Icon stack");
            while (_shop.Copies != before) yield return Press(Key.X);
        }

        private string Stages => string.Join(" | ", _shop.Staging.Stages.Select(stage => string.Join(" ", stage.Select(item => item.Spec.Id))));

        private static VisualElement Named(string name) => Everything<VisualElement>().Single(thing => thing.name == name);

        private IEnumerator Stage()
        {
            const string own = "cluster_sl_16 | decoupler_16 engine_vac_16 | fairing_16 | release_ring_16";
            _results.StagedItself = Stages == own;
            yield return DragWithMouse(Named("Staged fairing_16"), Named("Staged decoupler_16").worldBound.center + new Vector2(-20, 20), () => Picture("17 fairing into stage 2"));
            _results.PartJoinedStage = Stages == "cluster_sl_16 | decoupler_16 engine_vac_16 fairing_16 | release_ring_16";
            yield return Undo();
            _results.StagingUndone = Stages == own;
            yield return DragWithMouse(Named("Staged engine_vac_16"), new Vector2(Named("Stage 3").worldBound.center.x - 50, Named("Stage 3").worldBound.yMax + 3), () => Picture("18 engine between stages"));
            _results.PartGotOwnStage = Stages == "cluster_sl_16 | decoupler_16 | engine_vac_16 | fairing_16 | release_ring_16";
            yield return Undo();
            yield return DragWithMouse(Named("Stage 4"), Named("Stage 1").worldBound.center + new Vector2(0, 40));
            _results.StageMoved = Stages == "release_ring_16 | cluster_sl_16 | decoupler_16 engine_vac_16 | fairing_16";
            yield return Undo();
            yield return ClickWithMouse("Split rocket");
            yield return Wait(0.2f);
            yield return Picture("19 split rocket");
            yield return DragWithMouse(Named("Split 3"), Named("Split 4").worldBound.center, () => Picture("20 swapping numbers"));
            _results.NumbersSwapped = Stages == "cluster_sl_16 | decoupler_16 engine_vac_16 | release_ring_16 | fairing_16";
            string set = Stages;
            Everything<TextField>().Single().value = "Staged rocket";
            yield return ClickWithMouse("Save");
            _results.StagesSaved = string.Join(" | ", new Staging(SavedRockets.Open("Staged rocket")).Stages.Select(stage => string.Join(" ", stage.Select(item => item.Spec.Id)))) == set;
            yield return Undo();
            yield return ClickWithMouse("Icon stack");
        }

        private IEnumerator EnterVab()
        {
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Build in the VAB");
            yield return Until("the VAB", () => FindAnyObjectByType<Workshop>() != null && !LoadingScreen.Showing);
            _shop = FindAnyObjectByType<Workshop>();
            yield return Wait(3);
        }

        /// <summary>A point on a part's side, as far round from the camera's side as an angle says.</summary>
        private Vec3d Facing(CraftPart part, double height, double radius, double around = 0.1)
        {
            Vec3d middle = part.Pose.Point(new Vec3d(0, height, 0));
            Vec3d way = (ToUnity.Back(_shop.Lens.transform.position) - middle).Without(Vec3d.UnitY).Normalized;
            return middle + Quatd.FromAxisAngle(Vec3d.UnitY, around).Rotate(way) * radius;
        }

        private double Away(Vec3d point) => (point - ToUnity.Back(_shop.Lens.transform.position)).Length;

        private IEnumerator Take(string group, string part)
        {
            yield return ClickWithMouse(group);
            yield return null;
            yield return ClickWithMouse(Everything<VisualElement>().Single(tile => tile.name == part));
        }

        private void Send(Vector2 at, Vector2 moved = default, MouseButton? button = null)
        {
            var state = new MouseState { position = at, delta = moved };
            InputSystem.QueueStateEvent(_mouse, button == null ? state : state.WithButton(button.Value));
            _at = at;
        }

        private IEnumerator Move(Vector2 to)
        {
            Send(to);
            yield return null;
            yield return null;
        }

        private IEnumerator Aim(Vec3d point) => Move(_shop.OnLens(point));

        private IEnumerator ClickHere()
        {
            Send(_at, default, MouseButton.Left);
            yield return null;
            Send(_at);
            yield return null;
            yield return null;
        }

        private IEnumerator Drag(Vector2 to)
        {
            Vector2 from = _at;
            for (int i = 0; i <= 10; i++)
            {
                Send(Vector2.Lerp(from, to, i / 10f), default, MouseButton.Left);
                yield return null;
            }
            Send(to);
            yield return null;
            yield return null;
        }

        private IEnumerator Orbit(Vector2 by)
        {
            for (int i = 0; i < 20; i++)
            {
                Send(_at, by / 20 / 0.22f, MouseButton.Right);
                yield return null;
            }
            Send(_at);
            yield return Wait(1);
        }

        private IEnumerator Undo()
        {
            Hold(Key.LeftCtrl);
            yield return null;
            Hold(Key.LeftCtrl, Key.Z);
            yield return null;
            Hold();
            yield return null;
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }
    }
}
