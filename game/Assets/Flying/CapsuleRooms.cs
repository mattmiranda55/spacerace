using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>The small capsule's cabin, and the way out through its nose.</summary>
    public sealed class CapsuleRooms : Rooms
    {
        /// <summary>The way out is this big around, and from these heights on someone is outside, or in again.</summary>
        private const float WayRadius = 0.5f, OutFrom = 4.0f, InFrom = 3.75f, Top = 3.7f;
        /// <summary>The spacewalk suits hang by the side hatch, and are in reach from this close.</summary>
        private static readonly Vector3 Lockers = new Vector3(0, 1.0f, -1.15f);
        private const float LockersNear = 0.62f;
        /// <summary>Under the hatch in the ceiling nobody is in its way as long as their eyes are lower than this, and they wait here while it swings.</summary>
        private const float SwingsAbove = 1.38f, SwingsBelow = 2.7f;
        private static readonly Vector3 Waits = new Vector3(-0.35f, 1.25f, -0.75f);

        private readonly CapsuleModel _capsule;
        private readonly NoseHatch _nose;
        private readonly GameObject _hatch;
        private readonly Vector3 _hatchAt;
        private readonly StationModel? _station;
        private readonly Dock? _dock;
        /// <summary>What's solid in the station, from when they first float around while the capsule is docked, and its shut hatch.</summary>
        private GameObject? _walls, _stationHatch;

        public CapsuleRooms(CapsuleModel capsule, Transform rocket, NoseHatch nose, StationModel? station, Dock? dock) : base(capsule.Cabin, rocket)
        {
            (_capsule, _nose, _station, _dock) = (capsule, nose, station, dock);
            Add(capsule.Solid.GetComponent<MeshFilter>());
            _hatch = Add(capsule.HatchSolid.GetComponent<MeshFilter>());
            _hatchAt = capsule.HatchSolid.localPosition;
            Physics.SyncTransforms();
        }

        public override float SeatReach => 1.7f;
        /// <summary>Over the seats' feet, where there's room.</summary>
        public override Vector3 GetsUp(Vector3 eyes) => new Vector3(-0.2f, 1.5f, -0.6f);
        public override bool AtLockers(Vector3 at) => Vector3.Distance(at, Lockers) < LockersNear;
        /// <summary>The way through the nose is drawn a little narrower than it's solid.</summary>
        protected override bool IsWithin(Vector3 place) => new Vector2(place.x, place.z).magnitude < WayRadius && place.y > 1.5f;
        protected override IEnumerable<MeshFilter> Doors => new[] { _capsule.Cap };

        public override bool Leaves(Vector3 at) => !Docked && at.y > OutFrom;
        public override bool Returns(Vector3 at) => at.y < InFrom && at.y > 0 && new Vector2(at.x, at.z).magnitude < WayRadius;
        public override float Indoors(Vector3 at) => new Vector2(at.x, at.z).magnitude > 2.3f ? 0 : Docked ? 1 : Mathf.InverseLerp(Top, 2.4f, at.y);
        private bool Docked => _dock is { IsDocked: true };
        /// <summary>They're in the station's room once they're this far up, and out of it again below that.</summary>
        private const float RoomFrom = 7.4f, NeckFrom = 6.8f;
        public bool InStation { get; private set; }
        private Quaternion _upright = Quaternion.identity;
        public override Quaternion Upright(Vector3 at)
        {
            bool now = _station != null && Docked && at.y > (InStation ? NeckFrom : RoomFrom);
            if (now && !InStation) _upright = Quaternion.LookRotation(Cabin.InverseTransformDirection(_station!.Root.up), Cabin.InverseTransformDirection(_station.Up));
            InStation = now;
            return now ? _upright : Quaternion.identity;
        }

        private void SeeToStation()
        {
            if (_station == null) return;
            if (Docked && _walls == null)
            {
                _walls = Add(_station.Walls);
                Matrix4x4 at = Cabin.worldToLocalMatrix * _station.Root.localToWorldMatrix;
                _stationHatch = Block("Station hatch", at.MultiplyPoint3x4(StationModel.Hatch), new Vector3(1.3f, 0.1f, 1.3f));
            }
            if (_walls == null) return;
            _walls.SetActive(Docked);
            _stationHatch!.SetActive(Docked && !_nose.IsOpen);
        }
        public override double ToDoor(Vector3 at) => Vector3.Distance(at, new Vector3(0, Top, 0));

        public override void Follow(Afloat who, bool mayLeave)
        {
            _nose.Clear = !InTheSwing(who.At);
            SeeToStation();
            // On its way it pushes nobody around.
            _hatch.SetActive(_nose.Hatch < 0.05 || _nose.IsOpen);
            Transform drawn = _capsule.CeilingHatch;
            // The two hang from the same place.
            _hatch.transform.SetPositionAndRotation(_nose.IsOpen ? drawn.localPosition : _hatchAt, _nose.IsOpen ? drawn.localRotation : Quaternion.identity);
            Sync();
        }

        private static bool InTheSwing(Vector3 at) => at.y > SwingsAbove && at.y < SwingsBelow;
        public override Vector3 OutOfTheWay(Vector3 at) => _nose.Moves && InTheSwing(at) ? (Waits - at).normalized : Vector3.zero;

        public override void Dispose()
        {
            _nose.Clear = true;
            base.Dispose();
        }
    }
}
