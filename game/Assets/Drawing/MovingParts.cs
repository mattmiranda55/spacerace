using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Lies up along the side, and swings out and down until its foot is level with the leg's reach.</summary>
    public sealed class FoldingLeg
    {
        public readonly double UnfoldTime;
        private const double FootHeight = 0.15;

        private readonly Transform _strut, _foot;
        private readonly Vector3 _hinge, _out;
        private readonly float _length, _down;

        public FoldingLeg(Transform strut, Transform foot, PartSpec spec, Vector3 hinge, Vector3 outward)
        {
            _strut = strut;
            _foot = foot;
            UnfoldTime = spec.Leg!.UnfoldTime;
            _hinge = hinge;
            _out = outward;
            _length = (float)spec.Length;
            _down = (float)(Math.Acos((RocketModel.HingeHeight + spec.Leg.Reach - FootHeight / 2) / spec.Length) / Constants.Degree);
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
