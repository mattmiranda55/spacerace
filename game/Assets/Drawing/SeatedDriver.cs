using System;
using System.Linq;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Sits an astronaut down behind the kei truck's wheel, with both hands on it and the feet at the pedals.</summary>
    public sealed class SeatedDriver
    {
        /// <summary>The base of the neck on the truck. The eyes start from here.</summary>
        public static readonly Vector3 Neck = new Vector3(0.345f, 1.333f, -0.42f);
        private static readonly Vector3 Hips = new Vector3(0.345f, 0.84f, -0.2f);
        /// <summary>Where the ankles are.</summary>
        private static readonly Vector3 LeftFoot = new Vector3(0.245f, 0.53f, 0.4f), RightFoot = new Vector3(0.45f, 0.53f, 0.42f);
        private const float LeansBack = 19, SitsUp = 9;
        /// <summary>Where the hands hold the steering wheel, in degrees to each side of its top. They let it slide past this.</summary>
        private const float Holds = 72, FollowsTo = 55;
        /// <summary>From the middle of the grip back to the wrist, and how far the palm is outside the rim.</summary>
        private const float ToWrist = 0.088f, PalmOut = 0.026f;
        private const float Curls = 44, ThumbCurls = 14;
        private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Little" }, Parts = { "Proximal", "Intermediate", "Distal" };

        private sealed class Side
        {
            public Transform Thigh = null!, Shin = null!, Foot = null!, UpperArm = null!, LowerArm = null!, Hand = null!;
            public Transform[] Curling = { }, Thumb = { };
            /// <summary>Which way the fingers and the palm point, seen from the hand's bone.</summary>
            public Quaternion Palm;
            public float Way;
        }

        private readonly AstronautMover _body;
        private readonly Transform _root, _hips, _spine, _neck;
        private readonly Side[] _sides;

        public SeatedDriver(AstronautMover body)
        {
            _body = body;
            _root = body.Model.Root;
            Transform[] all = _root.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.Single(bone => bone.name == name);
            (_hips, _spine, _neck) = (Bone("Hips"), Bone("Spine"), Bone("Neck"));
            body.StandStill();
            _sides = new[] { ("Left", -1f), ("Right", 1f) }.Select(side =>
            {
                string s = side.Item1;
                Transform hand = Bone(s + "Hand");
                // At ease the fingers hang down and the palms face the body.
                Quaternion hangs = _root.rotation * Quaternion.LookRotation(new Vector3(-side.Item2 * -0.06f, -1, 0.16f), new Vector3(-side.Item2, 0, 0.12f));
                return new Side
                {
                    Way = side.Item2, Thigh = Bone(s + "UpperLeg"), Shin = Bone(s + "LowerLeg"), Foot = Bone(s + "Foot"), UpperArm = Bone(s + "UpperArm"), LowerArm = Bone(s + "LowerArm"), Hand = hand,
                    Curling = Fingers.SelectMany(finger => Parts.Select(part => Bone(s + finger + part))).ToArray(), Thumb = Parts.Select(part => Bone(s + "Thumb" + part)).ToArray(),
                    Palm = Quaternion.Inverse(hand.rotation) * hangs,
                };
            }).ToArray();
        }

        /// <param name="steered">How far the steering wheel is turned to the right, in degrees.</param>
        /// <param name="gas">How far the right foot is down, from 0 to 1.</param>
        public void Sit(Transform truck, float steered, float gas)
        {
            _body.StandStill();
            _root.rotation = truck.rotation;
            _hips.rotation = Quaternion.AngleAxis(-LeansBack, truck.right) * _hips.rotation;
            _spine.rotation = Quaternion.AngleAxis(SitsUp, truck.right) * _spine.rotation;
            _neck.rotation = Quaternion.AngleAxis(LeansBack - SitsUp, truck.right) * _neck.rotation;
            _root.position += truck.TransformPoint(Hips) - _hips.position;

            foreach (Side side in _sides)
            {
                Vector3 ankle = side.Way < 0 ? LeftFoot : RightFoot + new Vector3(0, -0.012f, 0.03f) * gas;
                Quaternion foot = truck.rotation * Quaternion.Euler(side.Way < 0 ? -28 : -30 + 14 * gas, side.Way * 6, 0) * (Quaternion.Inverse(_root.rotation) * side.Foot.rotation);
                // The standing foot's own turn came along with the leaning hips.
                foot = truck.rotation * Quaternion.Euler(LeansBack, 0, 0) * Quaternion.Inverse(truck.rotation) * foot;
                Bend(side.Thigh, side.Shin, side.Foot, truck.TransformPoint(ankle), truck.TransformDirection(new Vector3(side.Way * 0.45f, 1, 0.1f)));
                side.Foot.rotation = foot;
                Hold(side, truck, steered);
            }
        }

        private static void Hold(Side side, Transform truck, float steered)
        {
            Vector3 axis = truck.TransformDirection(TruckModel.WheelAxis), up = Quaternion.AngleAxis(90, truck.right) * -axis;
            if (Vector3.Dot(up, truck.up) < 0) up = -up;
            float at = side.Way * Holds + Mathf.Clamp(steered, -FollowsTo, FollowsTo);
            Vector3 outward = Quaternion.AngleAxis(at, axis) * up, ahead = Quaternion.AngleAxis(side.Way * 90, axis) * outward;
            // The fingers go over the rim, away from the driver, and the palm presses in on it.
            Vector3 along = (-axis * 0.8f - ahead * 0.55f).normalized, palm = Vector3.ProjectOnPlane(-outward, along).normalized;
            Vector3 grip = truck.TransformPoint(TruckModel.WheelAt) + outward * (TruckModel.WheelRadius + PalmOut);
            Bend(side.UpperArm, side.LowerArm, side.Hand, grip - along * ToWrist, truck.TransformDirection(new Vector3(side.Way * 0.7f, -1, -0.2f)));
            side.Hand.rotation = Quaternion.LookRotation(along, palm) * Quaternion.Inverse(side.Palm);
            Vector3 curls = Vector3.Cross(along, palm);
            foreach (Transform bone in side.Curling) bone.rotation = Quaternion.AngleAxis(Curls, curls) * bone.rotation;
            foreach (Transform bone in side.Thumb) bone.rotation = Quaternion.AngleAxis(ThumbCurls, curls) * bone.rotation;
        }

        /// <summary>Bends two bones so the third gets somewhere, with the joint between them pushed toward a direction.</summary>
        private static void Bend(Transform upper, Transform lower, Transform end, Vector3 goal, Vector3 toward)
        {
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, end.position);
            Vector3 way = goal - upper.position;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.001f);
            way.Normalize();
            float along = (a * a + far * far - b * b) / (2 * far), aside = Mathf.Sqrt(Mathf.Max(a * a - along * along, 0));
            Vector3 joint = upper.position + way * along + Vector3.ProjectOnPlane(toward, way).normalized * aside, tip = upper.position + way * far;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, tip - lower.position) * lower.rotation;
        }
    }
}
