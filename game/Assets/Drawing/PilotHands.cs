using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>What a pilot can press on the panel in front of them.</summary>
    public enum PanelButton { Stage, SmallChutes, MainChutes, HatchLock, Screen }

    /// <summary>The hands of the pilot in a cabin's seat: the right one moves the stick, and the left one reaches out to the panel.</summary>
    public sealed class PilotHands
    {
        /// <summary>
        /// The foot of the stick in the seat's own place, from art/crew-cabin/sitting.py. What moves is above its boot. It leans this far at most, in degrees, and this quickly.
        /// </summary>
        private static readonly Vector3 StickAt = new Vector3(0.314f, 0.277f, 0.236f);
        private const float StickThin = 0.0135f, StickLow = 0.017f, StickHigh = 0.105f, Leans = 13, LeansIn = 14;
        /// <summary>Seconds that a hand takes to get to a button and back, and how long it stays there.</summary>
        private const float Goes = 0.26f, Presses = 0.16f, Returns = 0.55f;
        /// <summary>How far each joint of the thumb bends to lie on top of the stick, in degrees.</summary>
        private const float OnTop = 20, Tighter = 8;
        /// <summary>The hand holds the stick in its fingers, this far back and in from where it lies in the pose, in meters.</summary>
        private const float Back = 0.02f, In = 0.005f;
        /// <summary>On its way the hand comes up off the leg this far, in meters.</summary>
        private const float Lifts = 0.05f;
        /// <summary>The left hand comes at a button from the side and from below, so the pilot sees it.</summary>
        private static readonly Vector3 Slants = new Vector3(0.6f, 0.45f, 0);
        /// <summary>Where the buttons are in the pictures on the panel, from the bottom left, and which picture.</summary>
        private static readonly Dictionary<PanelButton, (string picture, Vector2 at)> Places = new Dictionary<PanelButton, (string, Vector2)>
        {
            [PanelButton.Stage] = ("deck", new Vector2(0.284f, 0.30f)), [PanelButton.SmallChutes] = ("deck", new Vector2(0.284f, 0.70f)), [PanelButton.MainChutes] = ("deck", new Vector2(0.322f, 0.70f)),
            [PanelButton.HatchLock] = ("deck", new Vector2(0.9457f, 0.30f)), [PanelButton.Screen] = ("orbit", new Vector2(0.42f, 0.85f)),
        };

        private readonly ICabin _cabin;
        private readonly Limbs _limbs;
        private readonly Transform _stick;
        private readonly Quaternion _stickStands;
        private readonly Vector3 _stickRight, _stickAhead;
        private readonly Dictionary<PanelButton, Vector3> _buttons = new Dictionary<PanelButton, Vector3>();
        private Vector2 _leans;
        private Vector3? _reaches;
        private float _since;

        public PilotHands(AstronautMover body, ICabin cabin)
        {
            _cabin = cabin;
            _limbs = new Limbs(body);
            Transform room = cabin.Cabin.Find("Cabin");
            Matrix4x4 toRoom = room.worldToLocalMatrix * cabin.Cabin.localToWorldMatrix * Matrix4x4.TRS(cabin.Seat.At, cabin.Seat.Turn, Vector3.one), toSeat = toRoom.inverse;
            _stick = MeshCut.Take(room, "Stick", at =>
            {
                Vector3 from = toSeat.MultiplyPoint3x4(at) - StickAt;
                return from.y > StickLow && from.y < StickHigh && new Vector2(from.x, from.z).magnitude < StickThin;
            }, toRoom.MultiplyPoint3x4(StickAt));
            _stickStands = _stick.localRotation;
            (_stickRight, _stickAhead) = (toRoom.MultiplyVector(Vector3.right).normalized, toRoom.MultiplyVector(Vector3.forward).normalized);
            foreach (var (button, (picture, at)) in Places) _buttons[button] = Find(picture, at);
        }

        /// <summary>Where a spot of a picture is in the cabin. Some pictures are on more than one screen, and this takes the closest to the seat.</summary>
        private Vector3 Find(string picture, Vector2 at)
        {
            Renderer screens = _cabin.Screens;
            Mesh mesh = screens.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            Vector2[] spots = mesh.uv;
            int part = Array.FindIndex(screens.sharedMaterials, paint => paint.name == "Screen " + picture);
            if (part < 0) throw new MissingReferenceException($"There's no {picture} on the panel.");
            int[] corners = mesh.GetTriangles(part);
            Matrix4x4 toCabin = _cabin.Cabin.worldToLocalMatrix * screens.transform.localToWorldMatrix;
            Vector3? best = null;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector2 a = spots[corners[i]], u = spots[corners[i + 1]] - a, v = spots[corners[i + 2]] - a, w = at - a;
                float all = u.x * v.y - u.y * v.x, s = (w.x * v.y - w.y * v.x) / all, t = (u.x * w.y - u.y * w.x) / all;
                if (s < -1e-4f || t < -1e-4f || s + t > 1.0002f) continue;
                Vector3 from = points[corners[i]], there = toCabin.MultiplyPoint3x4(from + (points[corners[i + 1]] - from) * s + (points[corners[i + 2]] - from) * t);
                if (best == null || Vector3.Distance(there, _cabin.Seat.At) < Vector3.Distance(best.Value, _cabin.Seat.At)) best = there;
            }
            return best ?? throw new MissingReferenceException($"There's nothing at {at} of {picture}.");
        }

        /// <summary>Presses something with the left hand, if that's close enough.</summary>
        public void Press(PanelButton button)
        {
            Vector3 spot = _buttons[button];
            if (!Limbs.CanTouch(_limbs.Left, _cabin.Cabin.TransformPoint(spot))) return;
            // From wherever the hand is by now.
            _since = _reaches == null ? 0 : Mathf.Min(_since, Goes);
            _reaches = spot;
        }

        /// <summary>Straightens the stick and brings the hand back, for a pilot who leaves the seat.</summary>
        public void LetGo()
        {
            _reaches = null;
            _leans = Vector2.zero;
            _stick.localRotation = _stickStands;
        }

        /// <summary>Moves the hands of a body that has just sat down in its pose.</summary>
        /// <param name="steers">How far the stick is pushed to the right and ahead, from -1 to 1.</param>
        public void Show(Vector2 steers, float seconds)
        {
            _leans = Vector2.Lerp(_leans, Vector2.ClampMagnitude(steers, 1), 1 - Mathf.Exp(-LeansIn * seconds));
            Quaternion lean = Quaternion.AngleAxis(-Leans * _leans.x, _stickAhead) * Quaternion.AngleAxis(Leans * _leans.y, _stickRight);
            _stick.localRotation = lean * _stickStands;

            // The hand on it goes along as if it were part of it.
            Transform room = _stick.parent;
            Limbs.Side right = _limbs.Right, left = _limbs.Left;
            Quaternion turned = room.rotation * lean * Quaternion.Inverse(room.rotation);
            Vector3 pivot = _stick.position;
            Vector3 wrist = right.Wrist - right.Fingers * Back + right.PalmFaces * In;
            Limbs.Reach(right, pivot + turned * (wrist - pivot), turned * right.WristTurn, right.Elbow - (right.ArmAt + right.Wrist) / 2);
            Limbs.Close(right, Tighter, OnTop);

            if (!(_reaches is Vector3 spot)) return;
            _since += seconds;
            if (_since >= Goes + Presses + Returns)
            {
                _reaches = null;
                return;
            }
            float there = _since < Goes ? _since / Goes : 1 - Mathf.Clamp01((_since - Goes - Presses) / Returns), eased = Mathf.SmoothStep(0, 1, there);
            Transform cabin = _cabin.Cabin;
            Quaternion seat = cabin.rotation * _cabin.Seat.Turn;
            Vector3 up = seat * Vector3.up;
            Limbs.Touch(left, cabin.TransformPoint(spot) + up * (Lifts * Mathf.Sin(Mathf.PI * eased)), -up, seat * Slants, seat * new Vector3(-0.8f, -0.5f, 0), eased);
        }
    }
}
