using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A rocket at real size, one model for each part. Every part is placed relative to the rocket.</summary>
    public sealed class RocketModel
    {
        /// <summary>The space one drawn part stands in: a cylinder on a point of the rocket, sizes in meters.</summary>
        public readonly struct Box
        {
            public readonly Transform Transform;
            public readonly Vec3d Bottom;
            public readonly double Diameter, Length;

            public Box(Transform transform, Vec3d bottom, double diameter, double length)
            {
                Transform = transform; Bottom = bottom; Diameter = diameter; Length = length;
            }
        }

        private const double FootHeight = 0.15;
        /// <summary>How far up its part a folding leg is hinged.</summary>
        private const double HingeHeight = 0.3;

        public readonly Transform Root;
        /// <summary>The parts that stay put on the rocket. Folding legs and grid fins move, so they aren't here.</summary>
        public readonly List<Box> Boxes = new List<Box>();
        public readonly double Height;
        private readonly Rocket _rocket;
        private readonly Transform _shelf;
        /// <summary>One for each stage, so a stage can go when it's let go.</summary>
        private readonly Transform[] _stages;
        private Transform? _shell;
        private readonly List<FoldingLeg> _legs = new List<FoldingLeg>();
        private readonly List<GridFin> _fins = new List<GridFin>();
        private readonly Flames _flames;
        /// <summary>The engine of each stage. A satellite has none.</summary>
        private readonly Rocket.PlacedPart?[] _engines;
        private double _finsOut;

        public RocketModel(Rocket rocket, Paints paints)
        {
            _rocket = rocket;
            _shelf = paints.Parts.transform;
            Root = new GameObject(rocket.Id).transform;
            _stages = rocket.Stages.Select(stage => new GameObject($"Stage {stage.Index + 1}").transform).ToArray();
            foreach (Transform stage in _stages) stage.SetParent(Root, false);
            foreach (Rocket.PlacedPart part in rocket.Parts)
            {
                Transform stage = _stages[part.Stage];
                PartSpec spec = part.Spec;
                for (int i = 0; i < part.Count; i++)
                {
                    double angle = 2 * Math.PI * i / part.Count;
                    var at = new Vec3d(Math.Cos(angle) * part.Offset, part.Bottom, Math.Sin(angle) * part.Offset);
                    if (spec.GridFin != null) _fins.Add(new GridFin(Copy(spec.Id, stage), at));
                    else if (spec.Leg?.UnfoldTime > 0) _legs.Add(new FoldingLeg(Copy(spec.Id, stage), Copy(spec.Id + " foot", stage), spec, at + new Vec3d(0, HingeHeight, 0)));
                    // The model of a fixed leg starts at its foot, lower than its part by the leg's reach.
                    else if (spec.Leg != null) Add(stage, spec.Id, at - new Vec3d(0, spec.Leg.Reach, 0), spec.Diameter, spec.Length + spec.Leg.Reach);
                    else Add(stage, spec.Kind == PartKind.Tank && !UnderATank(part) ? spec.Id + " top" : spec.Id, at, spec.Diameter, spec.Length);
                }
                Height = Math.Max(Height, part.Top);
                if (spec.Shell == null) continue;
                _shell = Add(stage, spec.Id + " shell", new Vec3d(0, part.Top, 0), spec.Diameter, spec.Shell.Length);
                Height = Math.Max(Height, part.Top + spec.Shell.Length);
            }
            int most = rocket.Stages.Max(stage => stage.Engine?.Engines ?? 0);
            _engines = rocket.Stages.Select(stage => rocket.Parts.SingleOrDefault(part => part.Stage == stage.Index && part.Spec.Engine != null)).ToArray();
            _flames = new Flames(Root, most, paints);
        }

        /// <summary>Halfway up what's left of the rocket.</summary>
        public double Middle(FlightState state)
        {
            double top = state.Fairing ? Height : _rocket.Parts.Max(part => part.Top);
            return (_rocket.Stages[state.Stage].Bottom + top) / 2;
        }

        /// <summary>Puts moving parts where they'd be by now, without swinging there.</summary>
        public void Settle(FlightState state)
        {
            _finsOut = state.GridFinsOut ? 1 : 0;
            _flames.PutOut();
        }

        /// <summary>Draws legs, grid fins and flames as they are at a moment, some seconds after the last one drawn.</summary>
        /// <param name="exhaust">Null to leave the flames out.</param>
        public void Show(FlightState state, double time, double seconds, Exhaust? exhaust)
        {
            for (int i = 0; i < _stages.Length; i++) _stages[i].gameObject.SetActive(i >= state.Stage);
            if (_shell != null) _shell.gameObject.SetActive(state.Fairing);
            foreach (FoldingLeg leg in _legs) leg.Swing(1 - Math.Clamp((state.LegsDownAt - time) / leg.UnfoldTime, 0, 1));
            _finsOut = Math.Clamp(_finsOut + (state.GridFinsOut ? seconds : -seconds), 0, 1);
            foreach (GridFin fin in _fins) fin.Swing(_finsOut);
            _flames.Show(_engines[state.Stage], exhaust, time, seconds);
        }

        /// <summary>Lies up along the side, and swings out and down until its foot is level with the leg's reach.</summary>
        private sealed class FoldingLeg
        {
            public readonly double UnfoldTime;
            private readonly Transform _strut, _foot;
            private readonly Vector3 _hinge, _out;
            private readonly float _length, _down;

            public FoldingLeg(Transform strut, Transform foot, PartSpec spec, Vec3d hinge)
            {
                _strut = strut;
                _foot = foot;
                UnfoldTime = spec.Leg!.UnfoldTime;
                _hinge = ToUnity.Vector(hinge);
                _out = Outward(hinge);
                _length = (float)spec.Length;
                _down = (float)(Math.Acos((HingeHeight + spec.Leg.Reach - FootHeight / 2) / spec.Length) / Constants.Degree);
            }

            public void Swing(double part)
            {
                float fromDown = Mathf.Lerp(180, _down, (float)part) * Mathf.Deg2Rad;
                Vector3 along = _out * Mathf.Sin(fromDown) - Vector3.up * Mathf.Cos(fromDown);
                Vector3 face = -_out * Mathf.Cos(fromDown) - Vector3.up * Mathf.Sin(fromDown);
                _strut.SetLocalPositionAndRotation(_hinge, Quaternion.LookRotation(face, along));
                Vector3 sole = Vector3.Slerp(_out, Vector3.up, (float)part);
                _foot.SetLocalPositionAndRotation(_hinge + along * _length, Quaternion.FromToRotation(Vector3.up, sole));
            }
        }

        /// <summary>A lattice that lies flat against the side and swings out square to it.</summary>
        private sealed class GridFin
        {
            private readonly Transform _panel;
            private readonly Vector3 _out;

            public GridFin(Transform panel, Vec3d at)
            {
                _panel = panel;
                _panel.localPosition = ToUnity.Vector(at);
                _out = Outward(at);
            }

            public void Swing(double part)
            {
                float turn = (float)part * Mathf.PI / 2;
                Vector3 along = Vector3.up * Mathf.Cos(turn) + _out * Mathf.Sin(turn);
                Vector3 face = _out * Mathf.Cos(turn) - Vector3.up * Mathf.Sin(turn);
                _panel.localRotation = Quaternion.LookRotation(face, along);
            }
        }

        private bool UnderATank(Rocket.PlacedPart part) => _rocket.Parts.Any(other =>
            other.Spec.Kind == PartKind.Tank && other.Stage == part.Stage && Math.Abs(other.Bottom - part.Top) < 0.001);

        private static Vector3 Outward(Vec3d at) => ToUnity.Vector(new Vec3d(at.X, 0, at.Z).Normalized);

        private Transform Copy(string name, Transform parent)
        {
            Transform model = _shelf.Find(name);
            if (model == null) throw new MissingReferenceException($"There's no model for {name}. Add it to art/outer-banks/parts.py.");
            Transform copy = UnityEngine.Object.Instantiate(model, parent);
            copy.name = name;
            return copy;
        }

        private Transform Add(Transform parent, string name, Vec3d bottom, double diameter, double length)
        {
            Transform model = Copy(name, parent);
            // On the side, the model's front faces away from the rocket.
            bool onSide = bottom.X * bottom.X + bottom.Z * bottom.Z > 0;
            model.SetLocalPositionAndRotation(ToUnity.Vector(bottom), onSide ? Quaternion.LookRotation(Outward(bottom), Vector3.up) : Quaternion.identity);
            Boxes.Add(new Box(model, bottom, diameter, length));
            return model;
        }
    }
}
