using System;
using System.Collections;
using System.IO;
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
    /// Flies the large ship home from orbit with the real keys, and films it. It skips the climb: once the booster is off, the ship is put in
    /// orbit. Everything after that is a normal flight. Times frames near the hottest point and quits.
    /// </summary>
    public sealed class ReentryMeasure : VabRun
    {
        private const float Pace = 1 / 30f;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed OnTheHull = new FrameTimer.Speed(), Outside = new FrameTimer.Speed(), Falling = new FrameTimer.Speed();
            public double Brightest, BrightestAt, MostLoad, MostOff, WaitedFor, FromSpot, DriftByHand;
            public bool LostFocus, Passed;
        }

        private double _from;
        private readonly Results _results = new Results();
        private double Height => CelestialBody.Earth.Altitude(Rocket.State.Position);
        private bool Down => Rocket.State.Phase != FlightPhase.Flying;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Heavy).Name);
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
            while (Built.Pieces[0].State.Phase == FlightPhase.Flying) yield return null;
            yield return Picture("1 in orbit");
            yield return Press(Key.P);
            if (Built.Home == null) throw new InvalidOperationException("P didn't start the way home.");
            _results.WaitedFor = Built.Home.BurnsAt!.Value - Built.Time;
            yield return Picture("2 heading home");
            Hold(Key.T);
            while (Built.Home.BurnsAt > Built.Time + 60) yield return null;
            Hold();
            while (Built.Home.Now == HomePilot.Step.Wait) yield return null;
            Flight.ShowOverlay(false);
            yield return Film("film a burn", 1.5f, () => Built.Home.Now == HomePilot.Step.Burn, () => Look(new Vec3d(38, -26, 40), new Vec3d(0, -8, 0)));
            Time.captureDeltaTime = 0.3f;
            while (Height > 69_000) yield return null;
            yield return Film("film b hull", 15, () => Height > 50_000, Hull);
            yield return Timed(Hull, timed => _results.OnTheHull = timed);
            yield return Timed(() => Look(new Vec3d(-34, 26, 40), Vec3d.Zero), timed => _results.Outside = timed);
            _from = Built.Time;
            yield return Film("film c round", 6, () => Height > 41_000, Round);
            yield return Film("film d side", 15, () => Height > 12_000, () => Look(new Vec3d(-58, 14, 22), Vec3d.Zero));

            // The player has a go, and gives it back.
            Flight.View.Chase.Eyes = null;
            Flight.ShowOverlay(true);
            yield return Press(Key.P);
            if (Built.Home != null || !Rocket.State.BellyFirst) throw new InvalidOperationException("P didn't hand over the ship belly first.");
            Flight.View.Chase.Yaw = 0;
            Hold(Key.D);
            _from = Built.Time;
            yield return Film("film e by hand", 4, () => Built.Time < _from + 20, Feel);
            _results.DriftByHand = Vec3d.Dot(Rocket.SurfaceVelocity, CelestialBody.East(Rocket.State.Position));
            yield return Picture("3 by hand");
            Hold();
            yield return Press(Key.P);
            Flight.View.Chase.Distance = 75;
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 4) { yield return null; timer.Tick(); }
            _results.Falling = timer.Read();
            RealTime(false);
            yield return Film("film f down", 8, () => Height > 150, Feel);
            yield return Picture("4 low");
            while (!Down) yield return null;
            Vec3d spot = CelestialBody.Earth.PointAbove(GroundSite.LandingPad, 0, Rocket.State.Time);
            _results.FromSpot = (spot - Rocket.State.Position).Length;
            _results.LostFocus = LostFocus;
            _results.Passed = _results.Brightest > 0.5 && _results.FromSpot < 600 && _results.MostLoad < 4 && _results.MostOff < 35 && _results.DriftByHand > 8;
            _results.Save(SavePath);
            Debug.Log($"Coming home {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        /// <summary>Round the planet at 100 km from over the pad, with what's left after a climb.</summary>
        private void Orbit()
        {
            FlightState state = Rocket.State;
            Vec3d up = state.Position.Normalized;
            state.Position = up * (CelestialBody.Earth.Radius + 99_500);
            state.Velocity = CelestialBody.East(state.Position) * CelestialBody.Earth.CircularSpeed(99_500);
            state.TurnRate = Vec3d.Zero;
            state.Propellant[^1] = 29_000;
        }

        /// <summary>Notes how hard and how far off the wind it's held.</summary>
        private void Feel()
        {
            double glow = Reentry.Of(Rocket, 9.6).Glow;
            if (glow > _results.Brightest) (_results.Brightest, _results.BrightestAt) = (glow, Height);
            if (!Rocket.State.BellyFirst || Height > 60_000) return;
            _results.MostLoad = Math.Max(_results.MostLoad, Rocket.Read().AirAcceleration.Length / Constants.StandardGravity);
            _results.MostOff = Math.Max(_results.MostOff, Vec3d.Angle(Rocket.State.Attitude.Rotate(BuiltFlight.Belly), Rocket.SurfaceVelocity) / Constants.Degree);
        }

        private IEnumerator Timed(Action aim, Action<FrameTimer.Speed> done)
        {
            RealTime(true);
            aim();
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 4)
            {
                aim();
                yield return null;
                timer.Tick();
            }
            done(timer.Read());
            RealTime(false);
        }

        private double Middle => Flight!.View.Rockets[0].Middle(Rocket);

        /// <summary>High on the hull, looking down past the wing, like the real ships' cameras.</summary>
        private void Hull() => Look(new Vec3d(-6.2, 20, -3.4), new Vec3d(-7.4, -17, 2.6), new Vec3d(0, 0.2, -1));

        private void Round()
        {
            double turn = 200 * Constants.Degree + (Built.Time - _from) * 0.35;
            Look(new Vec3d(Math.Sin(turn) * 62, 14, Math.Cos(turn) * 62), Vec3d.Zero);
        }

        /// <summary>Bolts the camera to the ship. Both places are from its middle.</summary>
        private void Look(Vec3d from, Vec3d at, Vec3d? above = null)
        {
            Feel();
            Vec3d back = (from - at).Normalized, up = above ?? Vec3d.UnitY, right = Vec3d.Cross(up, back).Normalized, top = Vec3d.Cross(back, right);
            Quatd first = Quatd.Between(Vec3d.UnitZ, back);
            Vec3d now = first.Rotate(Vec3d.UnitY);
            double angle = Math.Atan2(Vec3d.Dot(Vec3d.Cross(now, top), back), Vec3d.Dot(now, top));
            Flight!.View.Chase.Eyes = (new Vec3d(0, Middle, 0) + from, (Quatd.FromAxisAngle(back, angle) * first).Normalized);
        }

        /// <param name="times">How many times faster than real it goes.</param>
        private IEnumerator Film(string name, float times, Func<bool> on, Action aim)
        {
            string folder = $"{Path.ChangeExtension(SavePath, null)} {name}";
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            aim();
            yield return null;
            // One frame can't be longer than a third of a second, so the fastest films leave frames out.
            int each = Mathf.CeilToInt(times / 9);
            Time.captureDeltaTime = Pace * times / each;
            for (int i = 0; on() && Rocket.State.Phase == FlightPhase.Flying && i < 600; i++)
            {
                for (int k = 1; k < each; k++)
                {
                    aim();
                    yield return null;
                }
                aim();
                yield return new WaitForEndOfFrame();
                Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"{folder}/{i:0000}.jpg", picture.EncodeToJPG(92));
                Destroy(picture);
                yield return null;
            }
            RealTime(false);
        }
    }
}
