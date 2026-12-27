using System;
using System.Collections;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using SpaceRace.Walking;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace SpaceRace.Base
{
    /// <summary>Gets into the kei truck by pressing keys, drives it around the launch site and into things, and gets out. Saves pictures and quits.</summary>
    public sealed class DriveMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Seated = new FrameTimer.Speed(), Crossing = new FrameTimer.Speed(), Outside = new FrameTimer.Speed();
            public double StoppedByTheTruck, OnTheRoad, OnSand, Turned, HitTheRocket, AfterTheHit, AtTheSea, Highest, UpTheRoad;
            public bool WalksUpToIt, GetsIn, Goes, Turns, GetsOut, WallsHold, StopsAtTheSea, StaysUpright, LostFocus, Passed;
        }

        private OnFoot _on = null!;
        private Walker Walker => _on.Walker;
        private Truck Truck => _on.Driving.Truck;

        protected override IEnumerator Run()
        {
            var results = new Results { StaysUpright = true };
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return Frames(5);
            yield return ClickWithMouse("Explore");
            yield return Until("the site", () => (_on = FindAnyObjectByType<OnFoot>()) != null && _on.Walker != null && !LoadingScreen.Covering);
            yield return Frames(20);
            yield return Picture("01 first look");

            // Straight at the driver's door, and into it.
            Vec3d door = Truck.Place + Truck.Right * 4.5 - Truck.Ahead * 0.2;
            _on.Put(door + Vec3d.UnitY, Math.Atan2(-Truck.Right.X, -Truck.Right.Z));
            yield return Frames(5);
            yield return Picture("02 beside it");
            yield return Go(3.5, Key.W);
            Hold();
            results.StoppedByTheTruck = Truck.Turn.InverseRotate(Walker.Feet - Truck.Place).X;
            results.WalksUpToIt = results.StoppedByTheTruck > 0.95 && results.StoppedByTheTruck < 1.2 && _on.Driving.InReach(Walker);
            yield return Picture("03 at the door");
            yield return Press(Key.E);
            for (int i = 0; i < 5; i++)
            {
                yield return Go(0.16);
                yield return Picture($"04 getting in {i}");
            }
            yield return Go(1);
            results.GetsIn = _on.Driving.Seated;
            yield return Picture("05 in the seat");
            foreach (var (name, up, aside) in new[] { ("06 hands", -32, 0), ("07 lap", -62, 0), ("08 right", -8, 75), ("09 left", -12, -70), ("10 back", -5, -125), ("11 up", 45, 0) })
            {
                _on.Driving.Looks = (up * Constants.Degree, aside * Constants.Degree);
                yield return Go(0.1);
                yield return Picture(name);
            }
            _on.Driving.Looks = (0, 0);
            foreach (var (name, from) in new[] { ("12 front", new Vec3d(2.2, 0.6, 3.4)), ("13 right side", new Vec3d(3.4, 0.4, 0)), ("14 back", new Vec3d(-2.6, 1.3, -4)), ("15 driver", new Vec3d(1.7, 0.65, 1.1)) })
            {
                _on.Watch = from;
                yield return Go(0.1, name == "15 driver" ? new[] { Key.D } : new Key[0]);
                yield return Go(0.3, name == "15 driver" ? new[] { Key.D } : new Key[0]);
                yield return Picture(name);
            }
            _on.Watch = null;

            // Down the road, away from the pad.
            double road = Math.Atan2(-39, -20);
            At(-24, -12.3, road);
            yield return Go(1);
            Vec3d start = Truck.Place;
            yield return Go(3, Key.W);
            yield return Picture("16 on the road");
            yield return Go(1.5, Key.W, Key.D);
            results.Turned = Math.IEEERemainder(Truck.Heading - road, 2 * Math.PI) / Constants.Degree;
            yield return Picture("17 turning right");
            _on.Watch = new Vec3d(3.5, 0.6, 3);
            yield return Go(1, Key.W, Key.A);
            yield return Picture("18 turning left from outside");
            yield return Go(1, Key.S);
            yield return Picture("19 braking from outside");
            _on.Watch = null;
            results.Turns = results.Turned > 20;

            At(-24, -12.3, road);
            yield return Go(1);
            yield return Drive(results, 6, Key.W);
            results.OnTheRoad = Truck.Speed * 3.6;
            results.UpTheRoad = (Truck.Place - start).Length;
            At(-60, 60, 0);
            yield return Go(1);
            yield return Drive(results, 6, Key.W);
            results.OnSand = Truck.Speed * 3.6;
            yield return Picture("20 over the sand");
            _on.Watch = new Vec3d(-3.2, 0.7, 4);
            yield return Drive(results, 1.5, Key.W);
            yield return Picture("21 over the sand from outside");
            _on.Watch = null;
            results.Goes = results.OnTheRoad > 45 && results.OnSand > 30 && results.OnSand < results.OnTheRoad + 5;

            // Head on into the rocket on the first pad.
            At(-40, -20.5, Math.Atan2(40, 20.5));
            yield return Go(1);
            for (float t = 0; t < 7; t += Time.deltaTime)
            {
                Hold(Key.W);
                yield return null;
                results.HitTheRocket = Math.Max(results.HitTheRocket, Truck.Bumped);
                results.StaysUpright &= !Truck.Tipped;
            }
            results.AfterTheHit = Math.Sqrt(Truck.Place.X * Truck.Place.X + Truck.Place.Z * Truck.Place.Z);
            yield return Picture("22 after the bump");
            _on.Watch = new Vec3d(3.2, 1.2, 4);
            yield return Go(0.5);
            yield return Picture("23 after the bump from outside");
            _on.Watch = null;
            results.WallsHold = results.HitTheRocket > 2;

            At(-4, 112, 0.05);
            yield return Go(1);
            yield return Drive(results, 3, Key.W);
            yield return Picture("24 landing pad");
            yield return Drive(results, 0.6, Key.W, Key.D);
            yield return Drive(results, 1.3, Key.D, Key.Space);
            _on.Watch = new Vec3d(-3.6, 1.4, -3);
            yield return Frames(2);
            yield return Picture("25 hand brake turn");
            _on.Watch = null;

            At(165, 40, Math.PI / 2);
            yield return Go(1.5);
            yield return Drive(results, 9, Key.W);
            results.AtTheSea = Truck.Place.X;
            results.StopsAtTheSea = results.AtTheSea > 205 && results.AtTheSea < 219.1;
            Hold();
            yield return Go(1);
            yield return Picture("26 at the sea");

            At(-60, 100, 0.4);
            yield return Go(1);
            yield return Go(2, Key.W);
            yield return Press(Key.E);
            yield return Go(5);
            results.GetsOut = !_on.Driving.Busy && Walker.OnGround && Truck.Parked;
            yield return Picture("27 out again");
            yield return Go(1.2, Key.S);
            Hold();
            _on.Walker.Turn = Math.Atan2(Truck.Place.X - Walker.Feet.X, Truck.Place.Z - Walker.Feet.Z);
            yield return Go(0.4);
            yield return Picture("28 where it's left");

            RealTime(true);
            yield return Go(0.5);
            yield return Timed(6, timer => results.Outside = timer);
            _on.Put(Truck.Place + Truck.Right * 1.2 + Vec3d.UnitY * 0.5, Truck.Heading);
            yield return Go(0.5);
            yield return Press(Key.E);
            yield return Go(1.5);
            yield return Timed(6, timer => results.Seated = timer);
            At(-60, -150, 0);
            yield return Go(1);
            Hold(Key.W);
            yield return Timed(12, timer => results.Crossing = timer);
            Hold();

            results.LostFocus = LostFocus;
            results.Passed = results.WalksUpToIt && results.GetsIn && results.Goes && results.Turns && results.GetsOut && results.WallsHold && results.StopsAtTheSea && results.StaysUpright;
            results.Save(SavePath);
            Debug.Log($"Driving {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>Puts the truck down on the site, driver and all.</summary>
        private void At(double east, double north, double heading) => Truck.Put(new Vec3d(east, _on.GroundAt(east, north) + 0.1, north), heading);

        private IEnumerator Go(double seconds, params Key[] keys)
        {
            Hold(keys);
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        private IEnumerator Drive(Results results, double seconds, params Key[] keys)
        {
            Hold(keys);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                results.StaysUpright &= !Truck.Tipped;
                results.Highest = Math.Max(results.Highest, Truck.Velocity.Y);
            }
        }

        private static IEnumerator Timed(double seconds, Action<FrameTimer.Speed> done)
        {
            var timer = new FrameTimer();
            while (timer.Seconds < seconds)
            {
                yield return null;
                timer.Tick();
            }
            done(timer.Read());
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
