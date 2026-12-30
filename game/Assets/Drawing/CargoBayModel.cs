using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceRace.Drawing
{
    /// <summary>
    /// The large ship's cargo bay: the two halves of its door, which ride round the hull on arms, and from art/ship-bay the inside with its trays and satellites.
    /// Places in the bay are X to the right of someone who looks in through the door, Y up from the part's bottom, and Z away from the door.
    /// </summary>
    public sealed class CargoBayModel
    {
        public const string Part = CargoHold.Part;
        /// <summary>How far a half slides, in degrees, how far it comes out of the hull first, in meters, and how much of the time that takes. art/rockets/large/bay.py has the same numbers.</summary>
        private const float Slides = 38.6f, ComesOut = 0.24f, OutFirst = 0.22f;
        /// <summary>The middle of a half and the two places its arms hold it, in degrees from the middle of the door.</summary>
        private const float HalfMiddle = 18.75f, FirstHold = 8, SecondHold = 24.5f;
        /// <summary>How far the cars in the slots are from the ship's middle, how long their arms are, and how high the slots are.</summary>
        private const float Slot = 4.725f, Arm = 0.42f, LowSlot = 0.11f, HighSlot = 11.29f;
        /// <summary>How far a stack's front rods swing down, in degrees, and where they stand.</summary>
        private const float RodsSwing = 100, RodAside = 0.56f, RodAhead = 0.955f, RodFoot = 0.38f;
        /// <summary>Smaller than a pixel from here, in meters.</summary>
        private const double OutOfSight = 8_000;

        private readonly Transform _part;
        private readonly Transform[] _halves;
        private readonly (Transform arm, Transform car, int side, float hold, float height)[] _arms;
        private readonly GameObject _plug;
        private float _door = -1;

        // Everything from here on is only in a rocket that flies.
        private Transform? _inner;
        private Transform[] _linings = null!, _trays = null!;
        private readonly List<(Transform rod, int tray)> _rods = new List<(Transform, int)>();
        private SatelliteModel[] _load = null!;
        /// <summary>The crew can float up from here into their cabin.</summary>
        public bool WayUp { get; private set; }

        /// <param name="part">The bay's own part of a rocket's model.</param>
        /// <param name="copy">Makes a copy of something else that's modeled for it.</param>
        public CargoBayModel(Transform part, Func<string, Transform, Transform> copy)
        {
            _part = part;
            _halves = new[] { Piece(" half -1"), Piece(" half 1") };
            _arms = (from side in new[] { 0, 1 } from hold in new[] { FirstHold, SecondHold } from height in new[] { LowSlot, HighSlot } select (Piece(" arm"), Piece(" car"), side, hold, height)).ToArray();
            _plug = Piece(" plug").gameObject;
            Swing(0);

            Transform Piece(string name)
            {
                Transform piece = copy(Part + name, part);
                piece.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return piece;
            }
        }

        /// <summary>The space the inside is in. Null until there is one.</summary>
        public Transform? Inner => _inner;
        public Transform Tray(int tray) => _trays[tray];
        /// <summary>The two halves of the door.</summary>
        public IReadOnlyList<Transform> Halves => _halves;
        /// <summary>Whether something is part of the door or behind it.</summary>
        public bool Moves(Transform thing) => _halves.Concat(_arms.SelectMany(one => new[] { one.arm, one.car })).Append(_plug.transform).Any(thing.IsChildOf) || _inner != null && thing.IsChildOf(_inner);

        /// <summary>Puts in what's behind the door.</summary>
        /// <param name="wayUp">There's a cabin above it with only a tank between them.</param>
        public void Fill(Paints paints, bool wayUp)
        {
            WayUp = wayUp;
            _inner = Object.Instantiate(paints.ShipBay, _part).transform.GetChild(0);
            _linings = new[] { Inside("Lining -1"), Inside("Lining 1") };
            _trays = Enumerable.Range(1, CargoHold.Trays).Select(tray => Inside($"Tray {tray}")).ToArray();
            Inside("Way up").gameObject.SetActive(wayUp);
            Inside("Cork").gameObject.SetActive(!wayUp);
            _load = CargoHold.Load.Select(item => new SatelliteModel(item.Kind, Copy)).ToArray();
            for (int tray = 0; tray < CargoHold.Trays; tray++)
            {
                if (CargoHold.Load.First(item => item.Tray == tray).Kind != SatelliteKind.Plate) continue;
                var middle = new Vector3(0, (float)(CargoHold.LowestTray + CargoHold.TraysApart * tray), -(float)CargoHold.TrayMiddle);
                Copy("Stack base", _trays[tray]).localPosition = middle;
                foreach (int x in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 })
                    {
                        Transform rod = Copy("Stack rod", _trays[tray]);
                        rod.SetLocalPositionAndRotation(middle + new Vector3(x * RodAside, RodFoot, z * RodAhead), Quaternion.Euler(0, z < 0 ? 180 : 0, 0));
                        if (z < 0) _rods.Add((rod, tray));
                    }
            }
            // The satellites are too many to have the lamps' light painted on, so these stand in front of the lamps beside the door.
            foreach (float x in new[] { -2.95f, 2.95f })
                foreach (float y in new[] { 3.4f, 9.2f })
                {
                    Light lamp = new GameObject("Bay light").AddComponent<Light>();
                    lamp.transform.SetParent(_inner, false);
                    lamp.transform.localPosition = new Vector3(x, y, -3.2f);
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1, 0.94f, 0.85f);
                    lamp.intensity = 2.5f;
                    lamp.range = 7;
                    lamp.shadows = LightShadows.None;
                }
            foreach (SatelliteModel one in _load) one.Root.gameObject.SetActive(false);
            _inner.gameObject.SetActive(false);

            Transform Inside(string name)
            {
                Transform child = _inner!.Find(name);
                return child != null ? child : throw new MissingReferenceException($"The ship's bay has no {name}.");
            }

            Transform Copy(string name, Transform parent)
            {
                Transform piece = Object.Instantiate(paints.Satellites.transform.Find(name), parent);
                piece.name = name;
                piece.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return piece;
            }
        }

        /// <param name="within">Someone is floating in the ship.</param>
        public void Show(CargoBay bay, double time, bool within)
        {
            float door = (float)bay.Door(time);
            bool shows = _inner != null && (within || door > 0);
            _plug.SetActive(!shows);
            _inner?.gameObject.SetActive(shows);
            Swing(door);
            if (!shows) return;
            for (int tray = 0; tray < _trays.Length; tray++) _trays[tray].localPosition = Vector3.back * ((float)CargoBay.TrayReach * Mathf.SmoothStep(0, 1, (float)bay.Tray(tray, time)));
            foreach (var (rod, tray) in _rods) rod.localRotation = Quaternion.Euler(-RodsSwing * Mathf.SmoothStep(0, 1, (float)bay.Rods(tray, time)), 0, 0) * Quaternion.Euler(0, 180, 0);
        }

        /// <summary>Puts every satellite where it is: on its tray, or on its own way round the planet.</summary>
        /// <param name="camera">Where the camera is, and how a place in the world is drawn from there.</param>
        public void ShowLoad(CargoBay bay, double time, Vec3d camera, Func<Vec3d, Vec3d, Vector3> placed)
        {
            if (_inner == null) return;
            for (int item = 0; item < _load.Length; item++)
            {
                if (!bay.Has(item)) continue;
                CargoHold.Item own = CargoHold.Load[item];
                Transform root = _load[item].Root;
                if (root.parent == _trays[own.Tray]) continue;
                root.SetParent(_trays[own.Tray], false);
                root.SetLocalPositionAndRotation(InBay(own.Place), Quaternion.identity);
                root.gameObject.SetActive(true);
                _load[item].Unfold(0);
            }
            foreach (FreeSatellite free in bay.Free)
            {
                SatelliteModel model = _load[free.Item];
                if (model.Root.parent != null) model.Root.SetParent(null, false);
                var (at, attitude) = free.At(time);
                bool shows = time < free.GoneAt && (at - camera).Length < OutOfSight;
                model.Root.gameObject.SetActive(shows);
                if (!shows) continue;
                Quaternion turn = ToUnity.Rotation(attitude) * Quaternion.Euler(0, 180, 0);
                model.Root.SetPositionAndRotation(placed(at, camera) - turn * Vector3.up * (float)SatelliteSpec.Of(free.Kind).Center, turn);
                model.Unfold(free.Unfolded(time));
            }
        }

        /// <summary>From the part's axes in the flight to the bay's own here.</summary>
        public static Vector3 InBay(Vec3d place) => new Vector3(-(float)place.X, (float)place.Y, (float)place.Z);

        /// <summary>A place on a circle round the bay's middle. The angle counts from the middle of the door toward the right.</summary>
        private static Vector3 Spin(float angle, float radius, float height = 0) =>
            new Vector3(radius * Mathf.Sin(angle * Mathf.Deg2Rad), height, -radius * Mathf.Cos(angle * Mathf.Deg2Rad));

        /// <summary>Arms push each half straight out of the hull, and then it rides round it.</summary>
        private void Swing(float open)
        {
            if (open != _door)
            {
                _door = open;
                for (int side = 0; side < 2; side++)
                {
                    var (at, turn) = Half(side);
                    // The skin's model is in the part's axes, which are half a turn from the bay's.
                    _halves[side].SetLocalPositionAndRotation(new Vector3(-at.x, at.y, -at.z), turn);
                }
                foreach (var (arm, car, side, hold, height) in _arms)
                {
                    var (at, turn) = Half(side);
                    int way = side == 0 ? -1 : 1;
                    Vector3 pin = at + turn * Spin(way * hold, Slot, height);
                    float out_ = new Vector2(pin.x, pin.z).magnitude, angle = Mathf.Atan2(pin.x, -pin.z) * Mathf.Rad2Deg;
                    float behind = Mathf.Acos(Mathf.Min(1, (out_ * out_ + Slot * Slot - Arm * Arm) / (2 * out_ * Slot))) * Mathf.Rad2Deg;
                    Vector3 foot = Spin(angle - way * behind, Slot, height), along = pin - foot;
                    arm.SetLocalPositionAndRotation(new Vector3(-foot.x, foot.y, -foot.z), Quaternion.LookRotation(new Vector3(-along.x, 0, -along.z)));
                    car.SetLocalPositionAndRotation(new Vector3(-foot.x, foot.y, -foot.z), Quaternion.LookRotation(new Vector3(-foot.x, 0, -foot.z)));
                }
            }
            if (_inner == null) return;
            for (int side = 0; side < 2; side++)
            {
                var (at, turn) = Half(side);
                _linings[side].SetLocalPositionAndRotation(at, turn);
            }
        }

        private (Vector3 at, Quaternion turn) Half(int side)
        {
            int way = side == 0 ? -1 : 1;
            float out_ = ComesOut * Mathf.SmoothStep(0, 1, _door / OutFirst);
            // Seen from above, the right half goes the way that angles count in Blender, which is backward in Unity.
            Quaternion turn = Quaternion.Euler(0, -way * Slides * Mathf.SmoothStep(0, 1, (_door - OutFirst) / (1 - OutFirst)), 0);
            return (turn * Spin(way * HalfMiddle, out_), turn);
        }
    }
}
