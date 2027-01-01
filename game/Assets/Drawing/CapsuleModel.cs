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

        /// <summary>How far the cap swings off the nose, in degrees, so it clears the widest part of a station, and where the ram that pushes it starts and holds on to it, seen from the cabin and from the cap's hinge.</summary>
        private const float CapOpens = 150;
        private static readonly Vector3 RamFrom = new Vector3(0, 3.57f, 0.90f), RamTo = new Vector3(0, -0.0947f, -0.2512f);
        /// <summary>The ceiling hatch lets go and drops this far, in meters, then turns aside with its arm and leans along the ceiling, in degrees. art/crew-cabin/way_out.py has the same numbers.</summary>
        private const float Drops = 0.23f, Swings = 104.7f, Tilts = 33, Knee = -0.092f;
        private static readonly Vector3 TiltsAbout = new Vector3(-0.37999525f, 0, -0.92498844f);

        private readonly Transform _hatch;
        private readonly GameObject[] _inside, _cover, _way;
        private readonly Transform[] _cap;
        private readonly Transform _ram, _post;
        private readonly Vector3 _hung;
        /// <summary>The hatch in the ceiling, and simple shapes to bump into, which are never drawn.</summary>
        public readonly Transform CeilingHatch, Solid, HatchSolid;
        private bool _seen;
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
            _cap = new[] { Child("Cap_LOD0"), Child("Cap_LOD1") };
            (_ram, _post, CeilingHatch, Solid, HatchSolid) = (Child("Cap ram"), Child("Hatch post"), Child("Ceiling hatch"), Child("Solid"), Child("Hatch solid"));
            _way = new[] { Child("Tunnel").gameObject, CeilingHatch.gameObject, _post.gameObject };
            _hung = CeilingHatch.localPosition;
            Inside(false);
            Open(0);
            OpenNose(0, 0);
        }

        /// <summary>The outside, for someone to bump into.</summary>
        public MeshFilter Skin => Child("Outside_LOD1").GetComponent<MeshFilter>();
        public MeshFilter Cap => _cap[1].GetComponent<MeshFilter>();

        /// <summary>Swings the cap off the nose and opens the hatch under it.</summary>
        /// <param name="cap">From 0 for shut to 1.</param>
        public void OpenNose(float cap, float hatch)
        {
            Quaternion swung = Quaternion.Euler(CapOpens * Mathf.SmoothStep(0, 1, cap), 0, 0);
            foreach (Transform level in _cap) level.localRotation = swung;
            Vector3 ram = _cap[0].localPosition + swung * RamTo - RamFrom;
            _ram.SetLocalPositionAndRotation(RamFrom, Quaternion.FromToRotation(Vector3.up, ram));
            _ram.localScale = new Vector3(1, ram.magnitude, 1);

            float drop = Drops * Mathf.SmoothStep(0, 1, hatch / 0.3f), turns = Mathf.SmoothStep(0, 1, (hatch - 0.3f) / 0.7f), knee = Knee;
            Quaternion aside = Quaternion.AngleAxis(-Swings * turns, Vector3.up), leans = Quaternion.AngleAxis(-Tilts * Mathf.SmoothStep(0, 1, (turns - 0.4f) / 0.6f), TiltsAbout);
            var bend = new Vector3(0, knee, 0);
            CeilingHatch.SetLocalPositionAndRotation(_hung + Vector3.down * drop + aside * (bend - leans * bend), aside * leans);
            _post.localPosition = _hung + Vector3.down * drop;
            _seen = cap > 0;
            ShowInside();
        }

        /// <summary>Whether a piece of the model is drawn with a part.</summary>
        public static bool Has(string part, string piece) => !piece.EndsWith("olid") && piece.StartsWith("Trunk") == (part == Trunk);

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
            _shows = shows;
            ShowInside();
            _panes.sharedMaterial = shows ? _paints.CapsuleWindowClear : _paints.CapsuleWindowDark;
        }

        private bool _shows;

        /// <summary>Through an open nose the cabin shows from outside too.</summary>
        private void ShowInside()
        {
            foreach (GameObject thing in _inside) thing.SetActive(_shows || _seen);
            foreach (GameObject thing in _way) thing.SetActive(_shows || _seen);
        }

        /// <param name="open">From 0 for shut to 1.</param>
        public void Open(float open) => _hatch.localRotation = Quaternion.Euler(0, HatchOpens * open, 0);
    }
}
