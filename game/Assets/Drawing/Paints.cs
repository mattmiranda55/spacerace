using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The few materials grey boxes need.</summary>
    [CreateAssetMenu(menuName = "Space Race/Paints")]
    public sealed class Paints : ScriptableObject
    {
        public Material Light = null!, Dark = null!, Concrete = null!, Ground = null!, Flame = null!, Smoke = null!;
    }
}
