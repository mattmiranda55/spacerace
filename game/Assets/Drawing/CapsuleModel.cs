using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The crew capsule on top of a rocket, from art/crew-cabin. The cabin is only drawn for someone who can see into it.</summary>
    public sealed class CapsuleModel : ICabin
    {
        public const string Part = "crew_capsule_46", Trunk = "crew_trunk_46";
        /// <summary>Where the capsule's own part starts, above the foot of its trunk. They're one model.</summary>
        private const float OnTrunk = 4.1f;
        /// <summary>The hatch swings out this far, in degrees.</summary>
        private const float HatchOpens = 93;

        /// <summary>X to the left of someone in a seat, Y up from the cabin's floor and Z toward their heads. The hatch is at -Z.</summary>
        public Transform Cabin { get; }
        public Renderer Screens { get; }
        /// <summary>The player's seat: the left one in the middle, seen from the hatch.</summary>
        public Seat Seat { get; } = new Seat(new Vector3(-0.36f, 0.74f, 0.24f), Quaternion.Euler(0, 180, 0));
        /// <summary>Where someone on foot has to stop to see the hatch in front of them.</summary>
        public static readonly Vector3 Doorstep = new Vector3(0, 1.3f, -2.7f);

        private readonly Transform _hatch;
        private readonly GameObject[] _inside, _cover;
        private readonly Renderer _panes;
        private readonly Paints _paints;

        /// <param name="part">The capsule's own part of a rocket's model.</param>
        public CapsuleModel(Transform part, Paints paints)
        {
            _paints = paints;
            Cabin = part.GetChild(0);
            _hatch = Child("Hatch");
            _inside = new[] { Child("Cabin").gameObject, Child("Screens").gameObject };
            _cover = new[] { Child("Cover_LOD0").gameObject, Child("Cover_LOD1").gameObject };
            _panes = Child("Panes").GetComponent<Renderer>();
            Screens = Child("Screens").GetComponent<Renderer>();
            Inside(false);
            Open(0);
        }

        /// <summary>Whether a piece of the model belongs to a part.</summary>
        public static bool Has(string part, string piece) => piece.StartsWith("Trunk") == (part == Trunk);

        /// <summary>How far a part's model is moved down, so its bottom is where the part's is.</summary>
        public static float Down(string part) => part == Part ? OnTrunk : 0;

        /// <summary>Leaves only what belongs to a part, the capsule or its trunk, of a copy of the whole model.</summary>
        public static void Cut(Transform copy)
        {
            if (copy.name != Part && copy.name != Trunk) return;
            Transform model = copy.GetChild(0);
            model.localPosition += Vector3.down * Down(copy.name);
            foreach (Transform piece in model)
                if (!Has(copy.name, piece.name)) piece.gameObject.SetActive(false);
        }

        private Transform Child(string name)
        {
            Transform child = Cabin.Find(name);
            return child != null ? child : throw new MissingReferenceException($"The crew capsule has no {name}.");
        }

        /// <summary>The cover over the parachutes, on or gone.</summary>
        public void Cover(bool on) { foreach (GameObject level in _cover) level.SetActive(on); }

        /// <summary>A copy of the cover by itself, to throw away.</summary>
        public Transform LooseCover(Transform parent)
        {
            Transform loose = UnityEngine.Object.Instantiate(_cover[0], parent).transform;
            loose.name = "Loose cover";
            return loose;
        }

        public void Inside(bool shows)
        {
            foreach (GameObject thing in _inside) thing.SetActive(shows);
            _panes.sharedMaterial = shows ? _paints.CapsuleWindowClear : _paints.CapsuleWindowDark;
        }

        /// <param name="open">From 0 for shut to 1.</param>
        public void Open(float open) => _hatch.localRotation = Quaternion.Euler(0, HatchOpens * open, 0);
    }
}
