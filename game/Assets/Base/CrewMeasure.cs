using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using SpaceRace.Walking;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace SpaceRace.Base
{
    /// <summary>Rides the lift, crosses the walkway, and takes a seat. With -crewflight it launches in first person instead, up to 30 km, or to orbit with -orbit. With -crewdown it skips the climb and falls back from orbit, engine first. Saves pictures and quits.</summary>
    public sealed class CrewMeasure : ScreenMeasure
    {
        private sealed class Boarded : RunInfo
        {
            public FrameTimer.Speed AtTheTower = new FrameTimer.Speed(), OnTheWalkway = new FrameTimer.Speed();
            public double Loading, LoadingFlight, Rode, Crossed;
            public bool InTheLift, AtTheTop, AtTheHatch, Aboard, Passed;
        }

        private sealed class Flown : RunInfo
        {
            public FrameTimer.Speed InTheSeat = new FrameTimer.Speed(), Climbing = new FrameTimer.Speed(), HighUp = new FrameTimer.Speed();
            public bool ArmAway, InOrbit, Passed;
        }

        private OnFoot _on = null!;
        private LaunchFlight _flight = null!;
        private Walker Walker => _on.Walker;
        private Cockpit Seat => _flight.Cockpit!;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            yield return Environment.GetCommandLineArgs().Contains("-crewflight") ? Fly() : Environment.GetCommandLineArgs().Contains("-crewdown") ? ComeDown() : Environment.GetCommandLineArgs().Contains("-crewhome") ? ComeHome() : Board();
        }

        private IEnumerator Board()
        {
            var results = new Boarded();
            var clock = Stopwatch.StartNew();
            yield return ClickWithMouse("Explore");
            yield return Until("the site", () => (_on = FindAnyObjectByType<OnFoot>()) != null && _on.Walker != null && !LoadingScreen.Covering);
            results.Loading = clock.Elapsed.TotalSeconds;
            yield return Frames(20);
            yield return Look("01 first look", 15);
            At(8, 0.4, -30);
            Walker.Turn = CrewTower.Outward - 1.2;
            yield return Frames(10);
            yield return Look("02 tower from below", 40);

            RealTime(true);
            At(15.5, 0.2, 0);
            yield return Frames(20);
            yield return Look("03 lift doors", 4);
            yield return Timed(3, timer => results.AtTheTower = timer);
            yield return Go(2.75, Key.W);
            Hold();
            yield return Until("standing still", () => Walker.Velocity.Length < 0.05);
            results.InTheLift = _on.Boarding.InReach(Walker) && Walker.OnGround;
            Walker.Turn = CrewTower.Outward + Math.PI;
            yield return Look("04 in the lift", 5);
            yield return Press(Key.E);
            double from = Walker.Feet.Y;
            yield return Wait(0.8);
            yield return Look("05 doors shutting", 0);
            yield return Until("half way up", () => _on.Boarding.Lift.Height > 30);
            yield return Look("06 riding", -5);
            yield return Until("the top", () => _on.Boarding.Lift.Waiting && _on.Boarding.Lift.Up, 120);
            results.Rode = Walker.Feet.Y - from;
            results.AtTheTop = Math.Abs(results.Rode - CrewTower.Floor) < 0.1 && Walker.OnGround;
            yield return Look("07 doors open at the top", 0);

            yield return Go(3, Key.W);
            Hold();
            yield return Look("08 on the walkway", 0);
            yield return Timed(3, timer => results.OnTheWalkway = timer);
            yield return Go(6, Key.W);
            Hold();
            for (int i = 0; i < 4; i++)
            {
                yield return Look($"08 round room {i}", i == 3 ? 40 : 0);
                Walker.Turn += Math.PI / 2;
            }
            yield return Go(2, Key.W);
            Hold();
            yield return Until("standing still", () => Walker.Velocity.Length < 0.05);
            results.Crossed = CrewTower.Seen(Walker.Feet).along;
            results.AtTheHatch = _on.Boarding.InReach(Walker);
            yield return Look("09 at the hatch", -10);
            if (!results.AtTheHatch) At(3.1, CrewTower.Floor + 0.05, 0);
            Walker.Turn = CrewTower.Outward + Math.PI;
            _on.Pitch = 0;
            yield return Frames(5);

            clock.Restart();
            yield return Press(Key.E);
            for (int i = 0; i < 12; i++)
            {
                yield return Wait(0.45);
                yield return Picture($"10 getting in {i:00}");
            }
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            results.LoadingFlight = clock.Elapsed.TotalSeconds;
            results.Aboard = _flight.Cockpit != null && Seat.Inside;
            yield return Frames(20);
            yield return Picture("11 aboard");
            results.Passed = results.InTheLift && results.AtTheTop && results.AtTheHatch && results.Aboard;
            Finish(results, results.Passed);
        }

        private IEnumerator Fly()
        {
            var results = new Flown();
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = true;
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            foreach (var (name, up, aside) in new[] { ("ahead", 0, 0), ("left", 0, -80), ("right", 0, 80), ("up", 45, 0), ("down", -50, 0) })
            {
                Seat.Looks = (up * Constants.Degree, aside * Constants.Degree);
                yield return Frames(2);
                yield return Picture("11 seat, " + name);
            }
            Seat.Looks = (0, 0);
            yield return Timed(4, timer => results.InTheSeat = timer);

            yield return Press(Key.P);
            yield return Wait(3);
            yield return Press(Key.V);
            for (int i = 0; i < 4; i++)
            {
                yield return Frames(3);
                yield return Picture($"12 arm swinging {i}");
                yield return Wait(2);
            }
            yield return Press(Key.V);
            Seat.Looks = (0, 60 * Constants.Degree);
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 80, 120);
            yield return Picture("13 liftoff, window");
            results.ArmAway = _flight.View.Pad.Crew.Away == 1;
            Seat.Looks = (0, 0);
            yield return Timed(8, timer => results.Climbing = timer);
            yield return Picture("14 climbing");
            RealTime(false);
            Hold(Key.T);
            bool whole = Environment.GetCommandLineArgs().Contains("-orbit");
            foreach (double height in whole ? new[] { 5_000.0, 30_000, 70_000, 95_000 } : new[] { 5_000.0, 30_000 })
            {
                yield return Until($"{height / 1000} km", () => _flight.Mission!.Upper.Altitude > height, 120);
                yield return Picture($"15 at {height / 1000:000} km");
                Seat.Looks = (0, (height < 20_000 ? -75 : 75) * Constants.Degree);
                yield return Frames(2);
                yield return Picture($"15 at {height / 1000:000} km, window");
                yield return Press(Key.V);
                yield return Frames(3);
                yield return Picture($"15 at {height / 1000:000} km, outside");
                yield return Press(Key.V);
                Hold(Key.T);
                Seat.Looks = (0, 0);
            }
            Hold();
            RealTime(true);
            yield return Timed(4, timer => results.HighUp = timer);
            if (!whole)
            {
                results.Passed = results.ArmAway;
                Finish(results, results.Passed);
                yield break;
            }
            RealTime(false);
            Hold(Key.T);
            yield return Until("orbit", () => _flight.Mission!.SatelliteInOrbit, 120);
            Hold();
            results.InOrbit = true;
            yield return Frames(5);
            yield return Picture("16 orbit");
            yield return Press(Key.V);
            yield return Frames(5);
            yield return Picture("17 orbit, outside");

            results.Passed = results.ArmAway && results.InOrbit;
            Finish(results, results.Passed);
        }

        private sealed class Down : RunInfo
        {
            public FrameTimer.Speed Ahead = new FrameTimer.Speed(), Window = new FrameTimer.Speed();
            public double Brightest;
            public bool Seated, Passed;
        }

        /// <summary>The air glowing outside the windows. Nothing flies a capsule home yet, so it's put on its way down and held there.</summary>
        private IEnumerator ComeDown()
        {
            var results = new Down();
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = true;
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            yield return Press(Key.P);
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 300, 120);
            Mission mission = _flight.Mission!;
            mission.Separate();
            yield return Wait(1);
            Flight.Flight upper = mission.Upper;
            FlightState state = upper.State;
            double height = 0, speed = 0;
            void Steady()
            {
                Vec3d up = state.Position.Normalized, along = (CelestialBody.East(state.Position) - up * 0.03).Normalized;
                state.Position = up * (CelestialBody.Earth.Radius + height);
                state.Velocity = along * speed + CelestialBody.Earth.GroundVelocity(state.Position);
                state.Attitude = Quatd.Between(Vec3d.UnitY, -along).Normalized;
                state.TurnRate = Vec3d.Zero;
                results.Brightest = Math.Max(results.Brightest, Reentry.Of(upper, 4.6).Glow);
            }
            IEnumerator Hold(double seconds, Action<FrameTimer.Speed>? done = null)
            {
                RealTime(true);
                var timer = new FrameTimer();
                for (int i = 0; i < 5; i++) { Steady(); yield return null; }
                while (timer.Seconds < seconds) { Steady(); yield return null; timer.Tick(); }
                done?.Invoke(timer.Read());
            }
            foreach (var (name, high, fast) in new[] { ("1 pink", 54_000.0, 2_220.0), ("2 hottest", 38_000, 2_080), ("3 late", 31_000, 1_760) })
            {
                (height, speed) = (high, fast);
                foreach (var (way, up, aside) in new[] { ("ahead", 0, 0), ("left", 5, -75), ("right", 5, 75) })
                {
                    Seat.Looks = (up * Constants.Degree, aside * Constants.Degree);
                    bool timed = name[0] == '2';
                    yield return Hold(timed ? 3 : 0.3, timed && way == "ahead" ? speeds => results.Ahead = speeds : timed && way == "left" ? speeds => results.Window = speeds : (Action<FrameTimer.Speed>?)null);
                    results.Seated = Seat.Inside;
                    Steady();
                    yield return Picture($"{name}, {way}");
                }
                yield return Press(Key.V);
                yield return Hold(0.3);
                Steady();
                yield return Picture($"{name}, outside");
                yield return Press(Key.V);
            }
            results.Passed = results.Seated && results.Brightest > 0.6;
            Finish(results, results.Passed);
        }

        private sealed class Homeward : RunInfo
        {
            public FrameTimer.Speed Hottest = new FrameTimer.Speed(), Low = new FrameTimer.Speed();
            public double WaitsFor, Brightest, MostLoad, FromSpot, TouchedAt;
            public bool ByHand, Passed;
        }

        /// <summary>Home from orbit with the real keys, filmed. It skips the climb: the capsule is put in orbit once the booster is off.</summary>
        private IEnumerator ComeHome()
        {
            var results = new Homeward();
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = false;
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            RealTime(false);
            yield return Press(Key.P);
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 300, 120);
            Mission mission = _flight.Mission!;
            Flight.Flight capsule = mission.Upper;
            FlightState state = capsule.State;
            mission.Separate();
            yield return Until("the engine", () => state.EngineOn, 30);
            capsule.CutOff();
            Vec3d up = state.Position.Normalized;
            state.Position = up * (CelestialBody.Earth.Radius + 99_500);
            state.Velocity = CelestialBody.East(state.Position) * CelestialBody.Earth.CircularSpeed(99_500);
            state.TurnRate = Vec3d.Zero;
            mission.Separate();
            yield return Until("the booster", () => mission.Booster!.State.Phase != FlightPhase.Flying, 120);
            yield return Frames(3);
            yield return Picture("1 in orbit");
            yield return Press(Key.P);
            if (mission.Home == null) throw new InvalidOperationException("P didn't start the way home.");
            CapsulePilot home = mission.Home;
            results.WaitsFor = home.BurnsAt!.Value - mission.Time;
            yield return Picture("2 heading home");
            Hold(Key.T);
            while (mission.Time < home.BurnsAt - 80) yield return null;
            Hold();
            ChaseCamera chase = _flight.View.Chase;
            void Note()
            {
                results.Brightest = Math.Max(results.Brightest, Reentry.Of(capsule, 4.6).Glow);
                if (state.Phase == FlightPhase.Flying) results.MostLoad = Math.Max(results.MostLoad, capsule.Read().AirAcceleration.Length / Constants.StandardGravity);
            }
            void Outside(double turn, double pitch, double far) { Note(); (chase.Yaw, chase.Pitch, chase.Distance) = (turn, pitch, far); }
            yield return Film("a trunk", 2, () => mission.Time < home.BurnsAt - 55, () => Outside(0.6, 0.25, 22));
            Time.captureDeltaTime = 0.3f;
            while (home.Now == WayHome.Step.Wait) yield return null;
            yield return Film("b burn", 4, () => home.Now == WayHome.Step.Burn, () => Outside(0.9, 0.1, 16));
            Time.captureDeltaTime = 0.3f;
            while (capsule.Altitude > 60_000) yield return null;
            yield return Film("c hot", 8, () => capsule.Altitude > 44_000, () => Outside(2.4, 0.15, 24));
            yield return Press(Key.V);
            Seat.Looks = (5 * Constants.Degree, -60 * Constants.Degree);
            RealTime(true);
            yield return Timed(3, timer => results.Hottest = timer);
            RealTime(false);
            yield return Film("d seat", 5, () => capsule.Altitude > 33_000, Note);
            yield return Press(Key.V);
            yield return Film("e after", 8, () => !capsule.UnderParachutes, () => Outside(2.4, 0.2, 24));
            // From here the game picks how far away the camera is.
            void Around(double turn, double pitch) { Note(); (chase.Yaw, chase.Pitch) = (turn, pitch); }
            yield return Film("f drogues", 1, () => state.Time < state.DroguesOutAt + 7, () => Around(1.3, 0.1));
            yield return Picture("3 drogues");
            Time.captureDeltaTime = 0.2f;
            while (capsule.Altitude > 2_600) yield return null;
            // The big ones by hand, higher than the autopilot does it.
            yield return Press(Key.P);
            yield return Frames(30);
            yield return Picture("3 by hand");
            yield return Press(Key.G);
            results.ByHand = mission.Home == null && !double.IsInfinity(state.MainsOutAt);
            while (double.IsInfinity(state.MainsOutAt)) yield return null;
            yield return Film("g mains", 1.2f, () => state.Time < state.MainsOutAt + 17, () => Around(1.5, 0.05));
            yield return Picture("4 mains");
            RealTime(true);
            yield return Timed(3, timer => results.Low = timer);
            RealTime(false);
            (chase.Distance, chase.Pitch) = (14, -0.9);
            for (int i = 0; i < 60; i++) yield return null;
            yield return Picture("5 looking up");
            Time.captureDeltaTime = 0.2f;
            while (capsule.Altitude > 30) yield return null;
            yield return Film("h splashdown", 1.6f, () => state.Phase == FlightPhase.Flying || state.Time < state.AfloatSince + 17, () => { Around(2.9, 0.14); if (state.Phase == FlightPhase.Flying) chase.Distance = 100; });
            yield return Picture("6 afloat");
            results.TouchedAt = capsule.Touch.down;
            results.FromSpot = (CelestialBody.Earth.PointAbove(GroundSite.Splashdown, 0, state.Time) - state.Position).Length;
            results.Passed = results.Brightest > 0.5 && results.MostLoad < 5 && results.FromSpot < 2_500 && mission.CapsuleHome && results.TouchedAt < 10 && results.ByHand && mission.Trunk != null;
            Finish(results, results.Passed);
        }

        /// <param name="times">How many times faster than real it goes.</param>
        private IEnumerator Film(string name, float times, Func<bool> on, Action aim)
        {
            string folder = $"{System.IO.Path.ChangeExtension(SavePath, null)} film {name}";
            if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            System.IO.Directory.CreateDirectory(folder);
            Time.captureDeltaTime = times / 30;
            // A run for the parachutes alone goes past everything before them.
            if (name[0] < 'f' && Environment.GetCommandLineArgs().Contains("-chutes"))
            {
                Time.captureDeltaTime = 0.3f;
                for (; on(); aim()) yield return null;
                RealTime(false);
                yield break;
            }
            for (int i = 0; on() && i < 500; i++)
            {
                aim();
                yield return new WaitForEndOfFrame();
                Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes($"{folder}/{i:0000}.jpg", picture.EncodeToJPG(92));
                Destroy(picture);
                yield return null;
            }
            RealTime(false);
        }

        private void Finish(RunInfo results, bool passed)
        {
            results.Save(SavePath);
            Debug.Log($"Boarding {(passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(passed ? 0 : 1);
        }

        /// <summary>Stands somewhere on the crew tower's own line, looking at the tower.</summary>
        private void At(double along, double up, double aside) => _on.Put(CrewTower.OnSite(along, up, aside), CrewTower.Outward);

        private IEnumerator Go(double seconds, params Key[] keys)
        {
            Hold(keys);
            yield return Wait(seconds);
        }

        private static IEnumerator Wait(double seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        private IEnumerator Look(string name, double up)
        {
            _on.Pitch = up * Constants.Degree;
            yield return null;
            yield return Picture(name);
        }

        private static IEnumerator Timed(double seconds, Action<FrameTimer.Speed> done)
        {
            // Saving a picture takes a moment.
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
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
