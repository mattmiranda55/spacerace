using System;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The models, materials and pictures everything is drawn with. "Space Race/Build art" fills it in.</summary>
    [CreateAssetMenu(menuName = "Space Race/Paints")]
    public sealed class Paints : ScriptableObject
    {
        public GameObject Parts = null!, Site = null!, HeavyPad = null!;
        public Material Planet = null!, Sky = null!, Flame = null!, Stream = null!, Plasma = null!, Blast = null!, Streak = null!, Smoke = null!, Water = null!, Grass = null!, Cloth = null!;
        /// <summary>What works out a fireball.</summary>
        public ComputeShader BlastMaths = null!;
        public Texture SkyPicture = null!, ClearSky = null!, SkyLight = null!;
        /// <summary>Where grass grows on the launch site, and how high the ground is there.</summary>
        public Texture2D GrassMap = null!;
        /// <summary>The model of a rocket's part, or null if there's none.</summary>
        public Transform? Part(string name) => name == CapsuleModel.Part || name == CapsuleModel.Trunk ? Capsule.transform : (name.StartsWith("station_", StringComparison.Ordinal) ? StationParts : Parts).transform.Find(name);

        /// <summary>The kei truck, and the paint its beacon and brake lamps get when they're lit.</summary>
        public GameObject Truck = null!;
        public Material BeaconLit = null!, BrakesLit = null!;
        /// <summary>The tower that crews go up, with its arm, and the capsule on top of the rocket.</summary>
        public GameObject CrewTower = null!, Capsule = null!;
        /// <summary>The capsule's windows as they look from outside, and through them.</summary>
        public Material CapsuleWindowDark = null!, CapsuleWindowClear = null!;
        /// <summary>The inside of the large ship's crew section, and the walkway to it from the heavy pad's tower.</summary>
        public GameObject ShipCabin = null!, ShipWalkway = null!;
        /// <summary>What never changes on the screens in front of a crew, and what draws the globe on one of them.</summary>
        public Texture AttitudeBack = null!, OrbitBack = null!, CabinBack = null!, CabinSeatedBack = null!, ArmBack = null!;
        public Material Globe = null!;
        /// <summary>The inside of its cargo bay, and the pieces of the satellites in there.</summary>
        public GameObject ShipBay = null!, Satellites = null!;
        /// <summary>The room between those two, and the jet pack with the small jets of the spacewalk suit.</summary>
        public GameObject Airlock = null!, JetPack = null!;
        /// <summary>What a station is made of, packed for launch, with the pieces that open.</summary>
        public GameObject StationParts = null!;
        /// <summary>The insides of its rooms, with their hatches.</summary>
        public GameObject StationRooms = null!;
        public Suit LaunchSuit = null!, SpacewalkSuit = null!;
    }

    /// <summary>An astronaut in one of the suits.</summary>
    [Serializable]
    public sealed class Suit
    {
        public GameObject Model = null!;
        /// <summary>Each is a clip that holds still.</summary>
        public AnimationClip[] Poses = { };
        /// <summary>Walking, running, jumping and floating, one clip each.</summary>
        public AnimationClip[] Moves = { };
    }
}
