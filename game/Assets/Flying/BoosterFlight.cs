using System;
using System.Collections;
using System.Threading.Tasks;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Flying
{
    /// <summary>A first stage flown back to the pad by hand, from the moment it's let go.</summary>
    public sealed class BoosterFlight : HandFlight
    {
        public const string Scene = "Booster";

        private const string AssistKeys = "Space  burn while held\nW A S D  steer\nT  hold to go faster, above 25 km\nH  landing assist on or off\n" + SharedKeys;
        private const string HandKeys = "Space / Ctrl  throttle up / down\nW A S D  swing the nose\nE  nine engines or one\nG  legs down\nF  fins out\n" +
            "T  hold to go faster, above 25 km\nH  landing assist on or off\n" + SharedKeys;
        private const double FastPace = 5, FastAbove = 25_000;
        /// <summary>The height to start the landing burn means nothing higher up than this.</summary>
        private const double BurnHeightBelow = 10_000;
        /// <summary>Seconds the landing mark takes to catch up, so it slides instead of jumping once a step.</summary>
        private const double MarkLag = 0.1;

        // A whole launch has to be flown to get here, so it's done once and kept.
        private static Flight.Flight? _start;

        private readonly GroundSite _pad = GroundSite.Homebase;
        private BoosterHandPilot? _pilot;
        private Marks _marks = null!;
        private bool _fast;
        private double _predictedAt, _markMovedAt, _miss;
        private GroundSite _landing, _mark;
        private bool _lands;

        protected override HandControls Pilot => _pilot!;
        public BoosterHandPilot Booster => _pilot!;

        private IEnumerator Start()
        {
            Catalog parts = StockParts.Load();
            if (_start == null)
            {
                Task<Flight.Flight> launch = Task.Run(() => Practice.BoosterReturn(parts));
                while (!launch.IsCompleted) yield return null;
                _start = launch.Result;
            }
            _marks = new Marks();
            Begin(_start.Rocket, 35);
            FaceThePad();
        }

        private void FaceThePad()
        {
            Vec3d position = Flight.State.Position, home = Touchdown.Predict(Flight).MissTo(_pad, Flight);
            View.Chase.Yaw = Math.Atan2(-Vec3d.Dot(home, CelestialBody.East(position)), Vec3d.Dot(home, CelestialBody.North(position)));
            View.Chase.Pitch = 0.6;
        }

        protected override Flight.Flight NewFlight() => new Flight.Flight(_start!.Rocket, _start.Body, _start.State);

        protected override HandControls NewPilot()
        {
            _predictedAt = double.NegativeInfinity;
            return _pilot = new BoosterHandPilot(_pad) { LandingAssist = _pilot == null || _pilot.LandingAssist };
        }

        protected override void Measure(string path) => gameObject.AddComponent<BoosterMeasure>().Begin(this, path);

        protected override double Pace => _fast ? FastPace : 1;

        private bool CanGoFast => Flight.State.Phase == FlightPhase.Flying && !Flight.State.EngineOn && Flight.Altitude > FastAbove;

        protected override void Press(Keyboard keys)
        {
            _fast = keys.tKey.isPressed && CanGoFast && !keys.spaceKey.isPressed;
            if (keys.hKey.wasPressedThisFrame) _pilot!.LandingAssist = !_pilot.LandingAssist;
            if (_pilot!.LandingAssist) return;
            if (keys.eKey.wasPressedThisFrame) Flight.State.LandingEngines = !Flight.State.LandingEngines;
            if (keys.gKey.wasPressedThisFrame) Flight.UnfoldLegs();
            if (keys.fKey.wasPressedThisFrame) Flight.PutGridFinsOut();
        }

        /// <summary>Works out where it would come down, once for every step flown.</summary>
        private void Predict()
        {
            FlightState state = Flight.State;
            bool first = double.IsNegativeInfinity(_predictedAt);
            if (state.Time != _predictedAt)
            {
                Touchdown hit = Touchdown.Predict(Flight);
                _lands = !double.IsInfinity(hit.Seconds);
                if (_lands)
                {
                    _landing = Flight.Body.SiteUnder(hit.Position, hit.Time);
                    _miss = hit.MissTo(_pad, Flight).Length;
                }
                _predictedAt = state.Time;
            }
            double now = View.Clock.Now.Time, part = first ? 1 : 1 - Math.Exp(-(now - _markMovedAt) / MarkLag);
            _markMovedAt = now;
            _mark = new GroundSite(_mark.Latitude + (_landing.Latitude - _mark.Latitude) * part, _mark.Longitude + (_landing.Longitude - _mark.Longitude) * part);
        }

        protected override void DrawInstruments()
        {
            if (_pilot == null)
            {
                Instruments.Message("Flying the launch up to where the booster is let go...");
                return;
            }
            Flight.Flight flight = Flight;
            FlightState state = flight.State;
            double now = View.Clock.Now.Time;
            bool flying = state.Phase == FlightPhase.Flying;
            _marks.Pad(flight.Body.PointAbove(_pad, 0, now), View, Instruments);
            if (flying)
            {
                Predict();
                if (_lands) _marks.Landing(flight.Body.PointAbove(_mark, 0, now), View, Instruments);
            }

            int engines = state.LandingEngines ? flight.Engine!.LandingEngines : flight.Engine!.Engines;
            string legs = flight.LegsDown ? "down" : double.IsInfinity(state.LegsDownAt) ? "folded" : "unfolding";
            string readouts = $"Engines  {(state.EngineOn ? $"{engines} lit at {Instruments.Throttle(flight)}" : $"off, {engines} ready")}\n" +
                $"Legs  {legs}\nLanding assist  {(_pilot.LandingAssist ? "on" : "off")}";
            bool low = flight.Altitude < BurnHeightBelow;
            double burnHeight = low ? BoosterHandPilot.BurnHeight(flight) : 0;
            if (flying)
            {
                readouts += _lands ? $"\nWould miss the pad by  {Instruments.Distance(_miss)}" : "\nWouldn't come down soon";
                if (low && !state.EngineOn)
                    readouts += $"\nStart landing burn at  {(double.IsInfinity(burnHeight) ? "too heavy to stop" : Instruments.Distance(burnHeight))}";
            }
            Instruments.Readouts(flight, readouts + (_fast ? FormattableString.Invariant($"\n{FastPace:F0} times faster") : ""));
            Instruments.Keys(_pilot.LandingAssist ? AssistKeys : HandKeys);
            Instruments.Message(Instruments.Outcome(flight) is string outcome ? outcome + FromPad(flight) : Hint(flight, burnHeight));
        }

        private string FromPad(Flight.Flight flight)
        {
            Vec3d pad = flight.Body.PointAbove(_pad, 0, flight.State.Time);
            return $"\n{Instruments.Distance((pad - flight.State.Position).Without(CelestialBody.Up(pad)).Length)} from the middle of the pad. Press R to try again.";
        }

        private string Hint(Flight.Flight flight, double burnHeight)
        {
            if (!_pilot!.LandingAssist) return "";
            if (!_pilot.ComingDown)
                return _miss > 2_500 ? "Hold Space to burn back until the yellow cross reaches the pad."
                    : flight.State.EngineOn ? "Let go of Space." : "Hold T to go faster.";
            if (flight.State.EngineOn) return "Keep holding Space. Steer onto the pad.";
            if (flight.Altitude > FastAbove) return "Hold T to go faster.";
            if (flight.Altitude > BurnHeightBelow || flight.FootAltitude > burnHeight * 1.3) return "Steer the yellow cross onto the pad. Look down to see them both.";
            return flight.FootAltitude > burnHeight * 1.1 ? "Get ready to hold Space." : "Hold Space now.";
        }
    }
}
