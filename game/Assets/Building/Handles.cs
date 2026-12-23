using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Building
{
    /// <summary>Three arrows that slide a part, or three rings that turn it, along the part's own directions.</summary>
    public sealed class Handles
    {
        private const float ArrowLength = 1.3f, Near = 14, Steps = 48;
        private static readonly Color[] Colors = { new Color(0.5f, 0.02f, 0.01f), new Color(0.03f, 0.35f, 0.02f), new Color(0.01f, 0.09f, 0.6f) };
        private static readonly Vec3d[] Axes = { Vec3d.UnitX, Vec3d.UnitY, Fit.Front };

        private readonly Camera _lens;
        private readonly Transform _root;
        private readonly Transform[] _arrows, _rings;
        private readonly Material[] _paints;
        private CraftPart? _part;
        private bool _turns;
        private float _size;

        private int _axis = -1;
        private Pose _from;
        private double _start;

        public bool Dragging => _axis >= 0;

        public Handles(Camera lens, Paints paints)
        {
            _lens = lens;
            _root = new GameObject("Handles").transform;
            Material plain = WorkshopRoom.Materials(paints)["Cream paint"];
            _paints = Colors.Select(color => new Material(plain) { name = "Handle" }).ToArray();
            _arrows = _paints.Select((paint, i) => Arrow(paint, i)).ToArray();
            _rings = _paints.Select((paint, i) => Ring(paint, i)).ToArray();
            Show(null, false);
        }

        private Transform Arrow(Material paint, int axis)
        {
            Transform arrow = Pointing(axis);
            Shapes.Add(PrimitiveType.Cylinder, "Shaft", arrow, new Vector3(0, ArrowLength / 2, 0), new Vector3(0.05f, ArrowLength, 0.05f), paint);
            Shapes.Add(PrimitiveType.Sphere, "Tip", arrow, new Vector3(0, ArrowLength, 0), new Vector3(0.2f, 0.3f, 0.2f), paint);
            return arrow;
        }

        private Transform Ring(Material paint, int axis)
        {
            Transform ring = Pointing(axis);
            for (int i = 0; i < Steps; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 360 * i / Steps, 0);
                Transform bit = Shapes.Add(PrimitiveType.Cylinder, "Bit", ring, turn * Vector3.forward, new Vector3(0.05f, 2 * Mathf.PI / Steps * 1.05f, 0.05f), paint);
                bit.localRotation = turn * Quaternion.Euler(0, 0, 90);
            }
            return ring;
        }

        private Transform Pointing(int axis)
        {
            var thing = new GameObject("Handle").transform;
            thing.SetParent(_root, false);
            thing.localRotation = Quaternion.FromToRotation(Vector3.up, ToUnity.Vector(Axes[axis]));
            return thing;
        }

        public void Show(CraftPart? part, bool turns)
        {
            _part = part;
            _turns = turns;
            _root.gameObject.SetActive(part != null);
            if (part == null) return;
            Vector3 middle = ToUnity.Vector(part.Middle);
            // Big enough to stick out of the part, and never small on screen.
            float across = part.OnSide ? 0.3f : (float)part.Spec.Diameter / 2;
            _size = Mathf.Max(across + 0.6f, Vector3.Distance(_lens.transform.position, middle) * 0.11f);
            _root.SetPositionAndRotation(middle, ToUnity.Rotation(part.Pose.Turn));
            _root.localScale = Vector3.one * _size;
            foreach (Transform arrow in _arrows) arrow.gameObject.SetActive(!turns);
            foreach (Transform ring in _rings) ring.gameObject.SetActive(turns);
        }

        /// <summary>Lights the handle under the mouse. -1 when there's none.</summary>
        public int Hover(Vector2 mouse)
        {
            int lit = Dragging ? _axis : _part == null ? -1 : Under(mouse);
            for (int i = 0; i < _paints.Length; i++)
            {
                _paints[i].SetColor("_ColorA", Color.black);
                _paints[i].SetColor("_ColorB", Color.black);
                _paints[i].SetColor("_Glow", i == lit ? new Color(1, 0.55f, 0.02f) : Colors[i]);
            }
            return lit;
        }

        private int Under(Vector2 mouse)
        {
            int best = -1;
            float nearest = Near * Screen.height / 1080f;
            for (int axis = 0; axis < Axes.Length; axis++)
            {
                List<Vector2> line = Line(axis).Select(point => (Vector2)_lens.WorldToScreenPoint(point)).ToList();
                for (int i = 1; i < line.Count; i++)
                {
                    Vector2 along = line[i] - line[i - 1];
                    float part = Mathf.Clamp01(Vector2.Dot(mouse - line[i - 1], along) / Mathf.Max(along.sqrMagnitude, 1e-4f)), away = (line[i - 1] + along * part - mouse).magnitude;
                    if (away >= nearest) continue;
                    nearest = away;
                    best = axis;
                }
            }
            return best;
        }

        private IEnumerable<Vector3> Line(int axis)
        {
            if (!_turns) return new[] { 0.3f, 1 }.Select(part => _arrows[axis].TransformPoint(Vector3.up * ArrowLength * part));
            return Enumerable.Range(0, (int)Steps + 1).Select(i => _rings[axis].TransformPoint(Quaternion.Euler(0, 360 * i / Steps, 0) * Vector3.forward));
        }

        /// <summary>Where on the screen a handle can be taken hold of.</summary>
        public Vector2 Grip(int axis) => _lens.WorldToScreenPoint(Line(axis).Skip(_turns ? 6 : 1).First());

        public void Take(int axis, Vector2 mouse)
        {
            _axis = axis;
            _from = _part!.Pose;
            _start = Reading(mouse);
        }

        public void LetGo() => _axis = -1;

        /// <summary>Where the part goes when the mouse has pulled the handle this far.</summary>
        public Pose Pulled(Vector2 mouse, bool snap)
        {
            double by = Reading(mouse) - _start;
            var middle = new Vec3d(0, _part!.Spec.Length / 2, 0);
            if (_turns)
            {
                if (snap) by = Math.Round(by / Fit.SnapAngle) * Fit.SnapAngle;
                Quatd turn = (_from.Turn * Quatd.FromAxisAngle(Axes[_axis], by)).Normalized;
                return new Pose(_from.Point(middle) - turn.Rotate(middle), turn);
            }
            if (snap) by = Math.Round(by / 0.1) * 0.1;
            return new Pose(_from.Point(Axes[_axis] * by), _from.Turn);
        }

        /// <summary>How far along its line, or round its ring, the mouse is.</summary>
        private double Reading(Vector2 mouse)
        {
            Ray ray = _lens.ScreenPointToRay(mouse);
            Vec3d eye = ToUnity.Back(ray.origin), way = ToUnity.Back(ray.direction), axis = _from.Turn.Rotate(Axes[_axis]);
            Vec3d middle = _from.Point(new Vec3d(0, _part!.Spec.Length / 2, 0)), to = eye - middle;
            if (_turns)
            {
                double facing = Vec3d.Dot(way, axis);
                if (Math.Abs(facing) < 0.05) facing = facing < 0 ? -0.05 : 0.05;
                Vec3d out1 = (to - way * (Vec3d.Dot(to, axis) / facing)).Without(axis);
                Vec3d zero = _from.Turn.Rotate(Axes[(_axis + 1) % Axes.Length]);
                return Math.Atan2(Vec3d.Dot(Vec3d.Cross(zero, out1), axis), Vec3d.Dot(zero, out1));
            }
            double along = Vec3d.Dot(axis, way), flat = Math.Max(1 - along * along, 0.01);
            return (Vec3d.Dot(to, axis) - along * Vec3d.Dot(to, way)) / flat;
        }
    }
}
