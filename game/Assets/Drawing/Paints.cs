using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The models, materials and pictures everything is drawn with. "Space Race/Build art" fills it in.</summary>
    [CreateAssetMenu(menuName = "Space Race/Paints")]
    public sealed class Paints : ScriptableObject
    {
        public GameObject Parts = null!, Site = null!;
        public Material Planet = null!, Sky = null!, Flame = null!, Smoke = null!, Water = null!;
        public Texture SkyPicture = null!, ClearSky = null!, SkyLight = null!;
    }
}
