using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The room between the large ship's cabin and its cargo bay, from art/ship-bay/airlock_export.py, with the jet packs that hang under it. Places are the cabin's own.
    /// </summary>
    public sealed class AirlockModel
    {
        /// <summary>How far the hatches swing, in degrees. Their hinges are on the side away from the windows.</summary>
        private const float UpperOpens = 95, LowerOpens = 97;
        /// <summary>Where the feet of someone in each jet pack are while it hangs there. They look at the cargo door.</summary>
        public static readonly Vector3[] Hangers = { new Vector3(-1.32f, -4.92f, 0.30f), new Vector3(1.32f, -4.92f, 0.30f) };

        /// <summary>Simple shapes to bump into, which are never drawn.</summary>
        public readonly Transform Solid;
        public readonly Transform Upper, Lower;
        private readonly GameObject _model;
        private readonly AirPanel _panel;
        private readonly JetPackModel[] _packs = new JetPackModel[Hangers.Length];

        /// <param name="upper">The upper hatch, which is a piece of the cabin.</param>
        public AirlockModel(Transform cabin, Transform upper, Paints paints)
        {
            _model = Object.Instantiate(paints.Airlock, cabin);
            Upper = upper;
            (Lower, Solid) = (Child("Lower hatch"), Child("Solid"));
            _panel = new AirPanel(Child("Air hand"), Child("Valve lever"), Child("Signal go"), Child("Signal stop"));
            for (int i = 0; i < _packs.Length; i++)
            {
                _packs[i] = new JetPackModel(paints);
                _packs[i].Root.SetParent(_model.transform, false);
                _packs[i].Root.localPosition = Hangers[i];
            }
            _model.SetActive(false);

            Transform Child(string name)
            {
                Transform child = _model.transform.Find(name);
                return child != null ? child : throw new MissingReferenceException($"The airlock has no {name}.");
            }
        }

        /// <param name="packs">The ones that hang here, or did.</param>
        /// <param name="worn">The one that someone wears, or -1.</param>
        /// <param name="shows">Someone can see into it.</param>
        public void Show(Airlock now, JetPack[] packs, int worn, bool shows, float seconds)
        {
            _model.SetActive(shows);
            Upper.localRotation = Turned(UpperOpens, now.Upper);
            Lower.localRotation = Turned(LowerOpens, now.Lower);
            if (!shows) return;
            _panel.Show(now.Air, now.Flows, seconds);
            for (int i = 0; i < _packs.Length; i++)
            {
                _packs[i].Root.gameObject.SetActive(i != worn);
                _packs[i].Read(packs[i]);
                _packs[i].InRoom(_model.transform.up);
            }
        }

        private static Quaternion Turned(float opens, double open) => Quaternion.Euler(opens * Mathf.SmoothStep(0, 1, (float)open), 0, 0);
    }
}
