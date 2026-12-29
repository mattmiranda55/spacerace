using System;
using System.Collections;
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
    /// Films tiles coming off the large ship, drops the whole large rocket with full tanks, and loses the ship in four ways: straight into the ground, falling over after a slow landing, into the catch tower, and
    /// burning up without its shield to the wind. Each starts from the pad, and is then put where it goes wrong. Times frames in the fire and quits.
    /// </summary>
    public sealed class CrashMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed InTheFire = new FrameTimer.Speed(), Giant = new FrameTimer.Speed();
            public string Hard = "", Over = "", Tower = "", Burned = "";
            public int TilesLost;
            /// <summary>How wide the craters are, in meters.</summary>
            public double HardCrater, GiantCrater;
            public double ToppledFor, BurnedAt;
            public bool LostFocus, Passed;
        }

        private readonly Results _results = new Results();
        private FlightState State => Rocket.State;
        private string Last => Rocket.Broke ?? Rocket.Events[Rocket.Events.Count - 1].Kind.ToString();
        private static readonly GroundSite Sand = new GroundSite(GroundSite.LandingPad.Latitude + 150 / CelestialBody.Earth.Radius, GroundSite.LandingPad.Longitude, 0);

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;

            if (Wanted("hard"))
            {
                yield return Launch();
                // Burnt from the way down, with fuel for a landing.
                State.Heated = 45e6;
                State.HeatedFrom = new Vec3d(0, 0.18, 0.98) * 45e6;
                Put(Sand, 260, new Vec3d(6, -75, 0), 0.12);
                yield return Lost("film a hard", 8, 105, 0.08, 40);
                _results.Hard = Last;
                _results.HardCrater = Wide;
                yield return Again();
            }

            if (Wanted("giant"))
            {
                yield return Launch(true);
                Put(Sand, 230, new Vec3d(8, -60, 0), 0.05);
                RealTime(true);
                var timer = new FrameTimer();
                // Through the blast and the moment the crater is made.
                for (float after = 0; after < 3 && timer.Seconds < 30; after += State.Exploded ? Time.unscaledDeltaTime : 0)
                {
                    ChaseCamera chase = Flight!.View.Chase;
                    (chase.Distance, chase.Pitch, chase.Yaw) = (330, 0.2, 40 * Constants.Degree);
                    yield return null;
                    timer.Tick();
                }
                _results.Giant = timer.Read();
                RealTime(false);
                _results.GiantCrater = Wide;
                yield return Lost("film f giant", 5, 330, 0.2, 40);
                // On to where the smoke is gone.
                Time.captureDeltaTime = 1 / 30f;
                for (float t = 0; t < 85; t += Time.deltaTime) yield return null;
                double done = Clock + 0.4;
                yield return Film("film g giant after", 1, () => Clock < done, () =>
                {
                    Clock += Time.deltaTime;
                    ChaseCamera chase = Flight!.View.Chase;
                    (chase.Distance, chase.Pitch, chase.Yaw) = (120, 0.35, 40 * Constants.Degree);
                });
                yield return Again();
            }

            if (Wanted("over"))
            {
                yield return Launch();
                State.Heated = 45e6;
                State.HeatedFrom = new Vec3d(0, 0.18, 0.98) * 45e6;
                Put(Sand, 14, new Vec3d(5, -4, 0), 0.03);
                double touched = Built.Time;
                yield return Lost("film b over", 9, 95, 0.08, 20);
                _results.ToppledFor = Rocket.Events[Rocket.Events.Count - 1].Time - touched;
                _results.Over = Last;
                yield return Again();
            }

            if (Wanted("tower"))
            {
                yield return Launch();
                Put(LaunchPad.Raised.Site, 88, new Vec3d(0, 6, -42), 0, 90);
                yield return Lost("film c tower", 12, 190, 0.1, -92);
                yield return Timed();
                _results.Tower = Last;
                yield return Again();
            }

            if (Wanted("burned"))
            {
                yield return Launch();
                Put(Sand, 50_000, new Vec3d(2_250, -60, 0), 0, -90);
                State.BurntThrough = 0.92;
                yield return Lost("film d burned", 7, 85, 0.25, 50);
                _results.Burned = Last;
                _results.BurnedAt = Rocket.Altitude;
            }

            if (Wanted("tiles"))
            {
                if (Wanted("burned")) yield return Again();
                yield return Launch();
                // Belly to the wind, with some spots worn nearly through.
                Put(Sand, 50_000, new Vec3d(2_250, -60, 0), 0, 90);
                for (int i = 0; i < 6; i++) State.Worn[i] = 0.99 + 0.0015 * i;
                double done = Clock + 7;
                yield return Film("film e tiles", 1, () => Clock < done, () =>
                {
                    Clock += Time.deltaTime;
                    ChaseCamera chase = Flight!.View.Chase;
                    (chase.Distance, chase.Pitch, chase.Yaw) = (75, -0.1, 130 * Constants.Degree);
                });
                _results.TilesLost = State.Worn.Count(worn => worn >= 1);
            }

            _results.LostFocus = LostFocus;
            _results.Passed = (!Wanted("hard") || _results.Hard == "Exploded" && _results.HardCrater > 5) && (!Wanted("giant") || _results.GiantCrater > 2 * _results.HardCrater) && (!Wanted("over") || _results.Over == "Exploded" && _results.ToppledFor > 2)
                && (!Wanted("tower") || _results.Tower == "Hit the tower") && (!Wanted("burned") || _results.Burned == "Burned up") && (!Wanted("tiles") || _results.TilesLost > 0);
            _results.Save(SavePath);
            Debug.Log($"Losing the ship {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        /// <summary>All of them, or the ones named after -lose, with commas.</summary>
        private static bool Wanted(string way) => !(RunInfo.PathAfter("-lose") is string some) || some.Split(',').Contains(way);

        private double Wide => State.Crater is Crater crater ? 2 * crater.HalfWide : 0;

        /// <param name="whole">With the booster still on it, and everything full.</param>
        private IEnumerator Launch(bool whole = false)
        {
            RealTime(false);
            yield return ClickWithMouse("Practice");
            yield return ClickWithMouse("Whole launch");
            yield return ClickWithMouse(CareerGame.Parts.Design(RocketPlan.Heavy).Name);
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
            yield return Press(Key.X);
            while (Flight!.Countdown.Running) yield return null;
            yield return FlyTo(12);
            if (whole)
            {
                Rocket.CutOff();
                yield break;
            }
            State.Propellant[0] = Rocket.Built.FullTank(0) * 0.3;
            yield return Press(Key.X);
            while (Built.Pieces.Count == 0) yield return null;
            yield return FlyTo(Built.Time + 6);
            Rocket.CutOff();
            State.Propellant[^1] = 25_000;
        }

        private IEnumerator Again()
        {
            yield return Press(Key.B);
            yield return Until("the title", () => !LoadingScreen.Covering && Flight == null);
            yield return Frames(30);
        }

        /// <param name="lean">Radians its nose is off straight up, to the east.</param>
        /// <param name="turn">Degrees about its length.</param>
        private void Put(GroundSite over, double altitude, Vec3d speed, double lean, double turn = 0)
        {
            State.Position = CelestialBody.Earth.PointAbove(over, altitude, State.Time);
            Quatd level = CelestialBody.Upright(State.Position);
            State.Velocity = CelestialBody.Earth.GroundVelocity(State.Position) + level.Rotate(speed);
            State.Attitude = (level * Quatd.FromAxisAngle(Vec3d.UnitZ, -lean) * Quatd.FromAxisAngle(Vec3d.UnitY, turn * Constants.Degree)).Normalized;
            State.TurnRate = Vec3d.Zero;
        }

        /// <summary>Films it until some seconds after the blast.</summary>
        private IEnumerator Lost(string name, double after, double distance, double pitch, double turn)
        {
            double until = double.PositiveInfinity, latest = Clock + 60;
            yield return Film(name, 1, () =>
            {
                if (State.Exploded && double.IsInfinity(until)) until = Clock + after;
                return Clock < until && Clock < latest;
            }, () =>
            {
                Clock += Time.deltaTime;
                ChaseCamera chase = Flight!.View.Chase;
                (chase.Distance, chase.Pitch, chase.Yaw) = (distance, pitch, turn * Constants.Degree);
            });
        }

        private double Clock { get; set; }

        private IEnumerator Timed()
        {
            RealTime(true);
            yield return Frames(3);
            var timer = new FrameTimer();
            while (timer.Seconds < 3)
            {
                yield return null;
                timer.Tick();
            }
            _results.InTheFire = timer.Read();
            RealTime(false);
        }
    }
}
