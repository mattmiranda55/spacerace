using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The light from the lamps on both sides of the spacewalk helmet. It shines where they look.</summary>
    public sealed class HelmetLamps
    {
        /// <summary>Where a lamp is, to the side of the eyes and ahead of them, in meters.</summary>
        private const float Aside = 0.195f, Ahead = 0.05f;
        /// <summary>How far they reach, in meters.</summary>
        public const float Reach = 12;
        /// <summary>
        /// They measure how far off the nearest thing ahead is, like good headlamps do. Close up they're weak and wide, in degrees, and farther away they're strong and narrow.
        /// The power grows with the distance squared, because that's how light thins out.
        /// </summary>
        private const float Weakest = 0.7f, Strongest = 9, Grows = 0.55f, Widest = 75, Narrowest = 48;
        /// <summary>How quickly they change.</summary>
        private const float Follows = 5;

        private readonly Transform _root = new GameObject("Helmet lamps").transform;
        private readonly Light[] _lamps = new Light[2];
        private float _far = 1;

        public HelmetLamps(Transform parent)
        {
            _root.SetParent(parent, false);
            for (int side = 0; side < 2; side++) _lamps[side] = Lamp("Helmet light", _root, Reach, Widest, Weakest);
        }

        public bool On { set => _root.gameObject.SetActive(value); }

        /// <param name="eyes">Where their eyes are, in the parent's axes.</param>
        /// <param name="suit">How the suit is turned. The helmet doesn't turn with the head.</param>
        /// <param name="looks">How their eyes are turned.</param>
        /// <param name="far">How far off the nearest thing is that they look at, in meters.</param>
        public void Aim(Vector3 eyes, Quaternion suit, Quaternion looks, float far, float seconds)
        {
            _far = Mathf.Lerp(_far, far, 1 - Mathf.Exp(-Follows * seconds));
            float power = Mathf.Clamp(Grows * _far * _far, Weakest, Strongest), wide = Mathf.Lerp(Widest, Narrowest, Mathf.InverseLerp(Weakest, Strongest, power));
            for (int side = 0; side < 2; side++)
            {
                (_lamps[side].intensity, _lamps[side].spotAngle, _lamps[side].innerSpotAngle) = (power, wide, wide * InnerPart);
                _lamps[side].transform.SetLocalPositionAndRotation(eyes + suit * new Vector3(side == 0 ? -Aside : Aside, 0, Ahead), looks);
            }
        }

        /// <summary>It's at full strength in this part of its width.</summary>
        private const float InnerPart = 0.4f;

        /// <summary>A lamp on a suit or on what they wear with it.</summary>
        /// <param name="wide">How wide it shines, in degrees.</param>
        internal static Light Lamp(string name, Transform parent, float reach, float wide, float power)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.type = LightType.Spot;
            (light.range, light.spotAngle, light.innerSpotAngle, light.intensity) = (reach, wide, wide * InnerPart, power);
            light.color = new Color(1, 0.97f, 0.92f);
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
