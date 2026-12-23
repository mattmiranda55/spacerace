using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The launch site from Blender, with the pad's top level with the ground. It moves through space with the turning planet.</summary>
    public sealed class PadModel
    {
        /// <summary>The pad is round.</summary>
        public const double Width = 38;
        /// <summary>How far the model is turned so its sea is to the east, in degrees.</summary>
        public const float Turn = -67.3f;
        /// <summary>The pad's top in the model.</summary>
        private const float Top = 0.17f;
        /// <summary>The model takes the planet's place this far each way, but only this far toward the sea.</summary>
        private const float HalfSize = 425, TowardSea = 205;
        private const double SwingTime = 1.6;
        private const float ArmsOpen = 75, PostsSink = 1.6f;
        /// <summary>The nose is too thin for an arm to reach this close to the top.</summary>
        private const double NoseRoom = 4;
        private static readonly int Hole = Shader.PropertyToID("_Hole");

        public readonly Transform Root;
        private readonly CelestialBody _body;
        private readonly GroundSite _site;
        private readonly Transform[] _arms;
        private readonly Transform _posts, _cover;
        private double _held, _open;

        public PadModel(CelestialBody body, GroundSite site, Paints paints)
        {
            _body = body;
            _site = site;
            Root = new GameObject("Pad").transform;
            Transform model = UnityEngine.Object.Instantiate(paints.Site, Root).transform;
            model.SetLocalPositionAndRotation(new Vector3(0, -Top, 0), Quaternion.Euler(0, Turn, 0));
            _arms = new[] { Child("Arm low"), Child("Arm high") };
            _posts = Child("Posts");
            // Halfway between the legs.
            _posts.localRotation = Quaternion.Euler(0, 45 - Turn, 0);
            _cover = Child("Pit cover");
            Shader.SetGlobalVector(Hole, new Vector4(Mathf.Cos(Turn * Mathf.Deg2Rad), Mathf.Sin(Turn * Mathf.Deg2Rad), HalfSize, TowardSea));

            Transform Child(string name)
            {
                Transform child = model.Find(name);
                return child != null ? child : throw new MissingReferenceException($"The launch site has no {name}.");
            }
        }

        /// <summary>Puts the arms and posts straight where they belong.</summary>
        /// <param name="held">Height of the rocket they hold, or 0 for none.</param>
        public void Settle(double held)
        {
            _held = held;
            _open = held > 0 ? 0 : 1;
            Pose();
        }

        /// <summary>Lets go of the rocket, a little more each frame.</summary>
        public void Release(double seconds)
        {
            if (_open == 1) return;
            _open = Math.Min(_open + seconds / SwingTime, 1);
            Pose();
        }

        private static float Height(Transform arm) => arm.GetComponent<MeshFilter>().sharedMesh.bounds.center.y;

        private void Pose()
        {
            float part = Mathf.SmoothStep(0, 1, (float)_open);
            foreach (Transform arm in _arms) arm.localRotation = Quaternion.Euler(0, Height(arm) < _held - NoseRoom ? ArmsOpen * part : ArmsOpen, 0);
            _posts.localPosition = new Vector3(0, -PostsSink * part, 0);
            _posts.gameObject.SetActive(_open < 1);
            _cover.gameObject.SetActive(_open == 1);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_site, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
