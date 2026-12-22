using System;
using System.Collections;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Lands the booster by pressing keys the way a player would: once quickly to save pictures, then its first
    /// seconds and its last 6 km again in real time to time the frames. Quits when it's done.
    /// </summary>
    public sealed class BoosterMeasure : MeasureRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed TurningBack = new FrameTimer.Speed(), Landing = new FrameTimer.Speed();
            public string WholeFlight = "", LastPart = "";
            public double WholeFlightFromPad, LastPartFromPad;
            public bool WentFaster, HandKeysWork, LostFocus, Passed;
        }

        private const double DecideEvery = 0.25, TimedTurnBack = 12, TimedFrom = 6_000, OnThePad = 7;

        private BoosterFlight _booster = null!;
        private double _decideAt;
        private bool _burning;

        private Flight.Flight Flight => _booster.Flight;

        public void Begin(BoosterFlight booster, string path)
        {
            _booster = booster;
            base.Begin(booster, path);
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            var results = new Results();

            Time.captureDeltaTime = 1 / 30f;
            yield return Press(Key.R);
            FlightState? low = null;
            double started = Flight.State.Time, highest = 0;
            var pictures = new Queue<(string name, Func<bool> now)>(new (string, Func<bool>)[]
            {
                ("1 let go", () => Flight.State.Time > started + 2),
                ("2 burning back", () => Flight.State.EngineOn && Flight.State.Time > started + 9),
                ("3 highest", () => Flight.Altitude < highest),
                ("4 falling", () => Flight.Altitude < 20_000),
                ("5 low", () => Flight.Altitude < 3_000),
                ("6 legs unfolding", () => Flight.State.Time > Flight.State.LegsDownAt - 1),
                ("7 landing burn", () => Flight.FootAltitude < 150),
            });
            Restart();
            while (Flight.State.Phase == FlightPhase.Flying)
            {
                Play();
                highest = Math.Max(highest, Flight.Altitude);
                double before = Flight.State.Time;
                if (low == null && Flight.Altitude < TimedFrom && _booster.Booster.ComingDown) low = Flight.State.Copy();
                if (pictures.Count > 0 && pictures.Peek().now()) yield return Picture(pictures.Dequeue().name);
                yield return null;
                results.WentFaster |= Flight.State.Time - before > 0.15;
            }
            Hold();
            yield return null;
            yield return Picture("8 landed");
            results.WholeFlight = LastEvent();
            results.WholeFlightFromPad = FromPad();
            bool whole = Landed();

            _booster.StartOver();
            foreach (Key key in new[] { Key.H, Key.F, Key.E, Key.G }) yield return Press(key);
            Hold(Key.Space, Key.D);
            for (int i = 0; i < 90; i++) yield return null;
            FlightState byHand = Flight.State;
            results.HandKeysWork = !_booster.Booster.LandingAssist && byHand.GridFinsOut && byHand.LandingEngines && byHand.EngineOn && Flight.LegsDown;
            yield return Picture("9 assist off");
            yield return Press(Key.H);

            Time.captureDeltaTime = 0;
            if (low == null) throw new InvalidOperationException($"The booster never came down to {TimedFrom} m.");

            _booster.StartOver();
            Restart();
            // Lets the time spent saving the last picture go by first.
            yield return null;
            yield return null;
            var timer = new FrameTimer();
            double end = Flight.State.Time + TimedTurnBack;
            while (Flight.State.Time < end) { Play(); yield return null; timer.Tick(); }
            results.TurningBack = timer.Read();

            _booster.FlyFrom(low);
            Restart();
            timer = new FrameTimer();
            while (Flight.State.Phase == FlightPhase.Flying) { Play(); yield return null; timer.Tick(); }
            results.Landing = timer.Read();
            Hold();
            results.LastPart = LastEvent();
            results.LastPartFromPad = FromPad();

            results.LostFocus = LostFocus;
            results.Passed = whole && Landed() && results.WentFaster && results.HandKeysWork;
            results.Save(SavePath);
            Debug.Log($"Booster flight {(results.Passed ? "landed" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        private void Restart()
        {
            _decideAt = 0;
            _burning = false;
        }

        /// <summary>Four times a second, looks at the readouts and picks which keys to hold.</summary>
        private void Play()
        {
            Flight.Flight f = Flight;
            if (f.State.Time < _decideAt) return;
            _decideAt = f.State.Time + DecideEvery;
            Vec3d position = f.State.Position, up = CelestialBody.Up(position), want = _booster.Booster.Miss(f);
            double close = 40;
            if (!_booster.Booster.ComingDown) _burning = want.Length > 2_000;
            else
            {
                if (!f.State.EngineOn) _burning = f.Altitude < 10_000 && f.FootAltitude < BoosterHandPilot.BurnHeight(f) * 1.1;
                if (_burning)
                {
                    want = ToPad() - f.SurfaceVelocity.Without(up) * 2;
                    close = 4;
                }
            }
            var keys = new List<Key>();
            if (_burning) keys.Add(Key.Space);
            else keys.Add(Key.T);
            if (_booster.Booster.ComingDown && f.Altitude < 25_000)
            {
                Quatd view = CelestialBody.Upright(position) * Quatd.FromAxisAngle(Vec3d.UnitY, _booster.View.Chase.Yaw);
                Vec3d seen = view.InverseRotate(want);
                if (Math.Abs(seen.X) > close) keys.Add(seen.X > 0 ? Key.D : Key.A);
                if (Math.Abs(seen.Z) > close) keys.Add(seen.Z > 0 ? Key.S : Key.W);
            }
            Hold(keys.ToArray());
        }

        private Vec3d ToPad() => (Flight.Body.PointAbove(GroundSite.Homebase, 0, Flight.State.Time) - Flight.State.Position)
            .Without(CelestialBody.Up(Flight.State.Position));

        private double FromPad() => ToPad().Length;

        private bool Landed() => Flight.State.Phase == FlightPhase.Grounded && FromPad() < OnThePad;
    }
}
