using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Building
{
    /// <summary>One piece of a rocket from the VAB. The pieces share one set of part models, and each part moves to the piece it's on.</summary>
    public sealed class BuiltModel : FlyingModel
    {
        /// <summary>The parts of a whole rocket, each with its own flame.</summary>
        private sealed class Shared
        {
            public readonly PartModel[] Parts;
            public readonly Flames?[] Flames;
            public readonly Rocket.PlacedPart?[] Engines;

            public Shared(BuiltRocket rocket, PartShelf shelf, Transform root, Paints paints)
            {
                IReadOnlyList<CraftPart> parts = rocket.Parts;
                List<PartEnd> tanks = parts.Where(part => part.Spec.Kind == PartKind.Tank).SelectMany(part => part.Ends).ToList();
                Parts = parts.Select(part => shelf.Make(part.Spec, root)).ToArray();
                Flames = new Flames?[parts.Count];
                Engines = new Rocket.PlacedPart?[parts.Count];
                var lights = new HashSet<int>();
                bool rings = parts.Any(part => part.Spec.HotStaging);
                for (int i = 0; i < parts.Count; i++)
                {
                    CraftPart part = parts[i];
                    Parts[i].Place(part.Pose);
                    if (part.Spec.Kind == PartKind.Tank) Parts[i].Cap(!tanks.Any(other => other.Part != part.Id && other.Meets(part.Ends.Last())));
                    if (part.Spec.Engine == null) continue;
                    Engines[i] = new Rocket.PlacedPart(part.Spec, 0, 0, 1, 0);
                    Flames[i] = new Flames(Parts[i].Root, part.Spec.Engine.Engines, paints, part.Set == 0 || lights.Add(part.Set), rings && i > 0);
                }
            }
        }

        private readonly Shared _shared;
        private double _finsOut;
        /// <summary>How far each wing is drawn folded, a moment behind the flight so its steps don't show.</summary>
        private readonly double[] _folds;
        private const double FoldLag = 0.06;

        private BuiltModel(string name, Shared? shared, Func<Transform, Shared> make, BuiltRocket rocket) : base(name)
        {
            _shared = shared ?? make(Root);
            _folds = new double[_shared.Parts.Length];
            Height = rocket.Height;
            Width = rocket.Parts[0].Spec.Diameter;
        }

        /// <summary>The rocket first, then one for each piece it can let go of.</summary>
        public static FlyingModel[] Of(BuiltRocket rocket, PartShelf shelf, Paints paints)
        {
            var models = new BuiltModel[rocket.Sections.Count];
            for (int i = 0; i < models.Length; i++)
                models[i] = new BuiltModel(i == 0 ? "Rocket" : $"Piece {i}", i == 0 ? null : models[0]._shared, root => new Shared(rocket, shelf, root, paints), rocket);
            return models;
        }

        public override double Middle(Flight.Flight flight) => ((BuiltFlight)flight).Middle;

        /// <summary>The first crew section's cabin, and which part it's in. Null without one.</summary>
        public (CrewDeckModel cabin, int part)? Cabin
        {
            get
            {
                int part = Array.FindIndex(_shared.Parts, one => one.Deck != null);
                return part < 0 ? ((CrewDeckModel, int)?)null : (_shared.Parts[part].Deck!, part);
            }
        }

        public override double Widest(Flight.Flight flight)
        {
            var built = (BuiltFlight)flight;
            double widest = 0;
            for (int i = 0; i < _shared.Parts.Length; i++)
                if (built.Has(i) && built.Built.Parts[i].Spec.Kind != PartKind.Fin) widest = Math.Max(widest, built.Built.Parts[i].Spec.Diameter);
            return widest;
        }

        public override void Settle(Flight.Flight flight)
        {
            _finsOut = flight.State.GridFinsOut ? 1 : 0;
            for (int i = 0; i < _shared.Parts.Length; i++)
            {
                if (!((BuiltFlight)flight).Has(i)) continue;
                _shared.Flames[i]?.PutOut();
                _shared.Parts[i].Engines?.Center();
                _folds[i] = ((BuiltFlight)flight).FoldOf(i);
            }
        }

        public override void Show(Flight.Flight flight, Placement now, double seconds, bool burning)
        {
            var built = (BuiltFlight)flight;
            FlightState state = flight.State;
            _finsOut = Math.Clamp(_finsOut + (state.GridFinsOut ? seconds : -seconds), 0, 1);
            for (int i = 0; i < _shared.Parts.Length; i++)
            {
                if (!built.Has(i)) continue;
                PartModel part = _shared.Parts[i];
                if (part.Root.parent != Root) part.Root.SetParent(Root, false);
                if (part.Shell != null) part.Shell.gameObject.SetActive(state.Shells[i]);
                part.Open(JawsSpec.Openness(now.Time - state.JawsOpenedAt));
                if (part.Spec.Leg?.UnfoldTime > 0 || part.Spec.GridFin != null)
                    part.Swing(part.Spec.Leg == null ? 0 : 1 - Math.Clamp((state.LegsDownAt - now.Time) / part.Spec.Leg.UnfoldTime, 0, 1), _finsOut);
                if (part.Spec.Fin?.Folds > 0)
                {
                    _folds[i] += (built.FoldOf(i) - _folds[i]) * (1 - Math.Exp(-seconds / FoldLag));
                    part.Fold(built.Built.Parts[i].Pose, _folds[i]);
                }
                // The check is only for engines with nothing under them.
                part.Engines?.Swing(built.Built.Parts[i].Pose.Turn.InverseRotate(built.SwingOf(i)), built.IsFree(i) ? ToGo : null, seconds);
                _shared.Flames[i]?.Show(_shared.Engines[i], part.Engines, burning ? Exhaust.Of(built, i, now) : (Exhaust?)null, now.Time, seconds, built.BurnsInRing(i));
            }
        }
    }

    /// <summary>A rocket from the VAB with everything it lets go of. The camera stays with the one the player flies.</summary>
    public sealed class BuiltView : FlightView
    {
        private readonly BuiltClock _clock;

        public BuiltView(BuiltClock clock, FlyingModel[] models, Scenery scenery) : base(scenery, models)
        {
            _clock = clock;
            Crewed = scenery.HeavyPad.Crew.Reaches(clock.Launch.Rocket.Built);
        }

        /// <summary>The heavy pad's walkway goes to its door.</summary>
        protected override bool Crewed { get; }

        public override LaunchPad StartedFrom => _clock.Launch.Pad;
        protected override CatchTower.Pose Arms => _clock.Arms;
        protected override bool BackOnPad => _clock.Launch.Tower.SetDown;

        /// <summary>Fixed legs stand where the posts would be.</summary>
        protected override bool HeldByPad
        {
            get
            {
                BuiltFlight rocket = _clock.Launch.Rocket;
                return rocket.State.Phase == FlightPhase.Grounded && !rocket.State.EngineOn && !rocket.LegsDown;
            }
        }

        protected override int Followed => _clock.Launch.Flown;

        public override Flight.Flight? FlightOf(int rocket)
        {
            BuiltLaunch launch = _clock.Launch;
            return rocket == 0 ? launch.Rocket : rocket <= launch.Pieces.Count ? launch.Pieces[rocket - 1] : null;
        }

        public override Placement NowOf(int rocket) => _clock.Of(rocket);
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }
}
