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
        private const float ArmsOpen = 75;
        /// <summary>The nose is too thin for an arm to reach this close to the top.</summary>
        private const double NoseRoom = 4;
        /// <summary>The arms and the small posts are modeled for a rocket this wide. Anything wider than the second number gets the big posts.</summary>
        private const double MadeFor = 1.6, Wide = 3;
        /// <summary>A rocket this wide stands on its engines, because the posts would come up between them.</summary>
        private const double TooWide = 10;
        private bool _posted;
        private static readonly int Hole = Shader.PropertyToID("_Hole");

        public readonly Transform Root, Model;
        public readonly WaterModel Water;
        public readonly Grass Grass;
        /// <summary>The tower that crews go up, and how it moves.</summary>
        public readonly CrewTowerModel CrewTower;
        public readonly CrewTower Crew = Flight.CrewTower.Small();
        private readonly CelestialBody _body;
        private readonly GroundSite _site;
        private readonly Transform[] _arms;
        private readonly Vector3[] _armsAt;
        private readonly Transform _smallPosts, _bigPosts;
        private Transform _posts;
        private double _held, _open;

        public PadModel(CelestialBody body, GroundSite site, Paints paints)
        {
            _body = body;
            _site = site;
            Root = new GameObject("Pad").transform;
            Transform model = UnityEngine.Object.Instantiate(paints.Site, Root).transform;
            Model = model;
            model.SetLocalPositionAndRotation(new Vector3(0, -Top, 0), Quaternion.Euler(0, Turn, 0));
            Water = new WaterModel(Root, LaunchPad.Trench, paints);
            Grass = Grass.On(model, paints);
            CrewTower = new CrewTowerModel(Crew, paints.CrewTower, Root);
            _arms = new[] { Child("Arm low"), Child("Arm high") };
            _armsAt = Array.ConvertAll(_arms, arm => arm.localPosition);
            _smallPosts = Child("Posts");
            _bigPosts = Child("Posts wide");
            // Halfway between the legs.
            _smallPosts.localRotation = _bigPosts.localRotation = Quaternion.Euler(0, 45 - Turn, 0);
            _posts = _smallPosts;
            Show(true);

            Transform Child(string name)
            {
                Transform child = model.Find(name);
                return child != null ? child : throw new MissingReferenceException($"The launch site has no {name}.");
            }
        }

        /// <summary>Leaves the site out for a camera that's too far away to see it, and fills the planet in under it.</summary>
        public void Show(bool shows)
        {
            Root.gameObject.SetActive(shows);
            Shader.SetGlobalVector(Hole, new Vector4(Mathf.Cos(Turn * Mathf.Deg2Rad), Mathf.Sin(Turn * Mathf.Deg2Rad), shows ? HalfSize : -1, TowardSea));
        }

        /// <summary>Whether the model takes the planet's place at a spot east and north of the pad.</summary>
        public static bool Covers(double east, double north)
        {
            float cos = Mathf.Cos(Turn * Mathf.Deg2Rad), sin = Mathf.Sin(Turn * Mathf.Deg2Rad);
            return Math.Max(Math.Abs(east * cos - north * sin), Math.Abs(east * sin + north * cos)) < HalfSize && east < TowardSea;
        }

        /// <summary>Puts the arms and posts straight where they belong.</summary>
        /// <param name="held">Height of the rocket they hold, or 0 for none.</param>
        /// <param name="crewed">Whether the crew's arm goes to it.</param>
        public void Settle(double held, double width, bool crewed = false)
        {
            Crew.Put(!crewed);
            CrewTower.Show(Crew);
            _smallPosts.gameObject.SetActive(false);
            _bigPosts.gameObject.SetActive(false);
            _posted = width < TooWide;
            _posts = width > Wide ? _bigPosts : _smallPosts;
            // They stand back in the tower for a wide rocket.
            for (int i = 0; i < _arms.Length; i++) _arms[i].localPosition = _armsAt[i] + _armsAt[i].normalized * (float)Math.Max((width - MadeFor) / 2, 0);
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

        /// <summary>Swings the crew's arm away from the rocket or back to it, a little more each frame.</summary>
        public void SwingCrewArm(double seconds, bool away)
        {
            if (away ? Crew.Away == 1 : Crew.Docked) return;
            Crew.MoveArm(seconds, away);
            CrewTower.Show(Crew);
        }

        private static float Height(Transform arm) => arm.GetComponent<MeshFilter>().sharedMesh.bounds.center.y;

        private void Pose()
        {
            float part = Mathf.SmoothStep(0, 1, (float)_open);
            foreach (Transform arm in _arms) arm.localRotation = Quaternion.Euler(0, Height(arm) < _held - NoseRoom ? ArmsOpen * part : ArmsOpen, 0);
            _posts.localPosition = new Vector3(0, -(_posts.GetComponent<MeshFilter>().sharedMesh.bounds.max.y + 0.2f) * part, 0);
            _posts.gameObject.SetActive(_posted && _open < 1);
        }

        public Placement At(double time)
        {
            Vec3d place = _body.PointAbove(_site, 0, time);
            return new Placement(time, place, CelestialBody.Upright(place));
        }
    }
}
