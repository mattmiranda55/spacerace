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
    /// Films the air glowing round the large ship on its way back from orbit. It skips the climb: once the booster is off, the ship is put
    /// where it would come back into the air, and it's held belly first, because nothing flies it down yet. Everything else is a normal flight.
    /// Every film is a folder of pictures, 30 for each second. Times frames at the hottest point and quits.
    /// </summary>
    public sealed class ReentryMeasure : VabRun
    {
        private const float Pace = 1 / 30f;
        /// <summary>Where the way back starts, in meters, m/s, and how steeply down.</summary>
        private const double High = 69_500, Fast = 2_235, Down = 0.032;

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed OnTheHull = new FrameTimer.Speed(), Outside = new FrameTimer.Speed(), FirstGlow = new FrameTimer.Speed();
            public double Brightest, BrightestAt, Coldest;
            public bool LostFocus, Passed;
        }

        private double _from;
        private readonly Results _results = new Results();
        private double Glow => Reentry.Of(Rocket, 9.6).Glow;
        private double Height => CelestialBody.Earth.Altitude(Rocket.State.Position);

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
            Flight!.ShowOverlay(false);
            Hold(Key.X);
            yield return null;
            Hold();
            while (Flight.Countdown.Running) yield return null;
            yield return FlyTo(12);
            Rocket.State.Propellant[0] = Rocket.Built.FullTank(0) * 0.3;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return FlyTo(Built.Time + 6);
            Rocket.CutOff();

            // The first glow is where a frame could take too long, so it's timed as it comes on.
            Put(High, Fast);
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 4)
            {
                Hull();
                yield return null;
                timer.Tick();
            }
            _results.FirstGlow = timer.Read();

            Put(High, Fast);
            yield return Film("1 whole way from the hull", 27, () => Height > 27_000, Hull);
            Put(High, Fast);
            yield return Film("2 whole way from the side", 27, () => Height > 27_000, () => Look(new Vec3d(-66, 17, 14), new Vec3d(0, 0, 0)));
            Put(38_000, 2_080);
            yield return Film("3 hottest from the hull", 1, After(4), Hull);
            Put(38_000, 2_080);
            _from = Built.Time;
            yield return Film("4 hottest round the ship", 1, After(6), Round);

            Put(38_000, 2_080);
            yield return Timed(Hull, timed => _results.OnTheHull = timed);
            yield return Timed(() => Look(new Vec3d(-34, 26, 40), new Vec3d(0, 0, 0)), timed => _results.Outside = timed);
            _results.LostFocus = LostFocus;
            _results.Passed = _results.Brightest > 0.6 && _results.Coldest < 0.1;
            _results.Save(SavePath);
            Debug.Log($"Coming back {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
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

        private Func<bool> After(double seconds)
        {
            double from = Built.Time;
            return () => Built.Time < from + seconds;
        }

        private void Put(double height, double speed)
        {
            FlightState state = Rocket.State;
            Vec3d up = state.Position.Normalized, along = (CelestialBody.East(state.Position) - up * Down).Normalized;
            state.Position = up * (CelestialBody.Earth.Radius + height);
            state.Velocity = along * speed + CelestialBody.Earth.GroundVelocity(state.Position);
            Steady();
        }

        /// <summary>Holds the ship belly first with its nose up.</summary>
        private void Steady()
        {
            FlightState state = Rocket.State;
            Vec3d along = Rocket.SurfaceVelocity.Normalized, up = state.Position.Normalized, out_ = (up - along * Vec3d.Dot(up, along)).Normalized;
            // 70 degrees between the nose and the wind.
            Vec3d nose = (out_ * Math.Sin(70 * Constants.Degree) + along * Math.Cos(70 * Constants.Degree)).Normalized;
            Quatd turn = Quatd.Between(Vec3d.UnitY, nose);
            Vec3d belly = (along - nose * Vec3d.Dot(along, nose)).Normalized, now = turn.Rotate(Vec3d.UnitZ);
            double angle = Math.Atan2(Vec3d.Dot(Vec3d.Cross(now, belly), nose), Vec3d.Dot(now, belly));
            state.Attitude = (Quatd.FromAxisAngle(nose, angle) * turn).Normalized;
            state.TurnRate = Vec3d.Zero;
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
            Steady();
            double glow = Glow;
            if (glow > _results.Brightest) (_results.Brightest, _results.BrightestAt) = (glow, Height);
            if (Height > 66_000) _results.Coldest = glow;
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
