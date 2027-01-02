using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SpaceRace.Building;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using SpaceRace.Menus;
using SpaceRace.Walking;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Base
{
    /// <summary>Rides the lift, crosses the walkway, and takes a seat. With -crewflight it launches in first person instead, up to 30 km, or to orbit with -orbit. With -crewship it goes up to the large ship, through its cabin and into a seat, and lifts off. With -crewdown it skips the climb and falls back from orbit, engine first. With -crewout it goes out through the nose in orbit and back in. With -crewdock it docks with a station and floats through all its rooms, and with -stationwalk it goes out of its airlock. Saves pictures and quits.</summary>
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

        private sealed class ShipBoarded : RunInfo
        {
            public FrameTimer.Speed AtTheTower = new FrameTimer.Speed(), InTheCabin = new FrameTimer.Speed(), InTheSeat = new FrameTimer.Speed();
            public double Rode, Height;
            public bool InTheLift, AtTheTop, UpTheLadder, AtTheSeat, Aboard, Docked, ArmAway, Passed;
        }

        private OnFoot _on = null!;
        /// <summary>The way up that this run takes.</summary>
        private CrewTower _tower = CrewTower.Small();
        private LaunchFlight _flight = null!;
        private Walker Walker => _on.Walker;
        private Cockpit Seat => _flight.Cockpit!;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            yield return Environment.GetCommandLineArgs().Contains("-crewflight") ? Fly() : Environment.GetCommandLineArgs().Contains("-crewdown") ? ComeDown() : Environment.GetCommandLineArgs().Contains("-crewhome") ? ComeHome() : Environment.GetCommandLineArgs().Contains("-crewout") ? GoOut() : Environment.GetCommandLineArgs().Contains("-crewdock") ? DockWithStation() : Environment.GetCommandLineArgs().Contains("-stationwalk") ? WalkFromStation() : Environment.GetCommandLineArgs().Contains("-armroom") ? WorkTheArm() : Environment.GetCommandLineArgs().Contains("-armride") ? RideTheArm() : Environment.GetCommandLineArgs().Contains("-crewship") ? BoardShip() : Board();
        }

        private IEnumerator Board()
        {
            var results = new Boarded();
            var clock = Stopwatch.StartNew();
            yield return ClickWithMouse("Explore");
            yield return Until("the site", () => (_on = FindAnyObjectByType<OnFoot>()) != null && _on.Walker != null && !LoadingScreen.Covering);
            _tower = _on.Site.ToCapsule.Tower;
            results.Loading = clock.Elapsed.TotalSeconds;
            yield return Frames(20);
            yield return Look("01 first look", 15);
            At(8, 0.4, -30);
            Walker.Turn = _tower.Outward - 1.2;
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
            Walker.Turn = _tower.Outward + Math.PI;
            yield return Look("04 in the lift", 5);
            yield return Press(Key.E);
            double from = Walker.Feet.Y;
            yield return Wait(0.8);
            yield return Look("05 doors shutting", 0);
            yield return Until("half way up", () => _tower.Lift.Height > 30);
            yield return Look("06 riding", -5);
            yield return Until("the top", () => _tower.Lift.Waiting && _tower.Lift.Up, 120);
            results.Rode = Walker.Feet.Y - from;
            results.AtTheTop = Math.Abs(results.Rode - _tower.Floor) < 0.1 && Walker.OnGround;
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
            results.Crossed = _tower.Seen(Walker.Feet).along;
            results.AtTheHatch = _on.Boarding.InReach(Walker);
            yield return Look("09 at the hatch", -10);
            if (!results.AtTheHatch) At(3.1, _tower.Floor + 0.05, 0);
            Walker.Turn = _tower.Outward + Math.PI;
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

        private IEnumerator BoardShip()
        {
            var results = new ShipBoarded();
            yield return ClickWithMouse("Explore");
            yield return Until("the site", () => (_on = FindAnyObjectByType<OnFoot>()) != null && _on.Walker != null && !LoadingScreen.Covering);
            _tower = _on.Site.ToShip.Tower;
            RealTime(false);
            At(60, 0.5, -45);
            Walker.Turn = _tower.Outward + Math.PI + 0.62;
            yield return Frames(20);
            yield return Look("20 tower from the ground", 28);
            At(25.3, 0.4, -12.5);
            Walker.Turn = _tower.IntoLift;
            yield return Frames(20);
            yield return Look("21 stairs to the lift", 5);
            RealTime(true);
            yield return Timed(1.5, timer => results.AtTheTower = timer);
            RealTime(false);
            yield return WalkTo(25.3, -2.9);
            yield return WalkTo(22.6, -2.9);
            Walker.Turn = _tower.IntoLift;
            yield return Look("22 lift doors", 0);
            yield return WalkTo(22.6, -0.2);
            results.InTheLift = _on.Boarding.InReach(Walker) && Walker.OnGround;
            Walker.Turn = _tower.IntoLift + Math.PI;
            double from = Walker.Feet.Y;
            yield return Press(Key.E);
            yield return Until("half way up", () => _tower.Lift.Height > 45);
            yield return Look("23 riding", -5);
            yield return Until("the top", () => _tower.Lift.Waiting && _tower.Lift.Up, 120);
            results.Rode = Walker.Feet.Y - from;
            results.AtTheTop = Math.Abs(results.Rode - _tower.Lift.Rise) < 0.1 && Walker.OnGround;
            Must(results.AtTheTop, FormattableString.Invariant($"ride up, they went {results.Rode:F1} m"));
            yield return Look("24 doors open at the top", 0);
            yield return WalkTo(22.8, -4);
            yield return WalkTo(22.8, -6.65);
            Walker.Turn = _tower.Outward + Math.PI;
            yield return Look("25 landing", 0);
            yield return WalkTo(12, -6.65);
            yield return Look("26 walkway", 0);
            yield return WalkTo(-2.6, -6.5);
            Walker.Turn = _tower.Outward + 0.42;
            yield return Look("27 round room and the ship's door", -5);
            yield return WalkTo(-2.31, -5.10);
            yield return WalkTo(-1.40, -3.10);
            // From here on places are the ones in the ship's own model.
            yield return LookIn("28 main floor", -1, 0.6, 5);
            yield return InShip(2.0, 1.0);
            yield return LookIn("29 to the ladder", -1, -0.3, 10);
            RealTime(true);
            yield return Timed(2, timer => results.InTheCabin = timer);
            RealTime(false);
            yield return InShip(0, 1.7);
            yield return InShip(-2.4, 1.5);
            yield return LookIn("30 at the ladder", -0.3, -1, 25);
            yield return Press(Key.E);
            yield return Wait(2.2);
            yield return Picture("31 on the ladder");
            for (int i = 0; i < 3; i++)
            {
                yield return Wait(0.3);
                yield return Look($"31 on the ladder {i}", i == 1 ? -60 : -12);
            }
            yield return Until("the deck", () => !_on.Boarding.Busy, 20);
            results.UpTheLadder = Math.Abs(Walker.Feet.Y - _tower.Floor - CrewDeckModel.Deck) < 0.15;
            Must(results.UpTheLadder, "climb the ladder");
            yield return LookIn("32 upper deck", 1, -0.6, 0);
            yield return InShip(-1.74, -0.81);
            yield return InShip(-1.26, -1.45);
            yield return InShip(-0.62, -1.82);
            yield return LookIn("33 behind the seat", 0.05, -1, -8);
            results.AtTheSeat = _on.Boarding.InReach(Walker);
            Must(results.AtTheSeat, "reach the seat");
            yield return Press(Key.E);
            for (int i = 0; i < 7; i++)
            {
                yield return Wait(0.45);
                yield return Picture($"34 sitting down {i:00}");
            }
            VabFlight flight = null!;
            yield return Until("the flight", () => (flight = FindAnyObjectByType<VabFlight>()) != null && flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
            results.Aboard = flight.Cockpit != null && flight.Cockpit.Inside;
            Cockpit seat = flight.Cockpit!;
            foreach (var (name, up, aside) in new[] { ("ahead", 0, 0), ("left", 0, -80), ("right", 0, 80), ("up", 45, 0), ("down", -50, 0) })
            {
                seat.Looks = (up * Constants.Degree, aside * Constants.Degree);
                yield return Frames(2);
                yield return Picture("35 seat, " + name);
            }
            seat.Looks = (0, 0);
            RealTime(true);
            yield return Timed(3, timer => results.InTheSeat = timer);
            RealTime(false);
            CrewTower crew = flight.View.HeavyPad.Crew;
            results.Docked = crew.Docked;
            seat.Inside = false;
            flight.View.Chase.Distance = 60;
            flight.View.Chase.Focus = 90;
            yield return Press(Key.Space);
            yield return Wait(1);
            yield return Picture("36 walkway from outside");
            yield return Until("the walkway half way", () => crew.Away > 0.5, 60);
            yield return Picture("37 walkway swinging");
            yield return Until("liftoff", () => flight.Built.Rocket.State.Phase == FlightPhase.Flying, 60);
            results.ArmAway = crew.Away == 1;
            seat.Inside = true;
            yield return Wait(4);
            yield return Picture("38 lifting off, from the seat");
            yield return Wait(14);
            yield return Picture("39 climbing, from the seat");
            seat.Inside = false;
            yield return Frames(3);
            yield return Picture("40 climbing, from outside");
            results.Height = flight.Built.Rocket.Altitude;
            yield return CapsuleSeat();
            results.Passed = results.InTheLift && results.AtTheTop && results.UpTheLadder && results.AtTheSeat && results.Aboard && results.Docked && results.ArmAway && results.Height > 500;
            Finish(results, results.Passed);
        }

        /// <summary>The small capsule's screens and hands, on the pad and on the way up.</summary>
        private IEnumerator CapsuleSeat()
        {
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = true;
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the capsule", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            _flight.ShowOverlay(false);
            Seat.Looks = (-24 * Constants.Degree, -36 * Constants.Degree);
            yield return Frames(3);
            yield return Picture("50 capsule, on the pad");
            yield return Press(Key.P);
            yield return Wait(0.3);
            yield return Picture("51 capsule, touching the screen");
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 80, 120);
            yield return Wait(20);
            yield return Picture("52 capsule, climbing");
            Seat.Looks = (-60 * Constants.Degree, 6 * Constants.Degree);
            yield return Frames(3);
            yield return Picture("53 capsule, hands");
        }

        /// <summary>Stops the run right away, because everything after this would be wrong too.</summary>
        private void Must(bool worked, string what)
        {
            if (worked) return;
            var (along, up, aside) = _tower.Seen(Walker.Feet);
            throw new InvalidOperationException(FormattableString.Invariant($"Couldn't {what}. They're at {along:F2}, {up:F2}, {aside:F2} on the tower."));
        }

        /// <summary>Walks straight to a spot on the tower, seen as in <see cref="CrewTower"/>, and stops the run if something is in the way.</summary>
        private IEnumerator WalkTo(double along, double aside)
        {
            float started = Time.time;
            Vec3d spot = _tower.OnSite(along, 0, aside);
            double far;
            _on.Pitch = 0;
            while ((far = Math.Sqrt(Math.Pow(spot.X - Walker.Feet.X, 2) + Math.Pow(spot.Z - Walker.Feet.Z, 2))) > 0.12 && Time.time - started < 15)
            {
                Walker.Turn = Math.Atan2(spot.X - Walker.Feet.X, spot.Z - Walker.Feet.Z);
                Hold(Key.W);
                yield return null;
            }
            Hold();
            Must(far <= 0.12, FormattableString.Invariant($"walk to {along:F2}, {aside:F2}"));
            yield return Until("standing still", () => Walker.Velocity.Length < 0.05);
        }

        /// <summary>The same for a spot in the ship's model.</summary>
        private IEnumerator InShip(double x, double y) => WalkTo(y, -x);

        private IEnumerator LookIn(string name, double x, double y, double up)
        {
            Vec3d way = _tower.OnSite(y, 0, -x) - _tower.OnSite(0, 0, 0);
            Walker.Turn = Math.Atan2(way.X, way.Z);
            return Look(name, up);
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
            // P would go to the station first.
            mission.ComeHome(true);
            yield return Frames(3);
            if (mission.Home == null) throw new InvalidOperationException("It didn't start the way home.");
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

        private sealed class Outdoors : RunInfo
        {
            public FrameTimer.Speed Outside = new FrameTimer.Speed();
            public double OpenTook, ShutTook, GasUsed, HeldStill;
            public bool NeedsTheSuit, WentOut, CameBackIn, StayedPut, BackInTheSeat, Passed;
        }

        /// <summary>Out of the seat, into the other suit, out through the nose on the suit's own jets, round to the side hatch, and back.</summary>
        private IEnumerator GoOut()
        {
            var results = new Outdoors();
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = true;
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            RealTime(false);
            yield return Press(Key.P);
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 300, 120);
            Mission mission = _flight.Mission!;
            FlightState state = mission.Upper.State;
            mission.Separate();
            yield return Until("the engine", () => state.EngineOn, 30);
            mission.Upper.CutOff();
            Vec3d up = state.Position.Normalized;
            state.Position = up * (CelestialBody.Earth.Radius + 99_500);
            state.Velocity = CelestialBody.East(state.Position) * CelestialBody.Earth.CircularSpeed(99_500);
            state.TurnRate = Vec3d.Zero;
            mission.Separate();
            yield return Until("a free capsule", () => mission.CanOpenNose, 30);
            yield return Wait(8);
            mission.Autopilot = false;
            NoseHatch nose = mission.Nose!;
            Vector3 Here() => Seat.Afloat!.At;
            IEnumerator Head(string name, float turn, float lift)
            {
                (Seat.Afloat!.Turn, Seat.Afloat.Up) = (turn * Mathf.Deg2Rad, lift * Mathf.Deg2Rad);
                yield return Frames(2);
                yield return Picture(name);
            }
            IEnumerator To(float brakes, float fastest, params Vector3[] path)
            {
                foreach (Vector3 place in path)
                {
                    float from = Time.time;
                    while (Vector3.Distance(Here(), place) > 0.2f)
                    {
                        if (Steering.Toward(Seat.Afloat!, place, brakes, fastest)) Hold(Key.W);
                        else Hold();
                        yield return null;
                        if (Time.time - from < 60) continue;
                        yield return Picture("99 stuck");
                        throw new InvalidOperationException($"They got stuck at {Here():F2} on the way to {place:F2}.");
                    }
                    Hold();
                    yield return Wait(0.5);
                }
            }
            yield return Press(Key.E);
            if (Seat.Afloat == null) throw new InvalidOperationException("E didn't get them out of the seat.");
            yield return Wait(1.2);
            yield return Head("70 out of the seat", 0, 0);
            yield return Press(Key.C);
            results.NeedsTheSuit = !nose.Opens;
            yield return Frames(5);
            yield return To(1.7f, 1, new Vector3(-0.15f, 1.25f, -1.0f));
            yield return Head("71 where the suits are", 180, 0);
            yield return Press(Key.E);
            yield return Wait(1);
            if (!Seat.Afloat.Suited) throw new InvalidOperationException("E by the side hatch didn't change the suit.");
            yield return Head("72 at the ceiling hatch", 40, 65);
            yield return Press(Key.C);
            double began = mission.Time;
            Quatd held = state.Attitude;
            yield return Until("half the air", () => nose.Air.Pressure < 50_000, 60);
            yield return Head("73 air going out", 0, 10);
            yield return Press(Key.V);
            ChaseCamera chase = _flight.View.Chase;
            (chase.Distance, chase.Pitch) = (11, 0.5);
            yield return Frames(3);
            yield return Picture("74 nose cap from outside");
            yield return Press(Key.V);
            yield return Until("the hatch halfway", () => nose.Hatch > 0.6, 90);
            yield return Head("75 hatch on its way", 40, 55);
            yield return Until("the hatch", () => nose.IsOpen, 60);
            results.OpenTook = mission.Time - began;
            yield return Head("76 hatch open", 20, 65);
            yield return To(1.7f, 0.8f, new Vector3(-0.35f, 1.6f, -0.45f), new Vector3(-0.15f, 1.95f, -0.15f), new Vector3(0, 2.4f, 0));
            yield return Head("77 in the tunnel", 0, 80);
            yield return To(0.08f, 0.5f, new Vector3(0, 4.6f, -0.1f), new Vector3(0, 5.6f, -1.5f));
            results.WentOut = Seat.Out;
            yield return Head("78 back at the nose", 0, -60);
            Vector3 stays = Here();
            yield return Wait(4);
            results.HeldStill = Vector3.Distance(Here(), stays);
            yield return Press(Key.V);
            yield return Head("79 from behind", 0, -35);
            yield return Press(Key.V);
            yield return To(0.08f, 0.5f, new Vector3(0, 4.5f, -4.5f), new Vector3(0, 1.8f, -5));
            yield return Head("80 the whole capsule", 0, 0);
            yield return Press(Key.V);
            yield return Head("81 from behind at the side", 25, -5);
            yield return Press(Key.V);
            RealTime(true);
            yield return Timed(3, timer => results.Outside = timer);
            RealTime(false);
            results.GasUsed = mission.SuitJets.FullTank - mission.SuitJets.Gas;
            yield return To(0.08f, 0.5f, new Vector3(0, 4.8f, -4), new Vector3(0, 5.3f, -0.1f));
            yield return Head("82 down into the nose", 0, -85);
            yield return To(0.08f, 0.3f, new Vector3(0, 3.2f, 0));
            results.CameBackIn = !Seat.Out && !Seat.Flies;
            yield return To(1.7f, 0.8f, new Vector3(0, 2.4f, 0), new Vector3(-0.15f, 1.95f, -0.15f), new Vector3(-0.35f, 1.6f, -0.45f), new Vector3(-0.15f, 1.25f, -1.0f));
            yield return Press(Key.C);
            began = mission.Time;
            yield return Until("a shut nose", () => nose.IsShut, 120);
            results.ShutTook = mission.Time - began;
            results.StayedPut = Quatd.Between(held.Rotate(Vec3d.UnitY), state.Attitude.Rotate(Vec3d.UnitY)).W > 0.999;
            yield return Press(Key.E);
            yield return Wait(1);
            if (Seat.Afloat.Suited) throw new InvalidOperationException("E by the side hatch didn't change the suit back.");
            yield return To(1.7f, 1, new Vector3(-0.3f, 1.5f, -0.5f));
            yield return Head("83 in the launch suit", 0, 0);
            yield return Press(Key.E);
            yield return Wait(1.2);
            results.BackInTheSeat = Seat.Afloat == null && Seat.Inside;
            yield return Picture("84 seated again");
            results.Passed = results.NeedsTheSuit && results.WentOut && results.CameBackIn && results.BackInTheSeat && results.HeldStill < 0.1;
            Finish(results, results.Passed);
        }

        /// <summary>Where each part of the station is that the capsule flies to.</summary>
        private Dictionary<string, Pose> _places = new Dictionary<string, Pose>();

        /// <summary>Launches the small capsule and puts it next to a station with every room.</summary>
        /// <param name="place">Where from the port at the bottom, along that port's axes.</param>
        /// <param name="withArm">There's a robot arm on top of the node.</param>
        private IEnumerator NextToStation(Vec3d place, bool withArm = false)
        {
            LaunchFlight.Design = RocketPlan.Crew;
            LaunchFlight.Aboard = false;
            SavedStation.Save(TestStation.EveryRoom(withArm, out _places));
            LoadingScreen.Go(LaunchFlight.Scene);
            yield return Until("the flight", () => (_flight = FindAnyObjectByType<LaunchFlight>()) != null && _flight.Mission != null && !LoadingScreen.Covering);
            yield return Frames(20);
            RealTime(false);
            yield return Press(Key.P);
            yield return Until("liftoff", () => _flight.Mission!.Upper.Altitude > 300, 120);
            Mission mission = _flight.Mission!;
            FlightState state = mission.Upper.State;
            Dock dock = mission.Dock!;
            mission.Separate();
            yield return Until("the engine", () => state.EngineOn, 30);
            mission.Upper.CutOff();
            void Beside(Vec3d place)
            {
                (state.Position, state.Velocity) = (dock.Station.PointAt(dock.Port.Point(place)), dock.Station.Velocity);
                (state.Attitude, state.TurnRate) = (dock.Held * Quatd.FromAxisAngle(Vec3d.UnitY, -Math.Atan2(CapsuleVisitor.SeatUp.X, CapsuleVisitor.SeatUp.Z)), Vec3d.Zero);
            }
            // The booster can't be next to the station when it's let go, so that comes first. From down there the bottom port is the nearest.
            Beside(new Vec3d(0, -3_000, 0));
            state.Position = dock.Station.PointAt(new Vec3d(0, -3_000, 0));
            mission.Separate();
            yield return Until("a free capsule", () => mission.CanComeHome, 30);
            mission.Autopilot = false;
            Beside(place);
        }

        private StationRooms Station => (StationRooms)Seat.Afloat!.Rooms;
        /// <summary>A place in or on one of the station's parts, from that part's own axes to the cabin's.</summary>
        private Vector3 On(string part, double x, double y, double z) => Station.OnStation(_places[part].Point(new Vec3d(x, y, z)));

        private void Face(Vector3 toward)
        {
            Vector3 way = Quaternion.Inverse(Seat.Afloat!.Stands) * (toward - Seat.Afloat.At).normalized;
            (Seat.Afloat.Turn, Seat.Afloat.Up) = (Mathf.Atan2(way.x, way.z), Mathf.Asin(way.y));
        }

        private IEnumerator Head(string name, Vector3 toward)
        {
            Face(toward);
            yield return Frames(3);
            yield return Picture(name);
        }

        private IEnumerator To(params Vector3[] path) => To(1.7f, 1, path);
        /// <param name="brakes">What stops them, in m/s². It's 1.7 for hands.</param>
        private IEnumerator To(float brakes, float fastest, params Vector3[] path)
        {
            foreach (Vector3 place in path)
            {
                float started = Time.time;
                while (Vector3.Distance(Seat.Afloat!.At, place) > 0.25f)
                {
                    if (Steering.Toward(Seat.Afloat, place, brakes, fastest)) Hold(Key.W);
                    else Hold();
                    yield return null;
                    if (Time.time - started < 60) continue;
                    yield return Picture("99 stuck");
                    throw new InvalidOperationException($"They got stuck at {Seat.Afloat.At:F2} on the way to {place:F2}.");
                }
                Hold();
                yield return Wait(0.4);
            }
        }

        /// <summary>Opens the docked capsule's hatch and floats into the node.</summary>
        private IEnumerator IntoTheNode()
        {
            NoseHatch nose = _flight.Mission!.Nose!;
            yield return Press(Key.V);
            yield return Press(Key.E);
            yield return Wait(1.2);
            yield return Press(Key.C);
            yield return Until("the hatch", () => nose.IsOpen, 60);
            yield return To(new Vector3(-0.35f, 1.6f, -0.45f), new Vector3(-0.15f, 1.95f, -0.15f), new Vector3(0, 2.4f, 0));
            yield return Head("97 in the tunnel", new Vector3(0, 9, 0));
            yield return To(new Vector3(0, 3.4f, 0), On("node", 0, 0.4, 0), On("node", 0, 2.5, 0));
        }

        /// <summary>Back from the node to the seat.</summary>
        private IEnumerator BackToTheSeat()
        {
            NoseHatch nose = _flight.Mission!.Nose!;
            yield return To(On("node", 0, 2.5, 0), On("node", 0, 0.4, 0), new Vector3(0, 3.4f, 0), new Vector3(0, 2.4f, 0), new Vector3(-0.15f, 1.95f, -0.15f), new Vector3(-0.35f, 1.6f, -0.45f), new Vector3(-0.3f, 1.25f, -0.7f));
            yield return Press(Key.C);
            yield return Until("a shut hatch", () => nose.Hatch == 0, 60);
            yield return Press(Key.E);
            yield return Wait(1.2);
        }

        private sealed class AtStation : RunInfo
        {
            public FrameTimer.Speed Near = new FrameTimer.Speed(), InNode = new FrameTimer.Speed(), InLab = new FrameTimer.Speed();
            public double HeldStill, GasUsed, DockTook, HardestHit, BackedOff;
            public int RoomsSeen;
            public bool MovedByHand, Docked, BackInTheSeat, Undocked, Passed;
        }

        /// <summary>Next to the station by hand, docked by the autopilot, through every room and back to the seat, and off again.</summary>
        private IEnumerator DockWithStation()
        {
            var results = new AtStation();
            yield return NextToStation(new Vec3d(3, -70, 2));
            Mission mission = _flight.Mission!;
            FlightState state = mission.Upper.State;
            Dock dock = mission.Dock!;
            yield return Wait(4);
            ChaseCamera chase = _flight.View.Chase;
            yield return Picture("90 behind the station");
            double gas = state.Propellant[^1];
            Vec3d from = dock.Place;
            Hold(Key.D);
            yield return Wait(1.5);
            yield return Picture("91 jets to the right");
            Hold(Key.W);
            yield return Wait(4);
            yield return Picture("92 going in");
            Hold();
            yield return Wait(8);
            results.MovedByHand = dock.Place.Y > from.Y + 3;
            Vec3d stays = dock.Place;
            yield return Wait(5);
            results.HeldStill = (dock.Place - stays).Length;
            RealTime(true);
            yield return Timed(3, timer => results.Near = timer);
            RealTime(false);
            yield return Press(Key.V);
            Seat.Looks = (0, 0);
            yield return Wait(1);
            yield return Picture("93 from the seat");
            yield return Press(Key.V);
            double began = mission.Time;
            yield return Press(Key.P);
            if (mission.Meeting == null) throw new InvalidOperationException("P didn't start docking.");
            Hold(Key.T);
            yield return Until("the last meters", () => dock.Distance < 3, 400);
            Hold();
            (chase.Yaw, chase.Pitch, chase.Distance) = (1.9, -0.1, 14);
            yield return Until("the ring", () => dock.Distance < 0.9, 90);
            yield return Picture("94 almost there");
            yield return Until("a catch", () => !dock.Free, 60);
            yield return Picture("95 caught");
            yield return Until("docked", () => dock.IsDocked, 90);
            (results.DockTook, results.Docked, results.HardestHit) = (mission.Time - began, true, dock.HardestHit);
            chase.Distance = 32;
            yield return Wait(1);
            yield return Picture("96 docked");
            results.GasUsed = gas - state.Propellant[^1];

            // Out of the seat, through every room, and back.
            var seen = new HashSet<string>();
            IEnumerator See(string room, string name, double x, double y, double z)
            {
                // In the middle of a room there's nothing to hold on to, so they drift on.
                if (Station.InStation) seen.Add(dock.Station.RoomAt(dock.Station.Someone!.Value.At, null)!.Spec.Id);
                yield return Head(name, On(room, x, y, z));
            }
            yield return IntoTheNode();
            yield return See("node", "98 node", 0, 5, 0);
            yield return Head("99 node, a side hatch", On("node", 2.5, 2.5, 0));
            RealTime(true);
            yield return Timed(3, timer => results.InNode = timer);
            RealTime(false);
            double shortLab = CareerGame.Parts.Part("station_lab_short").Length, longLab = CareerGame.Parts.Part("station_lab_long").Length, dome = CareerGame.Parts.Part("station_window").Length, living = CareerGame.Parts.Part("station_living_room").Length;
            yield return To(On("node", 0, 3.3, 0));
            yield return Wait(2);
            yield return Head("100 through a hatch", On("lab_short", 0, 0.5, 0));
            yield return To(On("lab_short", 0, 0, 0), On("lab_short", 0, 2.2, 0));
            yield return See("lab_short", "101 short lab", 0, shortLab, 0);
            yield return To(On("lab_short", 0, shortLab, 0), On("living_room", 0, 1.7, 0.5));
            yield return See("living_room", "102 living room", 0, living, -0.3);
            yield return Head("103 living room, a window", On("living_room", 2.5, living / 2, 0.5));
            yield return To(On("living_room", 0, 0.4, 0), On("lab_short", 0, shortLab - 2, 0), On("lab_short", 0, 1, 0), On("node", 0, 2.5, 0), On("side_room", 0, 0.2, 0), On("side_room", 0, 2.6, 0));
            yield return See("side_room", "104 airlock", 0, 6, 0);
            yield return Head("105 airlock, the suits", On("side_room", -1.0, 4, 0));
            yield return Head("106 airlock, the jet packs", On("side_room", 1.0, 4, 0));
            yield return To(On("side_room", 0, 0.2, 0), On("node", 0, 2.5, 0), On("lab_long", 0, 0.2, 0), On("lab_long", 0, 3, 0));
            yield return See("lab_long", "107 long lab", 0, longLab, 0);
            yield return Head("108 long lab, looking back", On("lab_long", 0, 0, 0));
            RealTime(true);
            yield return Timed(3, timer => results.InLab = timer);
            RealTime(false);
            yield return To(On("lab_long", 0, 0.2, 0), On("node", 0, 2.5, 0), On("window", 0, dome - 0.2, 0), On("window", 0, dome - 1.5, 0));
            yield return See("window", "109 window", 0, 0, 0);
            yield return Head("110 window, to the side", On("window", 1.2, dome - 2.2, 0));
            results.RoomsSeen = seen.Count;
            yield return BackToTheSeat();
            results.BackInTheSeat = Seat.Afloat == null;
            yield return Press(Key.V);
            yield return Press(Key.X);
            yield return Until("free", () => dock.Free, 90);
            yield return Wait(6);
            yield return Picture("102 leaving");
            results.Undocked = true;
            results.BackedOff = dock.Distance;
            results.Passed = results.MovedByHand && results.HeldStill < 0.1 && results.HardestHit == 0 && results.RoomsSeen == 6 && results.BackInTheSeat && results.BackedOff > 0.4;
            Finish(results, results.Passed);
        }

        private sealed class FromStation : RunInfo
        {
            public FrameTimer.Speed ByHand = new FrameTimer.Speed(), OnPack = new FrameTimer.Speed(), InAirlock = new FrameTimer.Speed();
            public double AirOutTook, AirInTook, GasByHand, GasOnSuit, GasOnPack;
            public bool NeedsTheSuit, HeldOn, LetGo, TookHoldAgain, CameBackIn, WoreThePack, PackStayedOn, HungItBack, BackInTheSeat, Passed;
        }

        /// <summary>Out through the station's airlock: along the hull by hand, off it on the suit's jets, and then on a jet pack. Back in after that.</summary>
        private IEnumerator WalkFromStation()
        {
            var results = new FromStation();
            yield return NextToStation(new Vec3d(0, -3, 0));
            Mission mission = _flight.Mission!;
            yield return Press(Key.P);
            yield return Until("docked", () => mission.Dock!.IsDocked, 200);
            yield return IntoTheNode();
            StationAirlock room = mission.Dock!.Station.Parts.Single(part => part.Airlock != null).Airlock!;
            Vector3 Lock(double x, double y, double z) => On("side_room", x, y, z);
            yield return To(Lock(0, 0.2, 0), Lock(0, 2.2, 0.2));
            yield return Press(Key.E);
            results.NeedsTheSuit = !room.Empties;
            yield return To(Lock(-0.2, 3.4, 0));
            yield return Head("111 airlock, a suit", Lock(-1.0, 3.45, 0));
            yield return Press(Key.E);
            yield return Wait(1);
            if (!Seat.Afloat!.Suited) throw new InvalidOperationException("E by the suits didn't change the suit.");
            yield return Head("112 airlock, one suit taken", Lock(-1.0, 3.9, 0));
            yield return To(Lock(0, 2.2, 0.2));
            yield return Press(Key.E);
            double began = mission.Time;
            yield return Until("half the air", () => room.Air.Pressure < 50_000, 90);
            yield return Head("113 airlock, air going out", Lock(-1.33, 2.05, 0.12));
            yield return Until("the hatch halfway", () => room.Open > 0.5, 90);
            yield return Head("114 airlock, hatch sliding", Lock(0, 2.3, -1.4));
            yield return Until("the hatch", () => room.Open == 1, 30);
            results.AirOutTook = mission.Time - began;
            yield return Head("115 airlock, the way out", Lock(0, 2.06, -3));
            RealTime(true);
            yield return Timed(3, timer => results.InAirlock = timer);
            RealTime(false);

            // By hand, along the hull.
            yield return To(Lock(0, 2.05, -1.0), Lock(0, 2.05, -2.0));
            yield return Head("116 outside, holding on", Lock(0, 6, -2));
            yield return To(Lock(0, 2.9, -2.3), Lock(0, 4.6, -2.4));
            results.HeldOn = Seat.Out && !Seat.Flies && Seat.Afloat.Holds;
            yield return Press(Key.V);
            yield return Head("117 by hand, from behind", Lock(0, 0, -2.2));
            RealTime(true);
            yield return Timed(3, timer => results.ByHand = timer);
            RealTime(false);
            yield return Press(Key.V);
            results.GasByHand = mission.SuitJets.FullTank - mission.SuitJets.Gas;
            // Off it, and back to it.
            yield return To(0.08f, 0.5f, Lock(0, 4, -5));
            results.LetGo = Seat.Flies;
            yield return Head("118 off the hull", Lock(0, 1.5, 0));
            yield return To(0.08f, 0.4f, Lock(0, 3.4, -2.35));
            results.TookHoldAgain = Seat.Out && !Seat.Flies;
            results.GasOnSuit = mission.SuitJets.FullTank - mission.SuitJets.Gas;
            yield return Head("119 back at the way in", Lock(0, 2.06, -1));
            yield return To(Lock(0, 2.05, -2.15), Lock(0, 2.05, -1.2), Lock(0, 2.2, 0.1));
            results.CameBackIn = !Seat.Out && !Seat.Flies && room.Empties;

            // And once more on a jet pack.
            yield return To(Lock(0.1, 3.4, 0.2));
            yield return Press(Key.E);
            yield return Until("the jet pack", () => Seat.Afloat.Pack >= 0 && !Seat.Afloat.Gliding, 10);
            JetPack pack = Station.Packs[Seat.Afloat.Pack];
            yield return To(0.2f, 0.4f, Lock(0, 3.2, 0.1), Lock(0, 2.05, 0.1), Lock(0, 2.05, -2.6));
            results.WoreThePack = Seat.Out && Seat.Flies;
            yield return To(0.2f, 1, Lock(0, 3.5, -7));
            results.PackStayedOn = Seat.Flies && Seat.Afloat.Pack >= 0;
            yield return Press(Key.V);
            yield return Head("120 on a jet pack", On("node", 0, 2, 0));
            RealTime(true);
            yield return Timed(3, timer => results.OnPack = timer);
            RealTime(false);
            yield return Press(Key.V);
            yield return Head("121 the station from the airlock's side", On("node", 0, 2, 0));
            results.GasOnPack = pack.FullTank - pack.Gas;
            yield return To(0.2f, 0.8f, Lock(0, 2.05, -3.4));
            yield return To(0.2f, 0.4f, Lock(0, 2.05, 0.1), Lock(0, 3.2, 0.1));
            yield return Press(Key.E);
            yield return Until("the jet pack on its hanger", () => Seat.Afloat.Pack < 0 && !Seat.Afloat.Gliding, 10);
            results.HungItBack = !Seat.Flies && !Seat.Out;
            yield return To(Lock(0, 2.2, 0.3));
            yield return Press(Key.E);
            began = mission.Time;
            yield return Until("the air", () => room.Breathes && room.Flows == 0, 90);
            results.AirInTook = mission.Time - began;
            yield return To(Lock(-0.3, 3.4, 0));
            yield return Press(Key.E);
            yield return Wait(1);
            if (Seat.Afloat.Suited) throw new InvalidOperationException("E by the suits didn't change the suit back.");
            yield return Head("122 in the launch suit", Lock(0, 0, 0));
            yield return To(Lock(0, 2.2, 0), Lock(0, 0.2, 0));
            yield return BackToTheSeat();
            results.BackInTheSeat = Seat.Afloat == null;
            results.Passed = results.NeedsTheSuit && results.HeldOn && results.GasByHand == 0 && results.LetGo && results.TookHoldAgain && results.CameBackIn && results.WoreThePack && results.PackStayedOn && results.HungItBack && results.BackInTheSeat;
            Finish(results, results.Passed);
        }

        private sealed class OnArm : RunInfo
        {
            public FrameTimer.Speed Riding = new FrameTimer.Speed();
            public double CameIn, Moved;
            public bool Came, GotOn, WentBack, GotOff, HoldsAgain, CameBackIn, Passed;
        }

        /// <summary>Out through the airlock. The robot arm comes for them, they ride around on it, and it brings them back.</summary>
        private IEnumerator RideTheArm()
        {
            var results = new OnArm();
            yield return NextToStation(new Vec3d(0, -3, 0), withArm: true);
            Mission mission = _flight.Mission!;
            yield return Press(Key.P);
            yield return Until("docked", () => mission.Dock!.IsDocked, 200);
            yield return IntoTheNode();
            Station station = mission.Station!;
            StationAirlock room = station.Plate!.By.Airlock!;
            RobotArm arm = station.Arms[0];
            Vector3 Lock(double x, double y, double z) => On("side_room", x, y, z);
            yield return To(Lock(0, 0.2, 0), Lock(0, 2.2, 0.2), Lock(-0.2, 3.4, 0));
            yield return Press(Key.E);
            yield return Wait(1);
            yield return To(Lock(0, 2.2, 0.2));
            yield return Press(Key.E);
            yield return Until("the hatch", () => room.Open == 1, 90);
            yield return To(Lock(0, 2.05, -1.0), Lock(-0.2, 2.05, -2.3));
            Vector3 plate = Station.OnStation(station.Plate.Stowed.At);
            yield return Head("140 the foot plate by the hatch", plate);

            double began = mission.Time;
            yield return Press(Key.P);
            Hold(Key.T);
            yield return Until("the arm", () => !arm.Busy && mission.Time - began > 2, 120);
            Hold();
            (results.CameIn, results.Came) = (mission.Time - began, !arm.Stuck);
            yield return Wait(1);
            yield return Head("141 the arm is here", Station.OnStation(arm.Shape.Hand.At));
            yield return Press(Key.E);
            yield return Until("the plate in hand", () => Seat.Afloat!.Carries, 10);
            yield return Wait(1.6);
            yield return Picture("142 carrying the plate");
            yield return Press(Key.V);
            yield return Wait(0.3);
            yield return Picture("143 carrying it, from behind");
            yield return Until("on the arm", () => Seat.Afloat!.Strapped, 20);
            results.GotOn = true;
            yield return Wait(1);
            yield return Picture("144 on the arm, from behind");
            yield return Press(Key.V);
            Seat.Afloat!.Up = -1.2f;
            yield return Wait(0.3);
            yield return Picture("145 looking down at the boots");
            Seat.Afloat.Up = 0;
            Vec3d from = arm.Shape.Hand.At;
            Hold(Key.Space);
            yield return Wait(14);
            yield return Picture("146 riding");
            Hold(Key.D);
            yield return Wait(8);
            Hold();
            yield return Wait(3);
            results.Moved = (arm.Shape.Hand.At - from).Length;
            yield return Head("147 the station from the arm", On("node", 0, 2, 0));
            yield return Press(Key.V);
            yield return Wait(0.3);
            yield return Picture("148 on the arm with the station");
            RealTime(true);
            yield return Timed(3, timer => results.Riding = timer);
            RealTime(false);
            yield return Press(Key.V);

            yield return Press(Key.P);
            Hold(Key.T);
            yield return Until("the airlock", () => !arm.Busy, 90);
            Hold();
            yield return Wait(1);
            results.WentBack = arm.CanGiveBack;
            yield return Press(Key.E);
            yield return Until("off the arm", () => Seat.Afloat.Ride == null, 20);
            yield return Wait(0.5);
            results.GotOff = station.Plate.On == null;
            results.HoldsAgain = Seat.Out && !Seat.Flies;
            yield return Head("149 the plate is back", plate);
            yield return To(Lock(0, 2.05, -2.3), Lock(0, 2.05, -1.2), Lock(0, 2.2, 0.1));
            results.CameBackIn = !Seat.Out;
            results.Passed = results.Came && results.GotOn && results.Moved > 1 && results.WentBack && results.GotOff && results.HoldsAgain && results.CameBackIn;
            Finish(results, results.Passed);
        }

        private sealed class AtArm : RunInfo
        {
            public FrameTimer.Speed Looking = new FrameTimer.Speed(), Working = new FrameTimer.Speed();
            public double Moved, WalkTook;
            public bool TookHold, Walked, OnFile, LetGo, BackInTheSeat, Passed;
        }

        /// <summary>To the controls by the big window: the robot arm by hand, and a walk to another post by itself.</summary>
        private IEnumerator WorkTheArm()
        {
            var results = new AtArm();
            yield return NextToStation(new Vec3d(0, -3, 0), withArm: true);
            Mission mission = _flight.Mission!;
            yield return Press(Key.P);
            yield return Until("docked", () => mission.Dock!.IsDocked, 200);
            yield return IntoTheNode();
            RobotArm arm = mission.Station!.Arms[0];
            double dome = CareerGame.Parts.Part("station_window").Length;
            yield return To(On("window", 0, dome - 0.2, 0), On("window", 0, dome - 1.2, 0));
            yield return Head("130 the window room", On("window", 0, 0, 0));
            yield return Press(Key.E);
            yield return Until("the controls", () => Seat.Afloat!.Console != null && !Seat.Afloat.Gliding, 10);
            results.TookHold = true;
            yield return Wait(1);
            yield return Picture("131 at the controls");
            RealTime(true);
            yield return Timed(3, timer => results.Looking = timer);
            RealTime(false);
            Vec3d from = arm.Shape.Hand.At;
            Hold(Key.Space);
            yield return Wait(12);
            yield return Picture("132 moving it by hand");
            Hold();
            yield return Wait(4);
            results.Moved = (arm.Shape.Hand.At - from).Length;
            Seat.Afloat!.Up = 0.45f;
            yield return Wait(0.5);
            yield return Picture("133 out of the window");
            yield return Press(Key.V);
            yield return Wait(0.3);
            if (!Seat.Inside) throw new InvalidOperationException("V left the controls.");

            Vec3d foot = arm.Foot.At;
            double began = mission.Time;
            yield return Press(Key.P);
            RealTime(true);
            yield return Timed(3, timer => results.Working = timer);
            RealTime(false);
            Hold(Key.T);
            yield return Until("halfway", () => mission.Time - began > 60 || !arm.Busy, 60);
            Seat.Afloat.Up = -0.22f;
            yield return Picture("134 walking");
            yield return Until("the other post", () => !arm.Busy, 120);
            Hold();
            (results.WalkTook, results.Walked) = (mission.Time - began, !arm.Stuck && (arm.Foot.At - foot).Length > 1);
            yield return Wait(1);
            yield return Picture("135 on the other post");
            results.OnFile = (StationSave.Read(System.IO.File.ReadAllText(SavedStation.SavePath), CareerGame.Parts, CelestialBody.Earth).Arms[0].Foot.At - arm.Foot.At).Length < 0.01;
            yield return Press(Key.Tab);
            results.LetGo = Seat.Afloat.Console == null;
            yield return To(On("window", 0, dome - 0.2, 0));
            yield return BackToTheSeat();
            results.BackInTheSeat = Seat.Afloat == null;
            results.Passed = results.TookHold && results.Moved > 0.3 && results.Walked && results.OnFile && results.LetGo && results.BackInTheSeat;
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
        private void At(double along, double up, double aside) => _on.Put(_tower.OnSite(along, up, aside), _tower.Outward);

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
