using System;
using System.Collections;
using System.Diagnostics;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using SpaceRace.Walking;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace SpaceRace.Base
{
    /// <summary>Walks, runs, jumps and climbs around the launch site by pressing keys, and looks at the astronaut from outside. Saves pictures and quits.</summary>
    public sealed class WalkMeasure : ScreenMeasure
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Running = new FrameTimer.Speed(), LookingRound = new FrameTimer.Speed();
            public double Loading, Walked, Ran, Jumped, UpTheStairs, OnTheDeck, StoppedByTheRocket, IntoTheTrench;
            public bool WalksAndRuns, Jumps, ClimbsTheRaisedPad, WallsHold, StopsAtTheSea, LostFocus, Passed;
        }

        private OnFoot _on = null!;
        private Walker Walker => _on.Walker;

        protected override IEnumerator Run()
        {
            var results = new Results();
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return Frames(5);
            yield return Picture("00 title");
            var clock = Stopwatch.StartNew();
            yield return ClickWithMouse("Explore");
            yield return Until("the site", () => (_on = FindAnyObjectByType<OnFoot>()) != null && _on.Walker != null && !LoadingScreen.Covering);
            results.Loading = clock.Elapsed.TotalSeconds;
            yield return Frames(20);
            yield return Picture("01 first look");
            yield return Look("02 looking down", -70);
            yield return Look("03 feet", -82);
            _on.Pitch = 0;
            yield return Press(Key.Escape);
            yield return Picture("31 paused");
            yield return ClickWithMouse("Controls");
            yield return Picture("32 keys");
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);

            Vec3d from = Walker.Feet;
            yield return Go(2, Key.W);
            results.Walked = (Walker.Feet - from).Length;
            yield return Look("04 walking, looking down", -60);
            from = Walker.Feet;
            yield return Go(2, Key.W, Key.LeftShift);
            results.Ran = (Walker.Feet - from).Length;
            _on.Pitch = 0;
            for (int i = 0; i < 10; i++)
            {
                yield return Picture($"05 running {i}");
                yield return Frames(1);
            }
            yield return Look("06 running, looking down", -60);
            Hold();
            yield return Frames(20);
            results.WalksAndRuns = results.Walked > 3 && results.Walked < 3.6 && results.Ran > 8.8 && results.Ran < 9.8;

            double ground = Walker.Feet.Y;
            Hold(Key.Space);
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                Hold();
                results.Jumped = Math.Max(results.Jumped, Walker.Feet.Y - ground);
                if (i == 7) yield return Look("07 in the air", -50);
            }
            results.Jumps = results.Jumped > 0.4 && results.Jumped < 0.55 && Walker.OnGround;

            // Straight at the rocket on the first pad.
            At(-12, 0.5, -6, Math.Atan2(12, 6));
            yield return Go(7, Key.W, Key.LeftShift);
            results.StoppedByTheRocket = Math.Sqrt(Walker.Feet.X * Walker.Feet.X + Walker.Feet.Z * Walker.Feet.Z);
            Hold();
            _on.Pitch = 1.1;
            yield return Frames(20);
            yield return Picture("08 under the rocket");
            results.IntoTheTrench = Walker.Feet.Y;
            results.WallsHold = results.StoppedByTheRocket > 0.5 && results.StoppedByTheRocket < 12;

            yield return FromOutside();
            yield return Climb(results);

            At(-45, 1, -15, 1.06);
            yield return Frames(10);
            yield return Look("26 own shadow", -20);
            At(-20, 1, 60, 0.35);
            yield return Frames(10);
            yield return Look("27 in the grass", -10);
            At(-30, 1, 112, 0.65);
            yield return Frames(10);
            yield return Look("31 landing pad", -4);
            At(-4, 1, 132, 0.2);
            yield return Frames(10);
            yield return Look("32 paint up close", -30);
            At(170, 6, 0, Math.PI / 2);
            yield return Frames(10);
            yield return Look("28 beach from the dunes", -8);
            At(190, 6, 0, Math.PI / 2);
            yield return Go(15, Key.W, Key.LeftShift);
            Hold();
            yield return Frames(5);
            yield return Picture("30 at the sea");
            results.StopsAtTheSea = Walker.Feet.X > 218 && Walker.Feet.X < 219.1;

            RealTime(true);
            At(-60, 2, -40, 0.9);
            Hold(Key.W, Key.LeftShift);
            yield return Frames(60);
            yield return Timed(8, timer => results.Running = timer, 0);
            Hold();
            yield return Frames(30);
            yield return Timed(8, timer => results.LookingRound = timer, 2 * Math.PI / 8);

            results.LostFocus = LostFocus;
            results.Passed = results.WalksAndRuns && results.Jumps && results.ClimbsTheRaisedPad && results.WallsHold && results.StopsAtTheSea;
            results.Save(SavePath);
            Debug.Log($"Walking {(results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        private void At(double east, double up, double north, double turn) => _on.Put(new Vec3d(east, up, north), turn);

        private IEnumerator Go(double seconds, params Key[] keys)
        {
            Hold(keys);
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        /// <summary>A picture through the eyes, looking this many degrees up.</summary>
        private IEnumerator Look(string name, double up)
        {
            _on.Pitch = up * Constants.Degree;
            yield return null;
            yield return Picture(name);
        }

        /// <summary>The astronaut doing everything, from the side.</summary>
        private IEnumerator FromOutside()
        {
            foreach (var (name, side, keys) in new[]
            {
                ("10 standing", 1.0, new Key[0]), ("11 walking", 1.0, new[] { Key.W }), ("12 back", 1.0, new[] { Key.S }), ("13 left", 0.2, new[] { Key.A }),
                ("14 running", 1.0, new[] { Key.W, Key.LeftShift }), ("15 running right", 1.0, new[] { Key.W, Key.D, Key.LeftShift }),
            })
            {
                At(-40, 1, -30, 0);
                _on.Watch = new Vec3d(2.8 * side, 1.2, 2.8 * (1 - side) + 0.9);
                yield return Go(1.2, keys);
                for (int i = 0; i < 3; i++)
                {
                    yield return Picture($"{name} {i}");
                    for (int f = 0; f < 4; f++) yield return null;
                }
            }
            At(-40, 1, -30, 0);
            _on.Watch = new Vec3d(2.8, 1.2, 0.9);
            yield return Frames(10);
            Hold(Key.Space);
            for (int i = 0; i < 26; i++)
            {
                yield return null;
                Hold();
                if (i == 3 || i == 10 || i == 18 || i == 22) yield return Picture($"16 jump {i:00}");
            }
            // Looking round without moving the feet.
            _on.Walker.Turn = 45 * Constants.Degree;
            _on.Pitch = 0.4;
            yield return Frames(20);
            yield return Picture("17 looking aside");
            _on.Watch = null;
        }

        /// <summary>Up the raised pad's stairs, on the side away from the tower.</summary>
        private IEnumerator Climb(Results results)
        {
            At(0, 2, -260 - 40, 0);
            yield return Frames(5);
            yield return Picture("20 raised pad");
            double bottom = Walker.Feet.Y;
            Hold(Key.W);
            for (float t = 0; t < 30 && Walker.Feet.Z < -260 - 11; t += Time.deltaTime)
            {
                yield return null;
                if (Walker.Feet.Y < 7 || results.UpTheStairs > 0) continue;
                results.UpTheStairs = Walker.Feet.Y - bottom;
                yield return Look("21 on the stairs", -35);
                _on.Pitch = 0;
            }
            Hold();
            yield return Frames(20);
            results.OnTheDeck = Walker.Feet.Y;
            results.ClimbsTheRaisedPad = results.OnTheDeck > 15 && results.OnTheDeck < 16.5;
            yield return Picture("22 on the deck");
            yield return Look("23 up the large rocket", 55);
            // The way the shadows fall.
            Walker.Turn = 1.06;
            yield return Look("25 east from the deck", -25);
            Walker.Turn = Math.PI;
            yield return Look("24 down from the deck", -20);
        }

        /// <param name="turns">How fast to look round, in radians per second.</param>
        private IEnumerator Timed(double seconds, Action<FrameTimer.Speed> done, double turns)
        {
            var timer = new FrameTimer();
            while (timer.Seconds < seconds)
            {
                Walker.Turn += turns * Time.deltaTime;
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
