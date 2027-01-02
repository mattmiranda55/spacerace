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
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>A run that builds something in the VAB and flies it.</summary>
    public abstract class VabRun : ScreenMeasure
    {
        protected VabFlight? Flight { get; private set; }
        protected Workshop Shop { get; private set; } = null!;

        protected BuiltLaunch Built => Flight!.Built;
        protected BuiltFlight Rocket => Built.Rocket;

        public override void Take(HandFlight flight)
        {
            base.Take(flight);
            Flight = flight as VabFlight;
        }

        protected IEnumerator AtVab()
        {
            yield return Until("the VAB", () => FindAnyObjectByType<Workshop>() != null && !LoadingScreen.Covering);
            Shop = FindAnyObjectByType<Workshop>();
            yield return Frames(30);
        }

        /// <summary>The medium launcher with station parts on a stand in place of its satellites.</summary>
        protected static Craft StationLauncher(params string[] parts)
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

        protected IEnumerator ToThePad()
        {
            Flight = null;
            yield return ClickWithMouse("Launch");
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
        }

        protected IEnumerator FlyTo(double time)
        {
            while (Built.Time < time) yield return null;
        }

        /// <summary>A picture from somewhere round the rocket. It looks at a height above the rocket's engines, in meters, and the turn is in degrees.</summary>
        protected IEnumerator From(string name, double distance, double pitch, double height, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            // The flight moves the camera's middle back every frame, so it's set for as long as the picture takes.
            void Aim()
            {
                chase.Distance = distance;
                chase.Pitch = pitch;
                chase.Yaw = turn * Constants.Degree;
                chase.Focus = height;
            }
            for (int i = 0; i < 2; i++) { Aim(); yield return null; }
            Aim();
            yield return Picture(name);
        }

        private const float Pace = 1 / 30f;

        /// <summary>Films to show people have twice the pictures.</summary>
        protected static bool ToShow => Array.IndexOf(Environment.GetCommandLineArgs(), "-film") >= 0;

        /// <summary>Looks from round the rocket until the next picture.</summary>
        protected void Aim(double distance, double pitch, double height, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            chase.Stand = null;
            (chase.Distance, chase.Pitch, chase.Focus, chase.Yaw) = (distance, pitch, height, turn * Constants.Degree);
        }

        /// <summary>Looks from a place on the ground by a pad, so many meters away and above it. The height is what it looks at on the rocket.</summary>
        protected void AimFromGround(GroundSite pad, double away, double turn, double above, double height)
        {
            ChaseCamera chase = Flight!.View.Chase;
            chase.Focus = height;
            chase.Stand = time =>
            {
                Vec3d middle = CelestialBody.Earth.PointAbove(pad, above, time);
                return middle + (CelestialBody.Upright(middle) * Quatd.FromAxisAngle(Vec3d.UnitY, turn * Constants.Degree)).Rotate(new Vec3d(0, 0, away));
            };
        }

        /// <param name="times">How many times faster than real it goes.</param>
        protected IEnumerator Film(string name, float times, Func<bool> on, Action aim)
        {
            string folder = $"{Path.ChangeExtension(SavePath, null)} {name}";
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            aim();
            yield return null;
            // One frame can't be longer than a third of a second, so the fastest films leave frames out.
            int each = Mathf.CeilToInt(times / 9), finer = ToShow ? 2 : 1;
            Time.captureDeltaTime = Pace * times / each / finer;
            for (int i = 0; on() && i < 1500 * finer; i++)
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

        /// <summary>Round the planet at 100 km from over the pad, with what's left after a climb.</summary>
        /// <param name="left">Propellant in its top tank, in kg.</param>
        protected void Orbit(double left = 29_000)
        {
            FlightState state = Rocket.State;
            Vec3d up = state.Position.Normalized;
            state.Position = up * (CelestialBody.Earth.Radius + 99_500);
            state.Velocity = CelestialBody.East(state.Position) * CelestialBody.Earth.CircularSpeed(99_500);
            state.TurnRate = Vec3d.Zero;
            state.Propellant[Enumerable.Range(0, state.Propellant.Length).Last(i => Rocket.Built.FullTank(i) > 0)] = left;
        }

        /// <summary>Flies a rocket from the pad until its booster is off, and puts the ship in orbit.</summary>
        protected IEnumerator ToOrbit(string design)
        {
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(design).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
            yield return UpFromThePad();
        }

        /// <summary>The same for the rocket that's on the pad now.</summary>
        protected IEnumerator UpFromThePad(double left = 29_000)
        {
            yield return Press(Key.X);
            while (Flight!.Countdown.Running) yield return null;
            yield return FlyTo(12);
            Rocket.State.Propellant[0] = Rocket.Built.FullTank(0) * 0.3;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return FlyTo(Built.Time + 6);
            yield return Press(Key.LeftCtrl);
            Rocket.CutOff();
            Orbit(left);
        }

        /// <summary>Counts frames for three seconds at the pace of the screen.</summary>
        protected IEnumerator TimeFrames(Action<FrameTimer.Speed> done)
        {
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 3)
            {
                yield return null;
                timer.Tick();
            }
            done(timer.Read());
            RealTime(false);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
