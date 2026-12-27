using System;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The models, materials and pictures everything is drawn with. "Space Race/Build art" fills it in.</summary>
    [CreateAssetMenu(menuName = "Space Race/Paints")]
    public sealed class Paints : ScriptableObject
    {
        public GameObject Parts = null!, Site = null!, HeavyPad = null!;
        public Material Planet = null!, Sky = null!, Flame = null!, Smoke = null!, Water = null!, Grass = null!;
        public Texture SkyPicture = null!, ClearSky = null!, SkyLight = null!;
        /// <summary>Where grass grows on the launch site, and how high the ground is there.</summary>
        public Texture2D GrassMap = null!;
        public Suit LaunchSuit = null!, SpacewalkSuit = null!;
    }

    /// <summary>An astronaut in one of the suits.</summary>
    [Serializable]
    public sealed class Suit
    {
        public GameObject Model = null!;
        /// <summary>Each is a clip that holds still.</summary>
        public AnimationClip[] Poses = { };
        /// <summary>Walking, running and jumping, one clip each.</summary>
        public AnimationClip[] Moves = { };
    }
}
