using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.SceneManagement;
using Touch = SpaceRace.Flight.Touch;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Someone out of their seat in the large ship, floating around the cabin and through the lid in its floor into the cargo bay, and in the spacewalk suit
    /// out through the bay's open door. Places are the cabin's own.
    /// What they can bump into is a copy of the ship that never moves, in physics of its own.
    /// </summary>
    public sealed class Afloat : IRoom, IDisposable
    {
        /// <summary>The cabin's floor and railing are solid out to here in its own model. The cargo bay's has them with a hole for the lid.</summary>
        private const float FloorHole = 0.81f;
        /// <summary>The lid opens for anyone this close, in meters, and takes this long.</summary>
        private const float LidNear = 1.7f, LidTakes = 0.8f, LidRadius = 0.56f;
        private const float LooksUp = 88 * Mathf.Deg2Rad;
        /// <summary>The bay's round wall, how far from the ship's middle someone is outside, and from where they're back in. The hull is at 4.6.</summary>
        private const float WallFrom = 4.4f, WallTo = 4.62f, OutFrom = 4.75f, InFrom = 4.55f;
        /// <summary>How far the wall is left out to both sides of the middle of the door, in degrees.</summary>
        private const float DoorWide = 36;
        /// <summary>The suit lockers under the deck, and from how close they're in reach.</summary>
        private static readonly Vector3 Lockers = new Vector3(0, 1.25f, -1.45f);
        private const float LockersNear = 1.15f;
        /// <summary>The ship's skin starts this far from its middle, up to this high in the cabin, where the nose begins.</summary>
        private const float SkinFrom = 4.2f, SkinTo = 5;
        /// <summary>How fast the ship fills up the jet pack of someone inside, in kg/s.</summary>
        private const double Fills = 1;

        private readonly CrewDeckModel _deck;
        private readonly CargoBayModel? _bay;
        private readonly PhysicsScene _physics;
        private readonly Scene _scene;
        private readonly SphereCollider _person;
        private readonly Collider[] _near = new Collider[16];
        private readonly Transform[] _trays = new Transform[CargoHold.Trays];
        private readonly Vector3[] _traysIn = new Vector3[CargoHold.Trays];
        private readonly GameObject[] _load = Array.Empty<GameObject>();
        private readonly GameObject? _lid;
        private readonly Matrix4x4 _inCabin;
        /// <summary>From the rocket's own model to the cabin.</summary>
        private readonly Matrix4x4 _fromRocket, _toRocket;
        /// <summary>Stands in the cargo door for anyone who can't go out.</summary>
        private readonly GameObject? _doorway;
        private readonly Hull _hull;
        private readonly List<(Transform solid, Transform drawn)> _doors = new List<(Transform, Transform)>();
        private float _open;
        private BuiltLaunch? _launch;
        private double _gas = Spacewalker.FullTank;
        private Vector3 _outAt, _outVelocity;

        public Floater Floater { get; private set; }
        /// <summary>They wear the spacewalk suit, so they can go outside.</summary>
        public bool Suited { get; private set; }
        /// <summary>Which way they look, in radians: to the right of the way from the windows into the cabin, and up.</summary>
        public float Turn, Up;

        /// <param name="bay">Null if there's no way down to one.</param>
        public Afloat(CrewDeckModel deck, CargoBayModel? bay, Transform rocket, Vector3 at, Vector3 looks)
        {
            (_deck, _bay) = (deck, bay);
            _fromRocket = deck.Cabin.worldToLocalMatrix * rocket.localToWorldMatrix;
            _toRocket = _fromRocket.inverse;
            _hull = new Hull(this);
            _scene = SceneManager.CreateScene("Ship", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            _physics = _scene.GetPhysicsScene();
            _person = Put("Person", Vector3.down * 1_000, Quaternion.identity).AddComponent<SphereCollider>();
            _person.radius = (float)Floater.Radius;
            foreach (MeshFilter filter in deck.Solid.GetComponentsInChildren<MeshFilter>(true)) Add(filter, deck.Cabin.worldToLocalMatrix, bay == null ? 0 : FloorHole);
            foreach (MeshFilter filter in deck.Hatch.GetComponentsInChildren<MeshFilter>(true)) Add(filter, deck.Cabin.worldToLocalMatrix, 0);
            if (bay != null)
            {
                _inCabin = deck.Cabin.worldToLocalMatrix * bay.Inner!.localToWorldMatrix;
                Matrix4x4 toCabin = deck.Cabin.worldToLocalMatrix;
                MeshFilter walls = Find("Solid");
                Matrix4x4 wallsAt = toCabin * walls.transform.localToWorldMatrix;
                bool InTheDoor(Vector3 point)
                {
                    Vector3 place = wallsAt.MultiplyPoint3x4(point);
                    float out_ = new Vector2(place.x, place.z).magnitude;
                    return out_ > WallFrom && out_ < WallTo && Mathf.Abs(Mathf.Atan2(place.x, -place.z)) * Mathf.Rad2Deg < DoorWide;
                }
                Add(walls, toCabin, Cut(walls.sharedMesh, InTheDoor, false));
                _doorway = Add(walls, toCabin, Cut(walls.sharedMesh, InTheDoor, true));
                Add(Find("Way solid"), toCabin, 0);
                _lid = Block("Lid", new Vector3(0, -0.03f, 0), new Vector3(2 * LidRadius, 0.06f, 2 * LidRadius));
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
            (Turn, Up) = (Mathf.Atan2(looks.x, looks.z), Mathf.Asin(Mathf.Clamp(looks.y, -1, 1)));
            Physics.SyncTransforms();
            Floater = new Floater(this, Of(at));

            MeshFilter Find(string name) => bay!.Inner!.Find(name).GetComponent<MeshFilter>();
        }

        private GameObject Put(string name, Vector3 at, Quaternion turn)
        {
            var thing = new GameObject(name);
            SceneManager.MoveGameObjectToScene(thing, _scene);
            thing.transform.SetPositionAndRotation(at, turn);
            return thing;
        }

        private GameObject Block(string name, Vector3 at, Vector3 size)
        {
            GameObject block = Put(name, at, Quaternion.identity);
            block.AddComponent<BoxCollider>().size = size;
            return block;
        }

        /// <param name="hole">Leaves out everything that reaches in closer to the middle than this.</param>
        private void Add(MeshFilter filter, Matrix4x4 toCabin, float hole)
        {
            Add(filter, toCabin, hole > 0 ? Cut(filter.sharedMesh, point => new Vector2(point.x, point.z).magnitude >= hole, true) : filter.sharedMesh);
        }

        private GameObject Add(MeshFilter filter, Matrix4x4 toCabin, Mesh mesh)
        {
            Matrix4x4 at = toCabin * filter.transform.localToWorldMatrix;
            GameObject thing = Put(filter.name, at.GetPosition(), at.rotation);
            thing.transform.localScale = at.lossyScale;
            thing.AddComponent<MeshCollider>().sharedMesh = mesh;
            return thing;
        }

        /// <summary>The triangles that are in some place, or all the others.</summary>
        /// <param name="needs">How many of its corners have to be there.</param>
        private static Mesh Cut(Mesh mesh, Func<Vector3, bool> there, bool keeps, int needs = 3)
        {
            bool[] are = Array.ConvertAll(mesh.vertices, point => there(point));
            int[] corners = mesh.triangles;
            var left = new List<int>();
            for (int i = 0; i < corners.Length; i += 3)
                if (((are[corners[i]] ? 1 : 0) + (are[corners[i + 1]] ? 1 : 0) + (are[corners[i + 2]] ? 1 : 0) >= needs) == keeps) left.AddRange(new[] { corners[i], corners[i + 1], corners[i + 2] });
            var cut = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat, vertices = mesh.vertices };
            cut.SetTriangles(left, 0);
            return cut;
        }

        /// <summary>The suit lockers are close enough to change at.</summary>
        public bool AtLockers => !Out && _bay != null && Vector3.Distance(At, Lockers) < LockersNear;

        /// <summary>They changed into the spacewalk suit, or out of it.</summary>
        /// <param name="outside">The ship's outside, for them to bump into.</param>
        public void Wear(bool spacewalkSuit, IEnumerable<MeshFilter> outside)
        {
            Suited = spacewalkSuit;
            if (!Suited || _doors.Count > 0) return;
            Matrix4x4 toCabin = _deck.Cabin.worldToLocalMatrix;
            foreach (MeshFilter filter in outside)
            {
                Matrix4x4 at = toCabin * filter.transform.localToWorldMatrix;
                // The parts have ends that would shut the way between the cabin and the bay.
                Add(filter, toCabin, Cut(filter.sharedMesh, point => IsWithin(at.MultiplyPoint3x4(point)), false, 1));
            }
            foreach (Transform half in _bay!.Halves)
                foreach (MeshFilter filter in half.GetComponentsInChildren<MeshFilter>()) _doors.Add((Add(filter, toCabin, filter.sharedMesh).transform, filter.transform));
            Physics.SyncTransforms();
        }

        /// <summary>Inside the skin, anywhere from under the bay to the top of the cabin's round wall. The rooms have shapes of their own there.</summary>
        private bool IsWithin(Vector3 place) => new Vector2(place.x, place.z).magnitude < SkinFrom && place.y < SkinTo && _inCabin.inverse.MultiplyPoint3x4(place).y > -0.5f;

        /// <summary>They're outside the ship.</summary>
        public bool Out => _launch != null;
        /// <summary>Their jet pack, while they're outside.</summary>
        public Spacewalker? Walker => _launch?.Outside;
        /// <summary>They hold on to something, or could.</summary>
        public bool Holds => !Out && Floater.Holds;
        /// <summary>1 where the lamps inside reach them, and 0 out in space.</summary>
        public float Indoors => _bay == null ? 1 : Mathf.InverseLerp(OutFrom, 3.4f, new Vector2(At.x, At.z).magnitude);

        /// <param name="part">How far the picture is from the last step of the flight but one to the last.</param>
        /// <param name="mayLeave">The cargo door is open and stays that way.</param>
        /// <param name="wanted">To the right, up and ahead of where they look, up to one long.</param>
        public void Move(BuiltLaunch launch, double time, double part, bool mayLeave, Vector3 wanted, float seconds)
        {
            CargoBay? cargo = launch.Cargo;
            if (Out) ReadWalker(part);
            Vector3 middle = At;
            if (_bay != null && cargo != null)
            {
                for (int tray = 0; tray < _trays.Length; tray++) _trays[tray].localPosition = _traysIn[tray] + _inCabin.MultiplyVector(_bay.Tray(tray).localPosition);
                for (int item = 0; item < _load.Length; item++) _load[item].SetActive(cargo.Has(item));
                _open = Mathf.MoveTowards(_open, middle.magnitude < LidNear ? 1 : 0, seconds / LidTakes);
                _deck.OpenLid(_open);
                _lid!.SetActive(_open < 0.9f);
                _doorway!.SetActive(!Out && !(Suited && mayLeave));
                foreach (var (solid, drawn) in _doors)
                {
                    Matrix4x4 at = _deck.Cabin.worldToLocalMatrix * drawn.localToWorldMatrix;
                    // Moving one that stands still would cost as much as one that moves.
                    if ((solid.localPosition - at.GetPosition()).sqrMagnitude > 1e-6f) solid.SetLocalPositionAndRotation(at.GetPosition(), at.rotation);
                }
                Physics.SyncTransforms();
            }
            Wanted = wanted;
            Vector3 way = Quaternion.Euler(0, Turn * Mathf.Rad2Deg, 0) * (Quaternion.Euler(-Up * Mathf.Rad2Deg, 0, 0) * Vector3.forward * wanted.z + Vector3.right * wanted.x) + Vector3.up * wanted.y;
            way = Vector3.ClampMagnitude(way, 1);
            float from = new Vector2(middle.x, middle.z).magnitude;
            if (Out)
            {
                Walker!.Wanted = ToUnity.Back(_toRocket.MultiplyVector(way));
                if (from < InFrom && InTheBay(middle)) ComeIn();
                return;
            }
            _gas = Math.Min(_gas + Fills * seconds, Spacewalker.FullTank);
            Floater.Advance(seconds, Of(way));
            if (Suited && mayLeave && new Vector2(At.x, At.z).magnitude > OutFrom && InTheBay(At)) GoOut(launch);
        }

        /// <summary>Between the bay's floor and its roof, whether they're in it or right outside.</summary>
        private bool InTheBay(Vector3 at) => _inCabin.inverse.MultiplyPoint3x4(at).y is > 0 and < 12.6f;

        /// <summary>How far they are from the middle of the cargo door, in meters.</summary>
        public double ToDoor => (_inCabin.inverse.MultiplyPoint3x4(At) - new Vector3(0, 5.7f, -4.6f)).magnitude;

        /// <summary>From here on they're on their own way round the planet.</summary>
        private void GoOut(BuiltLaunch launch)
        {
            Vec3d place = ToUnity.Back(_toRocket.MultiplyPoint3x4(At)), drift = ToUnity.Back(_toRocket.MultiplyVector(Velocity));
            launch.Outside = new Spacewalker(launch.Rocket, _hull, place, drift, _gas) { Assist = Settings.Assist.On };
            _launch = launch;
            ReadWalker(1);
        }

        private void ComeIn()
        {
            _gas = Walker!.Gas;
            _launch!.Outside = null;
            _launch = null;
            Floater = new Floater(this, Of(_outAt), Of(_outVelocity));
        }

        private void ReadWalker(double part)
        {
            _outAt = _fromRocket.MultiplyPoint3x4(ToUnity.Vector(Walker!.At(part)));
            _outVelocity = _fromRocket.MultiplyVector(ToUnity.Vector(Walker.Drift));
        }

        /// <summary>The same things to bump into, along the rocket's own axes.</summary>
        private sealed class Hull : IRoom
        {
            private readonly Afloat _of;
            public Hull(Afloat of) { _of = of; }

            private Vec3d In(Vec3d place) => Of(_of._fromRocket.MultiplyPoint3x4(ToUnity.Vector(place)));
            private Vec3d Along(Vec3d way) => Of(_of._fromRocket.MultiplyVector(ToUnity.Vector(way)));
            private Vec3d Back(Vec3d way) => ToUnity.Back(_of._toRocket.MultiplyVector(Afloat.Of(way)));

            public Touch? Sweep(Vec3d middle, Vec3d direction, double distance) => _of.Sweep(In(middle), Along(direction), distance) is Touch touch ? new Touch(touch.Distance, Back(touch.Normal)) : (Touch?)null;
            public Vec3d WayOut(Vec3d middle) => Back(_of.WayOut(In(middle)));
            public bool InReach(Vec3d middle, double reach) => _of.InReach(In(middle), reach);
        }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Look(Vector2 looked)
        {
            Turn += looked.x;
            Up = Mathf.Clamp(Up + looked.y, -LooksUp, LooksUp);
        }

        /// <summary>Where they're pulling themselves, the way it was asked for.</summary>
        public Vector3 Wanted { get; private set; }
        public Vector3 At => Out ? _outAt : Of(Floater.Middle);
        public Vector3 Velocity => Out ? _outVelocity : Of(Floater.Velocity);
        public Quaternion Looks => Quaternion.Euler(-Up * Mathf.Rad2Deg, Turn * Mathf.Rad2Deg, 0);

        public Touch? Sweep(Vec3d middle, Vec3d direction, double distance) =>
            _physics.SphereCast(Of(middle), (float)Floater.Radius, Of(direction), out RaycastHit hit, (float)distance) ? new Touch(hit.distance, Of(hit.normal)) : (Touch?)null;

        public Vec3d WayOut(Vec3d middle)
        {
            int count = _physics.OverlapSphere(Of(middle), (float)Floater.Radius, _near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Vector3 total = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Transform other = _near[i].transform;
                if (Physics.ComputePenetration(_person, Of(middle) + total, Quaternion.identity, _near[i], other.position, other.rotation, out Vector3 way, out float far)) total += way * far;
            }
            return Of(total);
        }

        /// <summary>How far something this thick gets from their eyes before it touches anything, up to a distance.</summary>
        public float Room(Vector3 way, float radius, float far) => _physics.SphereCast(At, radius, way, out RaycastHit hit, far) ? hit.distance : far;

        /// <summary>What a hand finds that way.</summary>
        /// <param name="outward">The way its surface faces.</param>
        public bool Feel(Vector3 from, Vector3 way, float far, out Vector3 at, out Vector3 outward)
        {
            bool found = _physics.Raycast(from, way, out RaycastHit hit, far);
            (at, outward) = (hit.point, hit.normal);
            return found;
        }

        public bool InReach(Vec3d middle, double reach) => _physics.OverlapSphere(Of(middle), (float)reach, _near, Physics.AllLayers, QueryTriggerInteraction.Ignore) > 0;

        /// <summary>The lid shuts behind them.</summary>
        public void Dispose()
        {
            if (_launch != null) _launch.Outside = null;
            if (_bay != null) _deck.OpenLid(0);
            SceneManager.UnloadSceneAsync(_scene);
        }

        private static Vector3 Of(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        private static Vec3d Of(Vector3 v) => new Vec3d(v.x, v.y, v.z);
    }
}
