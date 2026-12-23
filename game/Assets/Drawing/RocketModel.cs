using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A rocket in grey boxes at real size. Every part is placed relative to the rocket.</summary>
    public sealed class RocketModel
    {
        /// <summary>One drawn part: a cylinder standing on a point of the rocket, sizes in meters.</summary>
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

        // Each end is cut back 1 cm, so two parts that touch never share a plane.
        private const double Trim = 0.01;
        // The fairing's shell is as wide as the satellite inside it, so it's drawn 2 cm bigger all round.
        private const double ShellRoom = 0.02;
        private const double FootWidth = 0.7, FootHeight = 0.15;
        /// <summary>How far up its part a folding leg is hinged.</summary>
        private const double HingeHeight = 0.3;

        public readonly Transform Root;
        /// <summary>The parts that stay put on the rocket. Folding legs and grid fins move, so they aren't here.</summary>
        public readonly List<Box> Boxes = new List<Box>();
        public readonly double Height;
        private readonly Rocket _rocket;
        /// <summary>One for each stage, so a stage can go when it's let go.</summary>
        private readonly Transform[] _stages;
        private Transform? _shell;
        private readonly List<FoldingLeg> _legs = new List<FoldingLeg>();
        private readonly List<GridFin> _fins = new List<GridFin>();
        private readonly List<Transform> _flames = new List<Transform>();
        private double _finsOut;

        public RocketModel(Rocket rocket, Paints paints)
        {
            _rocket = rocket;
            Root = new GameObject(rocket.Id).transform;
            _stages = rocket.Stages.Select(stage => new GameObject($"Stage {stage.Index + 1}").transform).ToArray();
            foreach (Transform stage in _stages) stage.SetParent(Root, false);
            foreach (Rocket.PlacedPart part in rocket.Parts)
            {
                Transform stage = _stages[part.Stage];
                Material grey = Boxes.Count % 2 == 0 ? paints.Light : paints.Dark;
                for (int i = 0; i < part.Count; i++)
                {
                    double angle = 2 * Math.PI * i / part.Count;
                    var at = new Vec3d(Math.Cos(angle) * part.Offset, part.Bottom, Math.Sin(angle) * part.Offset);
                    if (part.Spec.GridFin != null)
                    {
                        _fins.Add(new GridFin(stage, part.Spec, at, paints.Dark));
                        continue;
                    }
                    if (part.Spec.Leg?.UnfoldTime > 0)
                    {
                        _legs.Add(new FoldingLeg(stage, part.Spec, at + new Vec3d(0, HingeHeight, 0), paints.Dark));
                        continue;
                    }
                    if (part.Spec.Leg == null)
                    {
                        Add(stage, part.Spec.Id, at, part.Spec.Diameter, part.Spec.Length, grey);
                        continue;
                    }
                    // A leg's length stops at the bottom of its part. The foot stands lower, by its reach.
                    Vec3d foot = at - new Vec3d(0, part.Spec.Leg.Reach, 0);
                    Add(stage, part.Spec.Id + " foot", foot, FootWidth, FootHeight, grey);
                    Add(stage, part.Spec.Id, foot + new Vec3d(0, FootHeight, 0), part.Spec.Diameter, part.Spec.Length + part.Spec.Leg.Reach - FootHeight, grey);
                }
                Height = Math.Max(Height, part.Top);
                if (part.Spec.Shell == null) continue;
                _shell = Add(stage, part.Spec.Id + " shell", new Vec3d(0, part.Top, 0), part.Spec.Diameter + 2 * ShellRoom, part.Spec.Shell.Length, paints.Light);
                Height = Math.Max(Height, part.Top + part.Spec.Shell.Length);
            }
            int most = rocket.Stages.Max(stage => stage.Engine?.Engines ?? 0);
            for (int i = 0; i < most; i++) _flames.Add(Shapes.AddFlame(Root, paints.Flame));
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
            Show(state, state.Time, 0);
        }

        /// <summary>Draws legs, grid fins and flames as they are at a moment, some seconds after the last one drawn.</summary>
        public void Show(FlightState state, double time, double seconds)
        {
            for (int i = 0; i < _stages.Length; i++) _stages[i].gameObject.SetActive(i >= state.Stage);
            if (_shell != null) _shell.gameObject.SetActive(state.Fairing);
            foreach (FoldingLeg leg in _legs) leg.Swing(1 - Math.Clamp((state.LegsDownAt - time) / leg.UnfoldTime, 0, 1));
            _finsOut = Math.Clamp(_finsOut + (state.GridFinsOut ? seconds : -seconds), 0, 1);
            foreach (GridFin fin in _fins) fin.Swing(_finsOut);
            ShowFlames(state);
        }

        private void ShowFlames(FlightState state)
        {
            Rocket.PlacedPart? part = _rocket.Parts.SingleOrDefault(p => p.Stage == state.Stage && p.Spec.Engine != null);
            int lit = !state.EngineOn || part == null ? 0 : state.LandingEngines ? part.Spec.Engine!.LandingEngines : part.Spec.Engine!.Engines;
            for (int i = 0; i < _flames.Count; i++)
            {
                _flames[i].gameObject.SetActive(i < lit);
                if (i >= lit) continue;
                EngineSpec engine = part!.Spec.Engine!;
                double throttle = Math.Clamp(state.Throttle, engine.MinThrottle, 1);
                float width = (float)part.Spec.Diameter * (engine.Engines == 1 ? 0.75f : 0.27f);
                // The first is in the middle, with the rest in a ring round it.
                double turn = 2 * Math.PI * i / Math.Max(engine.Engines - 1, 1), away = i == 0 ? 0 : part.Spec.Diameter * 0.33;
                _flames[i].localPosition = ToUnity.Vector(new Vec3d(Math.Cos(turn) * away, part.Bottom, Math.Sin(turn) * away));
                _flames[i].localScale = new Vector3(width, (float)(part.Spec.Diameter * 4 * throttle), width);
            }
        }

        /// <summary>Lies up along the side, and swings out and down until its foot is level with the leg's reach.</summary>
        private sealed class FoldingLeg
        {
            public readonly double UnfoldTime;
            private readonly Transform _strut, _foot;
            private readonly Vector3 _hinge, _out;
            private readonly float _length, _down;

            public FoldingLeg(Transform root, PartSpec spec, Vec3d hinge, Material material)
            {
                UnfoldTime = spec.Leg!.UnfoldTime;
                _hinge = ToUnity.Vector(hinge);
                _out = ToUnity.Vector(new Vec3d(hinge.X, 0, hinge.Z).Normalized);
                _length = (float)spec.Length;
                _down = (float)(Math.Acos((HingeHeight + spec.Leg.Reach - FootHeight / 2) / spec.Length) / Constants.Degree);
                _strut = Shapes.Add(PrimitiveType.Cylinder, spec.Id, root, _hinge, new Vector3((float)spec.Diameter, _length, (float)spec.Diameter), material);
                _foot = Shapes.Add(PrimitiveType.Cylinder, spec.Id + " foot", root, _hinge, new Vector3((float)FootWidth, (float)FootHeight, (float)FootWidth), material);
            }

            public void Swing(double part)
            {
                float fromDown = Mathf.Lerp(180, _down, (float)part) * Mathf.Deg2Rad;
                Vector3 along = _out * Mathf.Sin(fromDown) - Vector3.up * Mathf.Cos(fromDown);
                _strut.SetLocalPositionAndRotation(_hinge + along * (_length / 2), Quaternion.FromToRotation(Vector3.up, along));
                Vector3 sole = Vector3.Slerp(_out, Vector3.up, (float)part);
                _foot.SetLocalPositionAndRotation(_hinge + along * _length, Quaternion.FromToRotation(Vector3.up, sole));
            }
        }

        /// <summary>A lattice that lies flat against the side and swings out square to it.</summary>
        private sealed class GridFin
        {
            private const int Bars = 4;
            private const float BarWidth = 0.05f, BarDepth = 0.12f;
            private readonly Transform _panel;
            private readonly Vector3 _out;

            public GridFin(Transform root, PartSpec spec, Vec3d at, Material material)
            {
                _panel = new GameObject(spec.Id).transform;
                _panel.SetParent(root, false);
                _out = ToUnity.Vector(new Vec3d(at.X, 0, at.Z).Normalized);
                // The hinge is half the part's width out, so the lattice starts that much lower to touch the side.
                float length = (float)spec.Length, width = (float)(spec.GridFin!.Area / spec.Length), gap = (float)spec.Diameter / 2;
                _panel.localPosition = ToUnity.Vector(at) + Vector3.up * gap;
                for (int i = 0; i < Bars; i++)
                {
                    float part = i / (Bars - 1f);
                    Shapes.Add(PrimitiveType.Cube, "bar", _panel, new Vector3((part - 0.5f) * width, (length - gap) / 2, 0), new Vector3(BarWidth, length + gap, BarDepth), material);
                    Shapes.Add(PrimitiveType.Cube, "bar", _panel, new Vector3(0, part * length, 0), new Vector3(width, BarWidth, BarDepth * 0.9f), material);
                }
            }

            public void Swing(double part)
            {
                float turn = (float)part * Mathf.PI / 2;
                Vector3 along = Vector3.up * Mathf.Cos(turn) + _out * Mathf.Sin(turn);
                Vector3 face = _out * Mathf.Cos(turn) - Vector3.up * Mathf.Sin(turn);
                _panel.localRotation = Quaternion.LookRotation(face, along);
            }
        }

        private Transform Add(Transform parent, string name, Vec3d bottom, double diameter, double length, Material material)
        {
            bottom += new Vec3d(0, Trim, 0);
            length -= 2 * Trim;
            Vector3 middle = ToUnity.Vector(bottom + new Vec3d(0, length / 2, 0));
            Transform box = Shapes.Add(PrimitiveType.Cylinder, name, parent, middle,
                new Vector3((float)diameter, (float)length, (float)diameter), material);
            Boxes.Add(new Box(box, bottom, diameter, length));
            return box;
        }
    }
}
