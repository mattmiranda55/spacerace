using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Launches a station node from the VAB and lets it go in orbit, then docks a solar wing to it by hand and watches it open. Saves pictures, times frames and quits.</summary>
    public sealed class StationMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed AtTheStation = new FrameTimer.Speed(), Opened = new FrameTimer.Speed();
            public double HeldStill, HardestHit, PropellantUsed;
            public int PartsOnTheShelf;
            public bool FirstIsTheStation, KeptOnFile, StageLeft, NextPort, Turned, DockedByHand, TwoParts, WingOut, LostFocus, Passed;
        }

        /// <summary>What's left in the last stage's tank when it gets to orbit, in kg.</summary>
        private const double Left = 2_500;

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Sandbox");
            yield return AtVab();
            Shop.Open(With("station_node"));
            yield return ClickWithMouse("Station");
            results.PartsOnTheShelf = CareerGame.Parts.Parts.Count(part => part.Module != null);
            yield return Frames(100);
            yield return Picture("01 node in the VAB");
            yield return ToThePad();
            yield return From("02 on the pad", 90, 0.05, 30, 40);
            yield return UpFromThePad(Left);
            yield return From("03 in orbit", 26, 0.25, Rocket.Middle, 60);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 2);
            results.FirstIsTheStation = Built.Joined && Built.Station!.Parts.Count == 1;
            yield return From("04 let go", 34, 0.3, Rocket.Middle, 60);
            BuiltFlight stage = Built.Pieces[^1];
            yield return FlyTo(Built.Time + 40);
            results.StageLeft = (stage.State.Position - Built.Station!.Position).Length > 30;
            yield return From("05 stage leaving", 45, 0.3, Rocket.Middle, 60);
            results.KeptOnFile = File.Exists(SavedStation.SavePath);

            yield return Press(Key.Escape);
            yield return Frames(20);
            yield return Click("Back to the VAB");
            yield return AtVab();
            Shop.Open(With("station_wing"));
            yield return Frames(100);
            yield return Picture("06 wing in the VAB");
            yield return ToThePad();
            yield return UpFromThePad(Left);
            Dock dock = Built.Dock!;
            FlightState state = Rocket.State;
            (state.Position, state.Velocity) = (dock.Station.PointAt(new Vec3d(0, -60, 0)), dock.Station.Velocity);
            // It goes for the port that's nearest from there.
            yield return FlyTo(Built.Time + 0.1);
            (state.Attitude, state.TurnRate) = (dock.Held, Vec3d.Zero);
            yield return FlyTo(Built.Time + 8);
            ChaseCamera chase = Flight!.View.Chase;
            yield return Picture("07 behind the station");
            int port = dock.Number;
            yield return Press(Key.E);
            results.NextPort = dock.Number != port;
            yield return FlyTo(Built.Time + 15);
            yield return Picture("08 the next port");
            while (dock.Number != port) yield return Press(Key.E);
            yield return Press(Key.F);
            yield return FlyTo(Built.Time + 3);
            yield return Picture("09 turning");
            // It has to come all the way round from the other port too.
            yield return FlyTo(Built.Time + 90);
            results.Turned = Math.Abs(dock.Rolled) < 2 * Constants.Degree;
            Vec3d stays = dock.Place;
            yield return FlyTo(Built.Time + 5);
            results.HeldStill = (dock.Place - stays).Length;
            yield return TimeFrames(timer => results.AtTheStation = timer);

            // In by hand, with the keys a player has. They look at the dial, and this looks at where the port is.
            var hands = (BuiltHandPilot)Built.Hands;
            double start = Built.Time;
            bool close = false;
            while (dock.Free && Built.Time < start + 400)
            {
                Vec3d off = Rocket.State.Attitude.InverseRotate(dock.Held.Rotate(dock.Place.Without(Vec3d.UnitY)));
                var held = new List<Key> { Key.W };
                void Push(Vec3d way, Key more, Key less)
                {
                    double along = Vec3d.Dot(off, way);
                    if (Math.Abs(along) > 0.05) held.Add(along > 0 ? less : more);
                }
                Push(Vec3d.Cross(Vec3d.UnitY, hands.Upward), Key.D, Key.A);
                Push(hands.Upward, Key.Space, Key.LeftCtrl);
                Hold(held.ToArray());
                if (!close && dock.Distance < 5)
                {
                    close = true;
                    yield return Picture("10 going in");
                }
                yield return null;
            }
            Hold();
            yield return Until("docked", () => dock.IsDocked, 90);
            (results.DockedByHand, results.HardestHit) = (true, dock.HardestHit);
            results.PropellantUsed = Left - Rocket.JetPropellant;
            yield return Picture("11 docked");
            (chase.Yaw, chase.Pitch) = (1.2, 0.3);
            yield return Picture("12 docked from the side");
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 3);
            results.TwoParts = Built.Station!.Parts.Count == 2;
            StationPart wing = Built.Station.Parts[^1];
            yield return From("13 let go", 40, 0.3, Rocket.Middle, 110);
            while (wing.Open == 0 && Built.Time < start + 1_000) yield return null;
            foreach (double open in new[] { 0.12, 0.4, 0.7, 1 })
            {
                while (wing.Open < open) yield return null;
                yield return From($"14 opening {open:F2}", 46, 0.35, Rocket.Middle, 110);
            }
            results.WingOut = wing.Open == 1;
            yield return TimeFrames(timer => results.Opened = timer);

            results.LostFocus = LostFocus;
            results.Passed = results.HeldStill < 0.1 && results.HardestHit == 0 && typeof(Results).GetFields().Where(check => check.FieldType == typeof(bool) && check.Name != "Passed" && check.Name != "LostFocus").All(check => (bool)check.GetValue(results));
            results.Save(SavePath);
            Debug.Log($"The station {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>The medium launcher with station parts on a stand in place of its satellites.</summary>
        private static Craft With(params string[] parts)
        {
            Craft stock = CraftFile.FromDesign(CareerGame.Parts.Design(RocketPlan.Medium), CareerGame.Parts, 3);
            CraftPart ring = stock.Parts.Single(part => part.Spec.Id == "release_ring_46");
            List<CraftPart> all = stock.Parts.Except(stock.Branch(ring.Id)).ToList();
            int on = ring.On!.Value, id = stock.Parts.Max(part => part.Id);
            Vec3d at = ring.Pose.At;
            foreach (PartSpec spec in parts.Prepend("station_stand_46").Select(CareerGame.Parts.Part))
            {
                all.Add(new CraftPart(++id, spec, on, new SpaceRace.Flight.Pose(at, Quatd.Identity), Quatd.Identity, 0));
                (on, at) = (id, at + new Vec3d(0, spec.Length, 0));
            }
            return new Craft("Station launcher", all);
        }
    }
}
