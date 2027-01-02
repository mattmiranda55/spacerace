using System;
using System.Collections;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>Brings a solar wing to a station with a robot arm. The arm moves a bit by hand, and then catches the wing and docks it by itself. Saves pictures, times frames and quits.</summary>
    public sealed class ArmMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed AtTheArm = new FrameTimer.Speed(), Carrying = new FrameTimer.Speed();
            public double Moved, Took, HardestHit;
            public bool TookTheArm, BackToTheRocket, Caught, Docked, Joined, OnFile, LostFocus, Passed;
        }

        /// <summary>What's left in the last stage's tank when it gets to orbit, in kg, and how far from the port the wing waits, in meters.</summary>
        private const double Left = 2_500, Waits = 7;

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            SavedStation.Save(TestStation.WithArm());
            yield return ClickWithMouse("Sandbox");
            yield return AtVab();
            Shop.Open(StationLauncher("station_wing"));
            yield return Frames(30);
            yield return ToThePad();
            yield return UpFromThePad(Left);
            Dock dock = Built.Dock!;
            FlightState state = Rocket.State;
            (state.Position, state.Velocity) = (dock.Station.PointAt(new Vec3d(-60, 2.5, 0)), dock.Station.Velocity);
            yield return FlyTo(Built.Time + 0.1);
            // The port on the node's side across from the long way, where the arm can reach.
            for (int i = 0; i < 3; i++)
            {
                (state.Attitude, state.TurnRate) = (dock.Held, Vec3d.Zero);
                yield return FlyTo(Built.Time + 0.1);
                state.Position += dock.Held.Rotate(new Vec3d(0, -Waits, 0) - dock.Place);
                state.Velocity -= dock.Held.Rotate(dock.Glide);
            }
            yield return FlyTo(Built.Time + 20);
            yield return Picture("01 next to the station");

            yield return Press(Key.Tab);
            results.TookTheArm = Built.AtArm;
            if (!results.TookTheArm) throw new InvalidOperationException("Tab didn't go to the robot arm.");
            RobotArm arm = Built.Arm!;
            yield return Frames(5);
            yield return Picture("02 at the arm");
            yield return TimeFrames(timer => results.AtTheArm = timer);
            Vec3d from = arm.Shape.Hand.At;
            Hold(Key.Space);
            yield return FlyTo(Built.Time + 15);
            yield return Picture("03 moving it by hand");
            Hold();
            yield return FlyTo(Built.Time + 4);
            results.Moved = (arm.Shape.Hand.At - from).Length;
            yield return Press(Key.Tab);
            yield return Frames(5);
            // The booster comes before the last stage.
            if (Built.Flown != 0) yield return Press(Key.Tab);
            results.BackToTheRocket = !Built.AtArm && Built.Flown == 0;
            yield return Frames(5);
            yield return Press(Key.Tab);
            if (!Built.AtArm) throw new InvalidOperationException("Tab didn't go back to the robot arm.");

            double start = Built.Time;
            yield return Press(Key.P);
            Hold(Key.T);
            yield return Until("on its way", () => Built.Time > start + 60, 60);
            yield return Picture("04 going for the wing");
            yield return Until("a catch", () => arm.Load != null, 120);
            results.Caught = true;
            Hold();
            yield return Frames(5);
            yield return Picture("05 caught");
            yield return FlyTo(Built.Time + 20);
            yield return TimeFrames(timer => results.Carrying = timer);
            Hold(Key.T);
            double caught = Built.Time;
            yield return Until("carrying", () => Built.Time > caught + 90 || !dock.Free, 60);
            yield return Picture("06 carrying");
            yield return Until("the port", () => !dock.Free, 120);
            Hold();
            yield return Frames(5);
            yield return Picture("07 at the port");
            Hold(Key.T);
            yield return Until("docked", () => dock.IsDocked, 90);
            (results.Docked, results.Took, results.HardestHit) = (true, Built.Time - start, dock.HardestHit);
            yield return Until("the arm at rest", () => !arm.Busy && arm.Load == null, 90);
            Hold();
            yield return Frames(5);
            yield return Picture("08 docked");
            if (Built.AtArm) yield return Press(Key.Tab);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 3);
            results.Joined = Built.Joined && Built.Station!.Parts.Count == 4;
            Station kept = StationSave.Read(System.IO.File.ReadAllText(SavedStation.SavePath), CareerGame.Parts, CelestialBody.Earth);
            results.OnFile = kept.Parts.Count == 4 && (kept.Arms[0].Foot.At - arm.Foot.At).Length < 0.01;
            yield return Picture("09 part of the station");

            results.LostFocus = LostFocus;
            results.Passed = results.TookTheArm && results.Moved > 0.3 && results.BackToTheRocket && results.Caught && results.Docked && results.HardestHit == 0 && results.Joined && results.OnFile;
            results.Save(SavePath);
            Debug.Log($"The robot arm {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }
    }
}
