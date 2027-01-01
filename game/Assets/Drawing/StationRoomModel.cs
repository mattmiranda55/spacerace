using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>The inside of one of a station's rooms, from art/station/inside_export.py. It has the axes of its part, and is only drawn for someone who can see into it.</summary>
    public sealed class StationRoomModel
    {
        /// <summary>A hatch that swings hangs from a hinge this far above its middle and into the room, in meters, and turns this far, in degrees.</summary>
        private const float HingeUp = 0.665f, HingeIn = 0.10f, Swings = 90;
        /// <summary>The one with the suits and the jet packs, and how far along it they hang. The feet are at these places across it.</summary>
        private const string Airlock = "station_side_room";
        private static readonly float[] HangAt = { 3.45f, 4.45f };
        private const float SuitAcross = -1.02f, SuitDown = 1.20f, PackAcross = 0.70f, PackDown = 1.32f;

        private sealed class HatchModel
        {
            public int Port;
            public Transform Drawn = null!;
            public Vector3 Shut, Slides, Hinge, Axis;
        }

        public readonly StationPart Part;
        /// <summary>Simple shapes to bump into, which are never drawn.</summary>
        public readonly MeshFilter Solid;
        private readonly Transform _root;
        private readonly Paints _paints;
        private readonly GameObject _inside;
        private readonly List<HatchModel> _hatches = new List<HatchModel>();
        private readonly List<AstronautModel> _suits = new List<AstronautModel>();
        private readonly List<JetPackModel> _packs = new List<JetPackModel>();

        /// <param name="root">The part's own model.</param>
        internal StationRoomModel(StationPart part, Transform root, Paints paints)
        {
            (Part, _root, _paints) = (part, root, paints);
            _inside = new GameObject("Inside");
            _inside.transform.SetParent(root, false);
            Copy("room", _inside.transform);
            if (Find("screens") != null) Copy("screens", _inside.transform);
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
            _inside.SetActive(false);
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
            if (!shows || Part.Spec.Id != Airlock) return;
            if (_suits.Count == 0) Hang();
            Vector3 up = _root.TransformDirection(Up);
            foreach (AstronautModel suit in _suits) suit.InRoom(up);
            foreach (JetPackModel pack in _packs) pack.InRoom(up);
        }

        /// <summary>The suits face the jet packs across the room.</summary>
        private void Hang()
        {
            Quaternion turned = Quaternion.LookRotation(Vector3.right, Up);
            foreach (float along in HangAt)
            {
                var suit = new AstronautModel(_paints.SpacewalkSuit);
                suit.Pose("Stand");
                suit.Visor(0);
                // Nobody is in it, so it never moves.
                suit.Animator.enabled = false;
                _suits.Add(suit);
                Put(suit.Root, new Vector3(SuitAcross, along, 0) - Up * SuitDown);
                var pack = new JetPackModel(_paints);
                _packs.Add(pack);
                Put(pack.Root, new Vector3(PackAcross, along, 0) - Up * PackDown);
            }

            void Put(Transform thing, Vector3 at)
            {
                thing.SetParent(_inside.transform, false);
                thing.SetLocalPositionAndRotation(at, turned);
            }
        }
    }
}
