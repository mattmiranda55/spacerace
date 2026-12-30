using System;
using System.Linq;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>An astronaut's arms and legs, for putting hands and feet somewhere. Everything here is in the scene's own places, on top of whatever pose the body is in.</summary>
    public sealed class Limbs
    {
        /// <summary>From the middle of a grip back to the wrist, and from the tip of the first finger.</summary>
        private const float ToWrist = 0.088f, FingerLong = 0.178f;
        /// <summary>How far a shoulder comes forward for something that's far away, in degrees.</summary>
        private const float ShoulderGives = 24;
        private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Little" }, Parts = { "Proximal", "Intermediate", "Distal" };

        /// <summary>One arm and one leg.</summary>
        public sealed class Side
        {
            internal Transform Thigh = null!, Shin = null!, Foot = null!, Shoulder = null!, UpperArm = null!, LowerArm = null!, Hand = null!;
            /// <summary>Three bones for each finger, the first finger's first.</summary>
            internal Transform[] Curling = { }, Thumb = { };
            /// <summary>Which way the fingers and the palm point, seen from the hand's bone.</summary>
            internal Quaternion Palm;
            /// <summary>-1 for left and 1 for right.</summary>
            public float Way { get; internal set; }
            /// <summary>Where the arm starts and where the wrist is.</summary>
            public Vector3 ArmAt => UpperArm.position;
            public Vector3 Wrist => Hand.position;
            public Quaternion WristTurn => Hand.rotation;
            /// <summary>The way the fingers start out, and the way the palm faces.</summary>
            public Vector3 Fingers => Hand.rotation * Palm * Vector3.forward;
            public Vector3 PalmFaces => Hand.rotation * Palm * Vector3.up;
            public Vector3 Ankle => Foot.position;
            public Quaternion FootTurn => Foot.rotation;
            public Vector3 Elbow => LowerArm.position;
            public float ArmLong => Vector3.Distance(UpperArm.position, LowerArm.position) + Vector3.Distance(LowerArm.position, Hand.position);
        }

        public readonly Side Left, Right;

        public Limbs(AstronautMover body)
        {
            Transform root = body.Model.Root;
            Transform[] all = root.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.Single(bone => bone.name == name);
            // A body that's switched off, or in a cabin that is, keeps its last pose, and the palms would be measured in that.
            Transform parent = root.parent;
            Vector3 at = root.localPosition;
            Quaternion turned = root.localRotation;
            bool shown = root.gameObject.activeSelf;
            root.SetParent(null, false);
            root.gameObject.SetActive(true);
            body.StandStill();
            (Left, Right) = (Make("Left", -1), Make("Right", 1));
            root.gameObject.SetActive(shown);
            root.SetParent(parent, false);
            root.SetLocalPositionAndRotation(at, turned);

            Side Make(string s, float way)
            {
                Transform hand = Bone(s + "Hand");
                // At ease the fingers hang down and the palms face the body.
                Quaternion hangs = root.rotation * Quaternion.LookRotation(new Vector3(-way * -0.06f, -1, 0.16f), new Vector3(-way, 0, 0.12f));
                return new Side
                {
                    Way = way, Thigh = Bone(s + "UpperLeg"), Shin = Bone(s + "LowerLeg"), Foot = Bone(s + "Foot"), Shoulder = Bone(s + "Shoulder"), UpperArm = Bone(s + "UpperArm"), LowerArm = Bone(s + "LowerArm"), Hand = hand,
                    Curling = Fingers.SelectMany(finger => Parts.Select(part => Bone(s + finger + part))).ToArray(), Thumb = Parts.Select(part => Bone(s + "Thumb" + part)).ToArray(),
                    Palm = Quaternion.Inverse(hand.rotation) * hangs,
                };
            }
        }

        /// <summary>Puts an ankle somewhere, and turns the foot.</summary>
        public static void Step(Side side, Vector3 ankle, Quaternion turn, Vector3 kneeToward)
        {
            Bend(side.Thigh, side.Shin, side.Foot, ankle, kneeToward);
            side.Foot.rotation = turn;
        }

        /// <summary>Puts a wrist somewhere, and turns the hand.</summary>
        public static void Reach(Side side, Vector3 wrist, Quaternion turn, Vector3 elbowToward)
        {
            Bend(side.UpperArm, side.LowerArm, side.Hand, wrist, elbowToward);
            side.Hand.rotation = turn;
        }

        /// <summary>Takes hold of something.</summary>
        /// <param name="grip">The middle of the palm.</param>
        /// <param name="along">The way the fingers point where they start.</param>
        /// <param name="palm">The way the palm faces.</param>
        /// <param name="curls">How far each finger joint and each of the thumb's bends, in degrees.</param>
        /// <param name="how">From 0 for wherever the arm was anyway to 1 for all the way there.</param>
        public static void Hold(Side side, Vector3 grip, Vector3 along, Vector3 palm, Vector3 elbowToward, float curls, float thumb, float how = 1)
        {
            if (how <= 0) return;
            Quaternion turn = Quaternion.LookRotation(along, palm) * Quaternion.Inverse(side.Palm);
            Reach(side, Vector3.Lerp(side.Wrist, grip - along * ToWrist, how), Quaternion.Slerp(side.WristTurn, turn, how), elbowToward);
            Curl(side, 0, curls * how, thumb * how);
        }

        /// <summary>Whether a finger can touch something without the body leaving its place.</summary>
        public static bool CanTouch(Side side, Vector3 spot) => Vector3.Distance(side.ArmAt, spot) < side.ArmLong + FingerLong + Give(side);

        /// <summary>How much farther an arm gets when its shoulder comes along.</summary>
        private static float Give(Side side) => Vector3.Distance(side.Shoulder.position, side.UpperArm.position) * Mathf.Sin(ShoulderGives * Mathf.Deg2Rad);

        /// <summary>Touches something with the first finger.</summary>
        /// <param name="slants">How the hand turns off the line of the arm, as far as the arm is long enough for that. Straight on, the sleeve would hide it from whoever it belongs to.</param>
        public static void Touch(Side side, Vector3 spot, Vector3 palm, Vector3 slants, Vector3 elbowToward, float how)
        {
            if (how <= 0) return;
            Vector3 straight = (spot - side.ArmAt).normalized;
            float missing = Vector3.Distance(side.ArmAt, spot - (straight + slants).normalized * FingerLong) - side.ArmLong * 0.995f;
            if (missing > 0)
            {
                Vector3 collar = side.Shoulder.position;
                Quaternion toward = Quaternion.FromToRotation(side.ArmAt - collar, spot - collar);
                float part = Mathf.Min(ShoulderGives * Mathf.Clamp01(missing / Give(side)) / Mathf.Max(Quaternion.Angle(Quaternion.identity, toward), 0.01f), 1);
                side.Shoulder.rotation = Quaternion.Slerp(Quaternion.identity, toward, part * how) * side.Shoulder.rotation;
            }
            straight = (spot - side.ArmAt).normalized;
            Vector3 along = straight;
            // The most slant that leaves the finger on the spot.
            for (float slant = 0, step = 1; step > 0.01f; step /= 2)
            {
                Vector3 more = (straight + slants * Mathf.Min(slant + step, 1)).normalized;
                if (Vector3.Distance(side.ArmAt, spot - more * FingerLong) > side.ArmLong * 0.995f) continue;
                slant = Mathf.Min(slant + step, 1);
                along = more;
            }
            Quaternion turn = Quaternion.LookRotation(along, Vector3.ProjectOnPlane(palm, along)) * Quaternion.Inverse(side.Palm);
            Reach(side, Vector3.Lerp(side.Wrist, spot - along * FingerLong, how), Quaternion.Slerp(side.WristTurn, turn, how), elbowToward);
            Curl(side, Parts.Length, 42 * how, 20 * how);
        }

        /// <summary>Closes a hand further than it is, by degrees for each joint.</summary>
        public static void Close(Side side, float fingers, float thumb) => Curl(side, 0, fingers, thumb);

        /// <param name="from">The first bone that bends. The first finger has the first three.</param>
        private static void Curl(Side side, int from, float curls, float thumb)
        {
            Quaternion hand = side.Hand.rotation * side.Palm;
            Vector3 axis = Vector3.Cross(hand * Vector3.forward, hand * Vector3.up);
            for (int i = from; i < side.Curling.Length; i++) side.Curling[i].rotation = Quaternion.AngleAxis(curls, axis) * side.Curling[i].rotation;
            foreach (Transform bone in side.Thumb) bone.rotation = Quaternion.AngleAxis(thumb, axis) * bone.rotation;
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
