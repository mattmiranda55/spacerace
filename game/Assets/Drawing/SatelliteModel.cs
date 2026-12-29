using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// A satellite from art/satellites, in the cargo bay or on its own. It stands on its own zero, and the side toward the bay's door is -Z.
    /// </summary>
    public sealed class SatelliteModel
    {
        /// <summary>One wing: where it starts, how its panels are stacked, and what each needs to be turned by.</summary>
        private readonly struct Wing
        {
            public readonly Transform[] Panels;
            public readonly Vector3 At;
            public readonly Quaternion Turn;

            public Wing(Transform[] panels, Vector3 at, Quaternion turn) { Panels = panels; At = at; Turn = turn; }
        }

        /// <summary>A survey satellite's wings fold up against its sides, and a flat one's under its belly. Lengths of the first panel and the others, and how thick each is folded.</summary>
        private const float SurveyRoot = 0.49f, SurveyPanel = 0.98f, SurveyThick = 0.020f, PlatePanel = 1.24f, PlateThick = 0.0135f;
        private const int SurveyPanels = 5, PlatePanels = 7;

        public readonly Transform Root;
        private readonly SatelliteKind _kind;
        private readonly Wing[] _wings;
        /// <summary>All of a flat one's folded wing in one piece.</summary>
        private readonly GameObject? _pack;
        private float _open = -1;

        /// <param name="copy">Makes a copy of one of the pieces.</param>
        public SatelliteModel(SatelliteKind kind, Func<string, Transform, Transform> copy)
        {
            _kind = kind;
            Root = new GameObject(kind.ToString()).transform;
            copy($"{kind} body", Root);
            if (kind == SatelliteKind.Survey)
                _wings = new[] { Make(SurveyPanels, new Vector3(0.572f, 0.83f, 0), Quaternion.identity), Make(SurveyPanels, new Vector3(-0.572f, 0.83f, 0), Quaternion.Euler(0, 180, 0)) };
            else
            {
                _wings = new[] { Make(PlatePanels, new Vector3(1.33f, -0.010f, 0), Quaternion.identity) };
                _pack = copy("Plate pack", Root).gameObject;
            }
            Unfold(0);

            Wing Make(int count, Vector3 at, Quaternion turn)
            {
                var panels = new Transform[count];
                for (int i = 0; i < count; i++) panels[i] = copy(i == 0 ? $"{kind} root" : $"{kind} panel", Root);
                return new Wing(panels, at, turn);
            }
        }

        /// <param name="open">0 is folded up, and 1 is all the way open.</param>
        public void Unfold(double open)
        {
            float now = Mathf.SmoothStep(0, 1, (float)open);
            if (now == _open) return;
            _open = now;
            if (_pack != null)
            {
                _pack.SetActive(now == 0);
                foreach (Transform panel in _wings[0].Panels) panel.gameObject.SetActive(now > 0);
            }
            bool survey = _kind == SatelliteKind.Survey;
            for (int side = 0; side < _wings.Length; side++)
            {
                Wing wing = _wings[side];
                // The first of them swings the other way when the whole wing swings down as well.
                float shut = 1 - now, swing = (survey ? 0 : -90) * shut * Mathf.Deg2Rad, thick = (survey ? SurveyThick : PlateThick) * shut, along = 0, out_ = 0;
                for (int k = 0; k < wing.Panels.Length; k++)
                {
                    float angle = swing + 90 * shut * Mathf.Deg2Rad * (k % 2 == 1 ? 1 : -1) * (survey ? -1 : 1), length = !survey ? PlatePanel : k == 0 ? SurveyRoot : SurveyPanel;
                    // Survey wings open level, and a flat one's opens downward first.
                    Vector3 at = survey ? new Vector3(along, 0, out_) : new Vector3(along, out_, 0);
                    Quaternion turn = survey ? Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0) * Quaternion.Euler(side == 0 ? -90 : 90, 0, 0) : Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
                    wing.Panels[k].SetLocalPositionAndRotation(wing.At + wing.Turn * at, wing.Turn * turn);
                    along += length * Mathf.Cos(angle) + thick * Mathf.Cos(swing);
                    out_ += length * Mathf.Sin(angle) + thick * Mathf.Sin(swing);
                }
            }
        }
    }
}
