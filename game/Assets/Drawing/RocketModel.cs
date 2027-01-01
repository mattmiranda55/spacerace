using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A rocket at real size, one model for each part. Every part is placed relative to the rocket.</summary>
    public sealed class RocketModel : FlyingModel
    {
        private readonly Rocket _rocket;
        private readonly Paints _paints;
        /// <summary>One for each stage, so a stage can go when it's let go.</summary>
        private readonly Transform[] _stages;
        private Transform? _shell;
        private Jaws? _jaws;
        private readonly List<FoldingLeg> _legs = new List<FoldingLeg>();
        private readonly List<GridFin> _fins = new List<GridFin>();
        private readonly Flames _flames;
        /// <summary>The engine of each stage. A satellite has none.</summary>
        private readonly Rocket.PlacedPart?[] _engines;
        /// <summary>The bells of each stage's engine that can swing.</summary>
        private readonly Engines?[] _bells;
        private double _finsOut;
        private readonly Parachutes? _parachutes;
        /// <summary>Where the crew sits, if there is one.</summary>
        public CapsuleModel? Capsule { get; private set; }
        private readonly JetFlames? _jets;

        public RocketModel(Rocket rocket, Paints paints) : base(rocket.Id)
        {
            _rocket = rocket;
            Width = rocket.Parts[0].Spec.Diameter;
            _paints = paints;
            _stages = rocket.Stages.Select(stage => new GameObject($"Stage {stage.Index + 1}").transform).ToArray();
            foreach (Transform stage in _stages) stage.SetParent(Root, false);
            _bells = new Engines?[_stages.Length];
            foreach (Rocket.PlacedPart part in rocket.Parts)
            {
                Transform stage = _stages[part.Stage];
                PartSpec spec = part.Spec;
                for (int i = 0; i < part.Count; i++)
                {
                    double angle = 2 * Math.PI * i / part.Count;
                    var at = new Vec3d(Math.Cos(angle) * part.Offset, part.Bottom, Math.Sin(angle) * part.Offset);
                    if (spec.GridFin != null) _fins.Add(new GridFin(Copy(spec.Id, stage), ToUnity.Vector(at), Outward(at)));
                    else if (spec.Leg?.UnfoldTime > 0) _legs.Add(new FoldingLeg(spec, name => Copy(name, stage), ToUnity.Vector(at), Outward(at)));
                    // The model of a fixed leg starts at its foot, lower than its part by the leg's reach.
                    else if (spec.Leg != null) Add(stage, spec.Id, at - new Vec3d(0, spec.Leg.Reach, 0), spec.Diameter, spec.Length + spec.Leg.Reach);
                    else
                    {
                        Transform model = Add(stage, spec.Kind == PartKind.Tank && !UnderATank(part) ? spec.Id + " top" : spec.Id, at, spec.Diameter, spec.Length);
                        if (Engines.Hang(spec, Copy, model) is Engines bells) _bells[part.Stage] = bells;
                    }
                }
                Height = Math.Max(Height, part.Top);
                if (spec.Shell == null) continue;
                Transform shell = Add(stage, spec.Id + " shell", new Vec3d(0, part.Top, 0), spec.Shell.Jaws?.Diameter ?? spec.Diameter, spec.Shell.Length);
                if (spec.Shell.Jaws != null) _jaws = new Jaws(spec, name => Copy(name, shell));
                else _shell = shell;
                Height = Math.Max(Height, part.Top + spec.Shell.Length);
            }
            int most = Math.Max(rocket.Stages.Max(stage => stage.Engine?.Engines ?? 0), 1);
            _engines = rocket.Stages.Select(stage => rocket.Parts.SingleOrDefault(part => part.Stage == stage.Index && part.Spec.Engine != null)).ToArray();
            _flames = new Flames(Root, most, paints);
            if (Capsule != null && rocket.Jets != null) _jets = JetFlames.OfCapsule(Capsule.Cabin, paints);
            if (Capsule != null && rocket.Parts.FirstOrDefault(part => part.Spec.Parachutes != null) is { } has) _parachutes = new Parachutes(Root, Capsule, has.Spec.Parachutes!, has.Bottom, paints);
        }

        public override double Middle(Flight.Flight flight)
        {
            FlightState state = flight.State;
            double top = state.Fairing || _rocket.HasJaws(state.Stage) ? Height : _rocket.Parts.Max(part => part.Top);
            return (_rocket.Stages[state.Stage].Bottom + top) / 2;
        }

        public override double Widest(Flight.Flight flight)
        {
            double widest = 0;
            foreach (Rocket.PlacedPart part in _rocket.Parts)
                if (part.Stage >= flight.State.Stage && part.Offset == 0) widest = Math.Max(widest, part.Spec.Diameter);
            return widest;
        }

        public override void Settle(Flight.Flight flight)
        {
            _finsOut = flight.State.GridFinsOut ? 1 : 0;
            _flames.PutOut();
            _parachutes?.Hide();
            _jets?.PutOut();
            foreach (Engines? bells in _bells) bells?.Center();
        }

        public override void Show(Flight.Flight flight, Placement now, double seconds, bool burning)
        {
            FlightState state = flight.State;
            double time = now.Time;
            for (int i = 0; i < _stages.Length; i++) _stages[i].gameObject.SetActive(i >= state.Stage);
            if (_shell != null) _shell.gameObject.SetActive(state.Fairing);
            _jaws?.Swing(JawsSpec.Openness(time - state.JawsOpenedAt));
            foreach (FoldingLeg leg in _legs) leg.Swing(1 - Math.Clamp((state.LegsDownAt - time) / leg.UnfoldTime, 0, 1));
            _finsOut = Math.Clamp(_finsOut + (state.GridFinsOut ? seconds : -seconds), 0, 1);
            foreach (GridFin fin in _fins) fin.Swing(_finsOut);
            _parachutes?.Show(flight, now, seconds);
            _bells[state.Stage]?.Swing(flight.SwingOf(0), ToGo, seconds);
            _jets?.Show(Root, flight, time, seconds, burning);
            _flames.Show(_engines[state.Stage], _bells[state.Stage], burning ? Exhaust.Of(flight, now) : (Exhaust?)null, time, seconds);
        }

        private bool UnderATank(Rocket.PlacedPart part) => _rocket.Parts.Any(other =>
            other.Spec.Kind == PartKind.Tank && other.Stage == part.Stage && Math.Abs(other.Bottom - part.Top) < 0.001);

        private static Vector3 Outward(Vec3d at) => ToUnity.Vector(new Vec3d(at.X, 0, at.Z).Normalized);

        private Transform Copy(string name, Transform parent)
        {
            Transform? model = _paints.Part(name);
            if (model == null) throw new MissingReferenceException($"There's no model for {name}. Add it to art/outer-banks/parts.py.");
            Transform copy = UnityEngine.Object.Instantiate(model, parent);
            copy.name = name;
            CapsuleModel.Cut(copy);
            return copy;
        }

        private Transform Add(Transform parent, string name, Vec3d bottom, double diameter, double length)
        {
            Transform model = Copy(name, parent);
            // On the side, the model's front faces away from the rocket.
            bool onSide = bottom.X * bottom.X + bottom.Z * bottom.Z > 0;
            model.SetLocalPositionAndRotation(ToUnity.Vector(bottom), onSide ? Quaternion.LookRotation(Outward(bottom), Vector3.up) : Quaternion.identity);
            if (name == CapsuleModel.Part) Capsule = new CapsuleModel(model, _paints);
            Boxes.Add(new Box(model, bottom, diameter, length));
            return model;
        }
    }
}
