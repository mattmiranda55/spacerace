using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The large ship's cabin, and under it the airlock and the cargo bay with its door.</summary>
    public sealed class DeckRooms : Rooms
    {
        /// <summary>The cabin's floor and railing are solid out to here in its own model. The airlock's has them with a hole for the hatch.</summary>
        private const float FloorHole = 0.81f;
        /// <summary>The bay's round wall, how far from the ship's middle someone is outside, and from where they're back in. The hull is at 4.6.</summary>
        private const float WallFrom = 4.4f, WallTo = 4.62f, OutFrom = 4.75f, InFrom = 4.55f;
        /// <summary>How far the wall is left out to both sides of the middle of the door, in degrees.</summary>
        private const float DoorWide = 36;
        /// <summary>The suit lockers under the deck, and from how close they're in reach.</summary>
        private static readonly Vector3 Lockers = new Vector3(0, 1.25f, -1.45f);
        private const float LockersNear = 1.15f;
        /// <summary>The ship's skin starts this far from its middle, up to this high in the cabin, where the nose begins.</summary>
        private const float SkinFrom = 4.2f, SkinTo = 5;
        /// <summary>The airlock is this big around, and someone's eyes are between these heights when they're all the way in it. Under the last one they're in the bay.</summary>
        private const float LockRadius = 1.25f, LockTop = -0.35f, LockBottom = -2.45f, BayTop = -2.75f;
        /// <summary>From how close a hatch opens for someone, in meters.</summary>
        private const float UpperNear = 2.6f, LowerNear = 2.2f;
        /// <summary>The lower hatch needs this much room round its hinge, for its own size and someone's head, and they wait here while it swings.</summary>
        private const float LowerSwings = 1.62f;
        private static readonly Vector3 Waits = new Vector3(0, -0.9f, -0.35f);
        /// <summary>A hatch is in the way when it's shut, and stands beside the way when it's open.</summary>
        private static readonly Vector3 HatchSize = new Vector3(1.25f, 0.07f, 1.25f);
        /// <summary>From how close someone can get into a jet pack, and where their eyes are in one, from their feet.</summary>
        private const float PackReach = 1.7f;
        private static readonly Vector3 EyesInPack = new Vector3(0, 1.70f, -0.095f);

        private readonly CrewDeckModel _deck;
        private readonly CargoBayModel? _bay;
        private readonly BuiltLaunch _launch;
        private readonly Transform[] _trays = new Transform[CargoHold.Trays];
        private readonly Vector3[] _traysIn = new Vector3[CargoHold.Trays];
        private readonly GameObject[] _load = Array.Empty<GameObject>();
        private readonly Matrix4x4 _inCabin, _toBay;
        /// <summary>Stands in the cargo door for anyone who can't go out.</summary>
        private readonly GameObject? _doorway;
        private readonly GameObject? _upper, _lower;

        /// <param name="bay">Null if there's no way down to one.</param>
        public DeckRooms(CrewDeckModel deck, CargoBayModel? bay, Transform rocket, BuiltLaunch launch) : base(deck.Cabin, rocket)
        {
            (_deck, _bay, _launch) = (deck, bay, launch);
            foreach (MeshFilter filter in deck.Solid.GetComponentsInChildren<MeshFilter>(true)) Add(filter, bay == null ? null : Cut(filter.sharedMesh, point => new Vector2(point.x, point.z).magnitude >= FloorHole, true));
            foreach (MeshFilter filter in deck.Hatch.GetComponentsInChildren<MeshFilter>(true)) Add(filter);
            if (bay != null)
            {
                Matrix4x4 toCabin = deck.Cabin.worldToLocalMatrix;
                _inCabin = toCabin * bay.Inner!.localToWorldMatrix;
                _toBay = _inCabin.inverse;
                MeshFilter walls = Find("Solid");
                Matrix4x4 wallsAt = toCabin * walls.transform.localToWorldMatrix;
                bool InTheDoor(Vector3 point)
                {
                    Vector3 place = wallsAt.MultiplyPoint3x4(point);
                    float out_ = new Vector2(place.x, place.z).magnitude;
                    return out_ > WallFrom && out_ < WallTo && Mathf.Abs(Mathf.Atan2(place.x, -place.z)) * Mathf.Rad2Deg < DoorWide;
                }
                Add(walls, Cut(walls.sharedMesh, InTheDoor, false));
                _doorway = Add(walls, Cut(walls.sharedMesh, InTheDoor, true));
                AirlockModel room = deck.Airlock!;
                Add(room.Solid.GetComponent<MeshFilter>());
                (_upper, _lower) = (Block("Upper hatch", Vector3.zero, HatchSize), Block("Lower hatch", Vector3.zero, HatchSize));
                foreach (GameObject hatch in new[] { _upper, _lower }) hatch.GetComponent<BoxCollider>().center = new Vector3(0, 0, -0.74f);
                for (int tray = 0; tray < _trays.Length; tray++)
                {
                    _trays[tray] = Put($"Tray {tray + 1}", _inCabin.MultiplyPoint3x4(Vector3.up * (float)(CargoHold.LowestTray + CargoHold.TraysApart * tray)), _inCabin.rotation).transform;
                    _trays[tray].gameObject.AddComponent<MeshCollider>().sharedMesh = Find("Tray solid").sharedMesh;
                    _traysIn[tray] = _trays[tray].localPosition;
                }
                _load = new GameObject[CargoHold.Load.Count];
                for (int item = 0; item < _load.Length; item++)
                {
                    CargoHold.Item own = CargoHold.Load[item];
                    bool survey = own.Kind == SatelliteKind.Survey;
                    Vector3 size = survey ? new Vector3(1.5f, 2.6f, 1.25f) : new Vector3(2.7f, (float)CargoHold.PlateStep, 1.9f);
                    _load[item] = Block(own.Kind.ToString(), CargoBayModel.InBay(own.Place) - Vector3.up * (float)(CargoHold.LowestTray + CargoHold.TraysApart * own.Tray) + Vector3.up * (survey ? size.y / 2 : 0.05f), size);
                    _load[item].transform.SetParent(_trays[own.Tray], false);
                }
            }
            Physics.SyncTransforms();

            MeshFilter Find(string name) => bay!.Inner!.Find(name).GetComponent<MeshFilter>();
        }

        public override Vector3 GetsUp(Vector3 eyes) => eyes + new Vector3(0, 0.45f, 0.35f);
        public override bool AtLockers(Vector3 at) => _bay != null && Vector3.Distance(at, Lockers) < LockersNear;
        /// <summary>Inside the skin, anywhere from under the bay to the top of the cabin's round wall.</summary>
        protected override bool IsWithin(Vector3 place) => FromMiddle(place) < SkinFrom && place.y < SkinTo && _toBay.MultiplyPoint3x4(place).y > -0.5f;
        protected override IEnumerable<MeshFilter> Doors => _bay!.Halves.SelectMany(half => half.GetComponentsInChildren<MeshFilter>());

        private static float FromMiddle(Vector3 at) => new Vector2(at.x, at.z).magnitude;
        /// <summary>Between the bay's floor and its roof, whether they're in it or right outside.</summary>
        private bool BesideTheBay(Vector3 at) => _bay != null && _toBay.MultiplyPoint3x4(at).y is > 0 and < 12.6f;
        public override bool Leaves(Vector3 at) => FromMiddle(at) > OutFrom && BesideTheBay(at);
        public override bool Returns(Vector3 at) => FromMiddle(at) < InFrom && BesideTheBay(at);
        public override float Indoors(Vector3 at) => _bay == null ? 1 : Mathf.InverseLerp(OutFrom, 3.4f, FromMiddle(at));
        /// <summary>To the middle of the cargo door.</summary>
        public override double ToDoor(Vector3 at) => (_toBay.MultiplyPoint3x4(at) - new Vector3(0, 5.7f, -4.6f)).magnitude;

        /// <summary>They're all the way in the airlock.</summary>
        public bool InAirlock(Vector3 at) => _bay != null && FromMiddle(at) < LockRadius && at.y < LockTop && at.y > LockBottom;

        public override void Follow(Afloat who, bool mayLeave)
        {
            if (_bay == null) return;
            for (int tray = 0; tray < _trays.Length; tray++) _trays[tray].localPosition = _traysIn[tray] + _inCabin.MultiplyVector(_bay.Tray(tray).localPosition);
            for (int item = 0; item < _load.Length; item++) _load[item].SetActive(_launch.Cargo!.Has(item));
            _doorway!.SetActive(!who.Out && !(who.Suited && mayLeave));

            Airlock room = _launch.Airlock!;
            AirlockModel model = _deck.Airlock!;
            Vector3 at = who.At;
            bool beyond = who.Flies || at.y < BayTop;
            if (beyond) room.Empties = true;
            else if (!InAirlock(at) && at.y > LockTop) room.Empties = false;
            room.NearUpper = !beyond && at.magnitude < UpperNear;
            // Nobody fits through it with a jet pack on.
            room.NearLower = who.Pack < 0 && at.y < LockTop && Vector3.Distance(at, model.Lower.localPosition - new Vector3(0, 0, 0.74f)) < LowerNear;
            room.LowerClear = !InTheSwing(at);
            Stand(_upper!, model.Upper, room.Upper);
            Stand(_lower!, model.Lower, room.Lower);
            Sync();
        }

        /// <summary>A hatch on its way pushes nobody around. It's solid again once it's there.</summary>
        private static void Stand(GameObject solid, Transform drawn, double open)
        {
            solid.SetActive(open < 0.05 || open == 1);
            if (solid.activeSelf) solid.transform.SetPositionAndRotation(drawn.localPosition, drawn.localRotation);
        }

        private bool InTheSwing(Vector3 at)
        {
            Vector3 hinge = _deck.Airlock!.Lower.localPosition;
            return at.y > hinge.y - 0.35f && at.y < 0 && FromMiddle(at) < LockRadius && new Vector2(at.y - hinge.y, at.z - hinge.z).magnitude < LowerSwings;
        }

        public override Vector3 OutOfTheWay(Vector3 at) => _bay != null && _launch.Airlock!.LowerMoves && InTheSwing(at) ? (Waits - at).normalized : Vector3.zero;

        public override (Vector3 at, Vector3 ahead) Hanger(int pack) => (AirlockModel.Hangers[pack] + EyesInPack, Vector3.back);

        public override int PackNear(Vector3 at)
        {
            if (_bay == null || at.y > BayTop) return -1;
            int near = -1;
            float best = PackReach;
            for (int i = 0; i < AirlockModel.Hangers.Length; i++)
            {
                float far = Vector3.Distance(at, Hanger(i).at);
                if (far < best) (best, near) = (far, i);
            }
            return near;
        }

        /// <summary>The hatches shut behind them.</summary>
        public override void Dispose()
        {
            _launch.Airlock?.LeaveAlone();
            base.Dispose();
        }
    }
}
