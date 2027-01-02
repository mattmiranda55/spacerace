using System;
using SpaceRace.Flight;
using UnityEngine;
using Object = UnityEngine.Object;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Drawing
{
    /// <summary>A station's robot arm once its part has opened: two ends with the same four pieces, which meet at the elbow. The pieces are from art/station/export.py.</summary>
    public sealed class RobotArmModel
    {
        private static readonly string[] Pieces = { "hand", "wrist", "neck", "boom" };
        /// <summary>The camera beside a hand, what it looks at in front of that, and the camera on a boom by the elbow. Places are their pieces' own, in meters.</summary>
        private static readonly Vec3d ByHand = new Vec3d(0, 0.18, -0.345), HandSees = new Vec3d(0, -0.24, 0), ByElbow = new Vec3d(ArmJoints.Beside - 0.48, ArmJoints.Boom - 0.62, 0);

        public readonly RobotArm Arm;
        private readonly Transform _root;
        private readonly Transform[][] _ends = new Transform[2][];

        public RobotArmModel(RobotArm arm, Transform station, Paints paints)
        {
            Arm = arm;
            _root = new GameObject("Robot arm").transform;
            _root.SetParent(station, false);
            for (int end = 0; end < 2; end++) _ends[end] = Array.ConvertAll(Pieces, piece => Object.Instantiate(paints.Part($"station_arm {piece}")
                ?? throw new MissingReferenceException($"There's no model for the arm's {piece}. Run art/station/export.py."), _root));
            _root.gameObject.SetActive(false);
        }

        public void Remove() => Object.Destroy(_root.gameObject);

        /// <param name="part">How far the picture is from the last step but one to the last.</param>
        public void Show(double part)
        {
            bool shows = Arm.Home.Open > 0;
            if (_root.gameObject.activeSelf != shows) _root.gameObject.SetActive(shows);
            if (!shows) return;
            double[] angles = Arm.At(part);
            Put(_ends[0], Arm.Foot, angles);
            var (foot, back) = ArmJoints.Swapped(Arm.Foot, angles);
            Put(_ends[1], foot, back);
        }

        private static void Put(Transform[] end, Pose foot, double[] angles)
        {
            var (hand, wrist, neck, boom) = ArmJoints.End(foot, angles);
            Put(end[0], hand);
            Put(end[1], wrist);
            Put(end[2], neck);
            Put(end[3], boom);
        }

        private static void Put(Transform piece, Pose at) => piece.SetLocalPositionAndRotation(ToUnity.Vector(at.At), ToUnity.Rotation(at.Turn));

        /// <summary>Where the free hand's own camera is, or the one by the elbow, which turns to keep the hand in view. In the station's axes.</summary>
        /// <param name="part">As in <see cref="Show"/>.</param>
        public static Pose Camera(RobotArm arm, double part, bool byHand)
        {
            var (foot, angles) = ArmJoints.Swapped(arm.Foot, arm.At(part));
            var (hand, _, _, boom) = ArmJoints.End(foot, angles);
            return byHand ? Seeing(hand.Point(ByHand), hand.Point(HandSees), hand.Turn.Rotate(-Vec3d.UnitZ)) : Seeing(boom.Point(ByElbow), hand.At, boom.Turn.Rotate(-Vec3d.UnitX));
        }

        /// <summary>At a place, looking at another. X is right and it looks along -Z, like every camera in the simulation.</summary>
        private static Pose Seeing(Vec3d from, Vec3d at, Vec3d up)
        {
            Vec3d back = (from - at).Normalized, over = up.Without(back).Normalized;
            return new Pose(from, Pose.Facing(over, Vec3d.Cross(over, back)));
        }
    }
}
