using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Lies up along the side, and swings out and down until its foot is level with the leg's reach.</summary>
    public sealed class FoldingLeg
    {
        public readonly double UnfoldTime;

        private readonly Transform _leg, _foot;
        private readonly Transform? _strut;
        private readonly HingeSpec _spec;
        private readonly Vector3 _hinge, _strutFrom, _out;
        private readonly float _length, _down;

        /// <param name="copy">Makes a copy of a model from its name.</param>
        /// <param name="bottom">The bottom of the part's axis.</param>
        public FoldingLeg(PartSpec spec, Func<string, Transform> copy, Vector3 bottom, Vector3 outward)
        {
            _spec = spec.Leg!.Hinge!;
            _leg = copy(spec.Id);
            _foot = copy(spec.Id + " foot");
            UnfoldTime = spec.Leg.UnfoldTime;
            _hinge = bottom + Vector3.up * (float)_spec.Up - outward * (float)_spec.In;
            _out = outward;
            _length = (float)spec.Length;
            // The foot isn't quite on the line through the hinge, so it's measured from the line through both.
            double across = Math.Sqrt(spec.Length * spec.Length + _spec.FootOut * _spec.FootOut), drop = _spec.Up + spec.Leg.Reach - _spec.FootHeight / 2;
            _down = (float)((Math.Acos(drop / across) + Math.Atan2(_spec.FootOut, spec.Length)) / Constants.Degree);
            if (_spec.StrutUp == 0) return;
            _strut = copy(spec.Id + " strut");
            _strutFrom = bottom + Vector3.up * (float)_spec.StrutUp - outward * (float)(spec.Diameter / 2);
        }

        public void Swing(double part)
        {
            float fromDown = Mathf.Lerp(180, _down, (float)part) * Mathf.Deg2Rad;
            Vector3 along = _out * Mathf.Sin(fromDown) - Vector3.up * Mathf.Cos(fromDown);
            Vector3 face = -_out * Mathf.Cos(fromDown) - Vector3.up * Mathf.Sin(fromDown);
            _leg.SetLocalPositionAndRotation(_hinge, Quaternion.LookRotation(face, along));
            Vector3 sole = Vector3.Slerp(_out, Vector3.up, (float)part);
            _foot.SetLocalPositionAndRotation(_hinge + along * _length + face * (float)_spec.FootOut, Quaternion.FromToRotation(Vector3.up, sole));
            if (_strut == null) return;
            Vector3 reach = _hinge + along * (float)_spec.StrutAlong + face * (float)_spec.In * 0.5f - _strutFrom;
            _strut.SetLocalPositionAndRotation(_strutFrom, Quaternion.FromToRotation(Vector3.up, reach));
            _strut.localScale = new Vector3(1, reach.magnitude, 1);
        }
    }

    /// <summary>The two halves of a nose that opens and stays on.</summary>
    public sealed class Jaws
    {
        private const float Widest = 34, HingeOut = 0.06f;
        private readonly Transform[] _halves;

        public Jaws(PartSpec spec, Func<string, Transform> copy)
        {
            JawsSpec jaws = spec.Shell!.Jaws!;
            _halves = new[] { copy(spec.Id + " jaw"), copy(spec.Id + " jaw") };
            for (int i = 0; i < 2; i++) _halves[i].localPosition = new Vector3((i * 2 - 1) * ((float)jaws.Diameter / 2 + HingeOut), (float)jaws.Hinge, 0);
            Swing(0);
        }

        /// <param name="open">0 is shut, 1 is wide open.</param>
        public void Swing(double open)
        {
            for (int i = 0; i < 2; i++) _halves[i].localRotation = Quaternion.Euler(0, 180 * i, 0) * Quaternion.Euler(0, 0, Widest * Mathf.SmoothStep(0, 1, (float)open));
        }
    }

    /// <summary>Brake panels that lie in the side of a part and open like petals.</summary>
    public sealed class Petals
    {
        private readonly (Transform panel, Vector3 way)[] _panels;
        private readonly float _opens;

        public Petals(PartSpec spec, Func<string, Transform> copy)
        {
            PetalSpec petals = spec.GridFin!.Petals!;
            _opens = (float)petals.Opens;
            _panels = new (Transform, Vector3)[petals.Count];
            for (int i = 0; i < petals.Count; i++)
            {
                double turn = petals.Turn * Constants.Degree + 2 * Math.PI * i / petals.Count;
                Vector3 way = ToUnity.Vector(new Vec3d(Math.Cos(turn), 0, Math.Sin(turn)));
                _panels[i] = (copy(spec.Id + " petal"), way);
                _panels[i].panel.localPosition = way * (float)(spec.WidthAt(petals.Hinge) / 2) + Vector3.up * (float)petals.Hinge;
            }
            Swing(0);
        }

        public void Swing(double part)
        {
            foreach (var (panel, way) in _panels)
                panel.localRotation = Quaternion.AngleAxis(_opens * Mathf.SmoothStep(0, 1, (float)part), Vector3.Cross(Vector3.up, way)) * Quaternion.LookRotation(way, Vector3.up);
        }
    }

    /// <summary>A lattice that lies flat against the side and swings out square to it.</summary>
    public sealed class GridFin
    {
        private readonly Transform _panel;
        private readonly Vector3 _out;

        public GridFin(Transform panel, Vector3 at, Vector3 outward)
        {
            _panel = panel;
            _panel.localPosition = at;
            _out = outward;
        }

        public void Swing(double part)
        {
            float turn = (float)part * Mathf.PI / 2;
            Vector3 along = Vector3.up * Mathf.Cos(turn) + _out * Mathf.Sin(turn);
            Vector3 face = _out * Mathf.Cos(turn) - Vector3.up * Mathf.Sin(turn);
            _panel.localRotation = Quaternion.LookRotation(face, along);
        }
    }
}
