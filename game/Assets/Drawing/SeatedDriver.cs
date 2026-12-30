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
        /// <summary>How far the palm is outside the rim.</summary>
        private const float PalmOut = 0.026f;
        private const float Curls = 44, ThumbCurls = 14;

        private readonly AstronautMover _body;
        private readonly Transform _root, _hips, _spine, _neck;
        private readonly Limbs _limbs;

        public SeatedDriver(AstronautMover body)
        {
            _body = body;
            _root = body.Model.Root;
            Transform[] all = _root.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.Single(bone => bone.name == name);
            (_hips, _spine, _neck) = (Bone("Hips"), Bone("Spine"), Bone("Neck"));
            _limbs = new Limbs(body);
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

            foreach (Limbs.Side side in new[] { _limbs.Left, _limbs.Right })
            {
                Vector3 ankle = side.Way < 0 ? LeftFoot : RightFoot + new Vector3(0, -0.012f, 0.03f) * gas;
                Quaternion foot = truck.rotation * Quaternion.Euler(side.Way < 0 ? -28 : -30 + 14 * gas, side.Way * 6, 0) * (Quaternion.Inverse(_root.rotation) * side.FootTurn);
                // The standing foot's own turn came along with the leaning hips.
                foot = truck.rotation * Quaternion.Euler(LeansBack, 0, 0) * Quaternion.Inverse(truck.rotation) * foot;
                Limbs.Step(side, truck.TransformPoint(ankle), foot, truck.TransformDirection(new Vector3(side.Way * 0.45f, 1, 0.1f)));
                Hold(side, truck, steered);
            }
        }

        private static void Hold(Limbs.Side side, Transform truck, float steered)
        {
            Vector3 axis = truck.TransformDirection(TruckModel.WheelAxis), up = Quaternion.AngleAxis(90, truck.right) * -axis;
            if (Vector3.Dot(up, truck.up) < 0) up = -up;
            float at = side.Way * Holds + Mathf.Clamp(steered, -FollowsTo, FollowsTo);
            Vector3 outward = Quaternion.AngleAxis(at, axis) * up, ahead = Quaternion.AngleAxis(side.Way * 90, axis) * outward;
            // The fingers go over the rim, away from the driver, and the palm presses in on it.
            Vector3 along = (-axis * 0.8f - ahead * 0.55f).normalized, palm = Vector3.ProjectOnPlane(-outward, along).normalized;
            Vector3 grip = truck.TransformPoint(TruckModel.WheelAt) + outward * (TruckModel.WheelRadius + PalmOut);
            Limbs.Hold(side, grip, along, palm, truck.TransformDirection(new Vector3(side.Way * 0.7f, -1, -0.2f)), Curls, ThumbCurls);
        }
    }
}
