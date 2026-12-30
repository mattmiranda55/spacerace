using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The jet pack from art/astronaut/spacewalk, on its hanger or on someone's back. Its place is their feet, and they'd look along -Z.</summary>
    public sealed class JetPackModel
    {
        /// <summary>The lamps on top, seen from the feet.</summary>
        private static readonly Vector3 Lamp = new Vector3(0.352f, 1.83f, 0.10f);
        /// <summary>The hand on the gauge turns this far to each side of straight up, in degrees.</summary>
        private const float HandTurns = 120;
        private const float LampReach = 14, LampWide = 62, LampPower = 9;

        public readonly Transform Root;
        private readonly Transform _hand;
        private readonly GameObject _lamps;
        private readonly Light[] _lights = new Light[2];
        private readonly Renderer[] _all;
        private readonly MaterialPropertyBlock _light = new MaterialPropertyBlock();

        public JetPackModel(Paints paints)
        {
            Root = Object.Instantiate(paints.JetPack).transform;
            Child("Small jets").gameObject.SetActive(false);
            _hand = Child("Gauge hand");
            _lamps = Child("Lamps").gameObject;
            for (int side = 0; side < 2; side++)
            {
                Light light = _lights[side] = new GameObject("Jet pack light").AddComponent<Light>();
                light.transform.SetParent(Root, false);
                light.transform.SetLocalPositionAndRotation(new Vector3(side == 0 ? -Lamp.x : Lamp.x, Lamp.y, Lamp.z), Quaternion.Euler(12, 180, 0));
                light.type = LightType.Spot;
                (light.range, light.spotAngle, light.innerSpotAngle, light.intensity) = (LampReach, LampWide, LampWide * 0.4f, LampPower);
                light.color = new Color(1, 0.97f, 0.92f);
                light.shadows = LightShadows.None;
            }
            _all = Root.GetComponentsInChildren<MeshRenderer>(true);
            Lit(false);
        }

        /// <summary>Lights it by the lamps of the room where it hangs.</summary>
        /// <param name="up">Which way is up there, in the scene.</param>
        public void InRoom(Vector3 up) => AstronautModel.InRoom(_all, _light, up, 1);

        private Transform Child(string name)
        {
            Transform child = Root.Find(name);
            return child != null ? child : throw new MissingReferenceException($"The jet pack has no {name}.");
        }

        public void Lit(bool on)
        {
            _lamps.SetActive(on);
            foreach (Light light in _lights) light.enabled = on;
        }

        /// <summary>Turns the gauge's hand to what's left in the tanks.</summary>
        public void Read(JetPack pack) => _hand.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-HandTurns, HandTurns, (float)pack.Left));

        /// <summary>The jets that are part of the spacewalk suit, by themselves.</summary>
        public static Transform SmallJets(Paints paints)
        {
            Transform jets = Object.Instantiate(paints.JetPack.transform.Find("Small jets").gameObject).transform;
            jets.name = "Small jets";
            return jets;
        }
    }
}
