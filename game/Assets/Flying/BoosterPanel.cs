using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;

namespace SpaceRace.Flying
{
    /// <summary>What's on screen for a booster coming home: the pad, where it would land, readouts and hints.</summary>
    public sealed class BoosterPanel
    {
        /// <summary>Above this height it's a long wait with nothing to do, in meters.</summary>
        public const double LongFallAbove = 25_000;
        /// <summary>The height to start the landing burn means nothing higher up than this.</summary>
        private const double BurnHeightBelow = 10_000;
        /// <summary>Seconds the landing mark takes to catch up, so it slides instead of jumping once a step.</summary>
        private const double MarkLag = 0.1;

        private GroundSite _pad;
        private readonly Marks _marks = new Marks();
        private double _predictedAt = double.NegativeInfinity, _seenAt, _markMovedAt, _miss, _burnHeight;
        private GroundSite _landing, _mark;
        private bool _lands, _waited;

        public BoosterPanel(GroundSite pad) { _pad = pad; }

        /// <summary>For when it's a different flight, or hasn't been on screen for a while.</summary>
        public void Restart() => _predictedAt = double.NegativeInfinity;

        /// <summary>The same for one that comes down somewhere else.</summary>
        public void Restart(GroundSite pad)
        {
            _pad = pad;
            Restart();
        }

        /// <summary>Works out where it would come down after it has moved. It's slow, so it stays off the frame that flew the step if it can.</summary>
        private void Predict(Flight.Flight flight, double now)
        {
            bool first = double.IsNegativeInfinity(_predictedAt), justMoved = flight.State.Time != _seenAt;
            _seenAt = flight.State.Time;
            if (flight.State.Time != _predictedAt && !first && justMoved && !_waited) _waited = true;
            else if (flight.State.Time != _predictedAt)
            {
                _waited = false;
                Touchdown hit = Touchdown.Predict(flight);
                _lands = !double.IsInfinity(hit.Seconds);
                if (_lands)
                {
                    _landing = flight.Body.SiteUnder(hit.Position, hit.Time);
                    _miss = hit.MissTo(_pad, flight).Length;
                }
                _predictedAt = flight.State.Time;
            }
            double part = first ? 1 : 1 - Math.Exp(-(now - _markMovedAt) / MarkLag);
            _markMovedAt = now;
            _mark = new GroundSite(_mark.Latitude + (_landing.Latitude - _mark.Latitude) * part, _mark.Longitude + (_landing.Longitude - _mark.Longitude) * part);
        }

        /// <summary>Only where it should come down.</summary>
        public void DrawPad(FlightView view, GroundSite pad) => _marks.Pad(view.Flight.Body.PointAbove(pad, 0, view.Now.Time), view);

        public void DrawMarks(FlightView view)
        {
            Flight.Flight flight = view.Flight;
            double now = view.Now.Time;
            DrawPad(view, _pad);
            if (flight.State.Phase != FlightPhase.Flying) return;
            Predict(flight, now);
            if (_lands) _marks.Landing(flight.Body.PointAbove(_mark, _pad.Height, now), view);
        }

        /// <summary>Puts it on its side of the overlay. The mark on the dial is the height to start the landing burn.</summary>
        /// <param name="pilot">The player's, if they're with it. Then <see cref="DrawMarks"/> knows where it would land.</param>
        public void Write(Flight.Flight flight, CraftPanel panel, string tag, BoosterHandPilot? pilot)
        {
            bool flown = pilot != null, flying = flight.State.Phase == FlightPhase.Flying;
            _burnHeight = flown && flying && flight.Altitude < BurnHeightBelow ? pilot!.BurnHeight(flight) : 0;
            panel.Show(flight, "BOOSTER", tag, flown);
            panel.Mark(flight, _burnHeight > 0 && !flight.State.EngineOn ? OnDial(flight, _burnHeight) : (double?)null);
            panel.HeightFoot(null, null, flown && flying && _lands ? _miss : flying ? (double?)null : FromPad(flight));
            var (left, full) = flight is BuiltFlight built ? built.Supply : (flight.State.Propellant[0], flight.Rocket.Stages[0].Propellant);
            panel.Fuel(left / full, null);
        }

        /// <summary>The dial counts from the ground, but a tower's arms are higher up.</summary>
        public static double OnDial(Flight.Flight flight, double height) => height + flight.FootAltitude - flight.HeightLeft;

        /// <summary>How it landed or crashed and how far from the pad, or null if it hasn't yet.</summary>
        public string? Outcome(Flight.Flight flight) => Outcome(flight, _pad);

        public static string? Outcome(Flight.Flight flight, GroundSite pad)
        {
            string? outcome = Instruments.Outcome(flight);
            if (outcome != null && (flight.State.Caught || flight.Broke != null)) return outcome;
            string away = $"{Instruments.Distance(From(pad, flight))} from the middle of the pad.";
            return outcome == null ? null : flight.State.Phase == FlightPhase.Crashed ? $"{outcome} {away}" : $"{outcome.TrimEnd('.')}, {away}";
        }

        public double FromPad(Flight.Flight flight) => From(_pad, flight);

        private static double From(GroundSite spot, Flight.Flight flight)
        {
            Vec3d pad = flight.Body.PointAbove(spot, 0, flight.State.Time);
            return (pad - flight.State.Position).Without(CelestialBody.Up(pad)).Length;
        }

        /// <summary>What to do next. Call it after <see cref="Write"/>.</summary>
        public string Hint(Flight.Flight flight, BoosterHandPilot pilot)
        {
            if (!pilot.LandingAssist || !Settings.Hints.On) return "";
            string burn = Controls.Name(Act.Up), faster = Controls.Name(Act.Faster);
            if (!pilot.ComingDown)
                return _miss > 2_500 ? $"Hold {burn} to burn back until the yellow cross reaches the pad."
                    : flight.State.EngineOn ? $"Let go of {burn}." : $"Hold {faster} to go faster.";
            if (flight.State.EngineOn) return $"Keep holding {burn}. Steer {(flight is BuiltFlight { ForTower: true } ? "between the arms" : "onto the pad")}.";
            if (double.IsInfinity(_burnHeight)) return "Too heavy to stop.";
            if (flight.Altitude > LongFallAbove) return $"Hold {faster} to go faster.";
            if (flight.Altitude > BurnHeightBelow || flight.HeightLeft > _burnHeight * 1.3) return "Steer the yellow cross onto the pad. Look down to see them both.";
            return flight.HeightLeft > _burnHeight * 1.1 ? $"Get ready to hold {burn}." : $"Hold {burn} now.";
        }
    }
}
