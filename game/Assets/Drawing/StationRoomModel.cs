using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using Pose = SpaceRace.Flight.Pose;

namespace SpaceRace.Drawing
{
    /// <summary>The inside of one of a station's rooms, from art/station/inside_export.py. It has the axes of its part, and is only drawn for someone who can see into it.</summary>
    public sealed class StationRoomModel
    {
        /// <summary>A hatch that swings hangs from a hinge this far above its middle and into the room, in meters, and turns this far, in degrees.</summary>
        private const float HingeUp = 0.665f, HingeIn = 0.10f, Swings = 90;
        /// <summary>How far along an airlock the suits and the jet packs hang. The feet are at these places across it.</summary>
        private static readonly float[] HangAt = { 3.45f, 4.45f };
        private const float SuitAcross = -1.02f, SuitDown = 1.20f, PackAcross = 0.70f, PackDown = 1.32f;
        /// <summary>A suit's chest over its feet, and someone's eyes in a jet pack, which looks along -Z.</summary>
        private static readonly Vector3 Chest = new Vector3(0, 1.3f, 0), EyesInPack = new Vector3(0, 1.70f, -0.095f);

        /// <summary>For a room with the robot arm's controls, seen from its port: how far in the eyes of whoever works there are, and the two things they hold, which are ahead of them and to both sides. In meters.</summary>
        private const float EyesIn = 1.80f, HandsIn = 1.14f, HandsAhead = 0.50f, HandsAside = 0.30f;

        private sealed class HatchModel
        {
            public int Port;
            public Transform Drawn = null!;
            public Vector3 Shut, Slides, Hinge, Axis;
        }

        public readonly StationPart Part;
        /// <summary>The panes of its working screens, in a room with the robot arm's controls. Null for every other room.</summary>
        public readonly Renderer? ArmScreens;
        /// <summary>Simple shapes to bump into, which are never drawn.</summary>
        public readonly MeshFilter Solid;
        private readonly Transform _root;
        private readonly Paints _paints;
        private readonly GameObject _inside;
        private readonly List<HatchModel> _hatches = new List<HatchModel>();
        private readonly List<AstronautModel> _suits = new List<AstronautModel>();
        private readonly List<JetPackModel> _packs = new List<JetPackModel>();
        /// <summary>The hatch to space and the air panel, in an airlock.</summary>
        private readonly Transform? _lid;
        private readonly AirPanel? _panel;
        private readonly List<Renderer> _drawn = new List<Renderer>();
        /// <summary>The suit and the jet pack that someone has taken from here, or -1.</summary>
        public int SuitTaken = -1, PackTaken = -1;

        /// <param name="root">The part's own model.</param>
        internal StationRoomModel(StationPart part, Transform root, Paints paints)
        {
            (Part, _root, _paints) = (part, root, paints);
            _inside = new GameObject("Inside");
            _inside.transform.SetParent(root, false);
            Copy("room", _inside.transform);
            if (Find("screens") != null && Copy("screens", _inside.transform).GetComponent<Renderer>() is Renderer panes && panes.sharedMaterials.Any(paint => paint.name == "Screen arm")) ArmScreens = panes;
            Transform solid = Copy("solid", root);
            solid.gameObject.SetActive(false);
            Solid = solid.GetComponent<MeshFilter>();
            foreach (HatchSpec spec in part.Module.Room!.Hatches)
            {
                Transform drawn = Copy($"hatch {spec.Port}", _inside.transform);
                Vector3 into = ToUnity.Vector(part.Module.PortIn(spec.Port).Turn.Rotate(Vec3d.UnitY));
                _hatches.Add(new HatchModel
                {
                    Port = spec.Port, Drawn = drawn, Shut = drawn.localPosition, Slides = spec.Slides is double[] way ? ToUnity.Vector(new Vec3d(way[0], way[1], way[2])) : Vector3.zero,
                    Hinge = Up * HingeUp + into * HingeIn, Axis = Vector3.Cross(-Up, into),
                });
            }
            if (part.Airlock != null)
            {
                _lid = Copy("lid", _inside.transform);
                _panel = new AirPanel(Copy("air hand", _inside.transform), Copy("valve lever", _inside.transform), Copy("signal go", _inside.transform), Copy("signal stop", _inside.transform));
            }
            _inside.SetActive(false);
        }

        /// <summary>How far an airlock's hatch to space has moved, in the part's axes.</summary>
        internal static Vector3 LidMoved(StationPart part)
        {
            double[] way = part.Module.Room!.Out!.Slides;
            return ToUnity.Vector(new Vec3d(way[0], way[1], way[2])) * Mathf.SmoothStep(0, 1, (float)part.Airlock!.Open);
        }

        /// <summary>How many suits and jet packs hang in an airlock.</summary>
        public static int Hangers => HangAt.Length;
        private Quaternion Hung => Quaternion.LookRotation(Vector3.right, Up);
        private Vector3 SuitFeet(int suit) => new Vector3(SuitAcross, HangAt[suit], 0) - Up * SuitDown;
        private Vector3 PackFeet(int pack) => new Vector3(PackAcross, HangAt[pack], 0) - Up * PackDown;
        /// <summary>A suit's chest, and where someone's eyes are in a jet pack that hangs there and which way they look. In the part's axes.</summary>
        public Vector3 SuitAt(int suit) => SuitFeet(suit) + Hung * Chest;
        public (Vector3 eyes, Vector3 ahead) InPack(int pack) => (PackFeet(pack) + Hung * EyesInPack, Hung * Vector3.back);

        /// <summary>Where someone is who works the robot arm, in the part's axes: their eyes, the way they face, which way is up for them, and what their hands hold. They stand with their head in the window.</summary>
        public (Vector3 eyes, Vector3 ahead, Vector3 up, Vector3 left, Vector3 right) Controls
        {
            get
            {
                Pose port = Part.Module.PortIn(0);
                Vector3 from = ToUnity.Vector(port.At), up = ToUnity.Vector(port.Turn.Rotate(Vec3d.UnitY)), ahead = -Up, aside = Vector3.Cross(up, ahead), hands = from + up * HandsIn + ahead * HandsAhead;
                return (from + up * EyesIn, ahead, up, hands - aside * HandsAside, hands + aside * HandsAside);
            }
        }

        /// <summary>Which way is up in there, in the part's axes.</summary>
        public Vector3 Up { get { double[] up = Part.Module.Room!.Up; return ToUnity.Vector(new Vec3d(up[0], up[1], up[2])); } }

        /// <summary>The hatch behind a port, or null if there's none. When it's shut it isn't turned.</summary>
        public Transform? Hatch(int port) => _hatches.Find(hatch => hatch.Port == port)?.Drawn;

        private Transform? Find(string piece) => _paints.StationRooms.transform.Find($"{Part.Spec.Id} {piece}");
        private Transform Copy(string piece, Transform parent)
        {
            Transform? model = Find(piece);
            return model != null ? Object.Instantiate(model, parent) : throw new MissingReferenceException($"{Part.Spec.Id} has no {piece}. Run art/station/inside_export.py.");
        }

        internal void Open(Doorway way)
        {
            if (!(_hatches.Find(hatch => hatch.Port == way.Port) is HatchModel one)) return;
            float open = Mathf.SmoothStep(0, 1, (float)way.Open);
            if (way.Hatch!.Swings)
            {
                Quaternion swung = Quaternion.AngleAxis(Swings * open, one.Axis);
                one.Drawn.SetLocalPositionAndRotation(one.Shut + one.Hinge - swung * one.Hinge, swung);
            }
            else one.Drawn.localPosition = one.Shut + one.Slides * open;
        }

        internal void Show(bool shows)
        {
            if (_inside.activeSelf != shows) _inside.SetActive(shows);
            if (!shows || !(Part.Airlock is StationAirlock airlock)) return;
            if (_suits.Count == 0) Hang();
            _lid!.localPosition = LidMoved(Part);
            _panel!.Show(airlock.Air, airlock.Flows, Time.deltaTime);
            Vector3 up = _root.TransformDirection(Up);
            for (int i = 0; i < Hangers; i++)
            {
                _suits[i].Root.gameObject.SetActive(i != SuitTaken);
                _suits[i].InRoom(up);
                _packs[i].Root.gameObject.SetActive(i != PackTaken);
                _packs[i].Read(airlock.Packs[i]);
                _packs[i].InRoom(up);
            }
        }

        /// <summary>Leaves out the whole room for one picture, and puts it back after that.</summary>
        internal void Leave(bool out_)
        {
            _inside.GetComponentsInChildren(_drawn);
            foreach (Renderer piece in _drawn) piece.forceRenderingOff = out_;
        }

        /// <summary>The suits face the jet packs across the room.</summary>
        private void Hang()
        {
            for (int i = 0; i < Hangers; i++)
            {
                var suit = new AstronautModel(_paints.SpacewalkSuit);
                suit.Pose("Stand");
                suit.Visor(0);
                // Nobody is in it, so it never moves.
                suit.Animator.enabled = false;
                _suits.Add(suit);
                Put(suit.Root, SuitFeet(i));
                var pack = new JetPackModel(_paints);
                _packs.Add(pack);
                Put(pack.Root, PackFeet(i));
            }

            void Put(Transform thing, Vector3 at)
            {
                thing.SetParent(_inside.transform, false);
                thing.SetLocalPositionAndRotation(at, Hung);
            }
        }
    }
}
