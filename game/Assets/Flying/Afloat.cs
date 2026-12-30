using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.SceneManagement;
using Touch = SpaceRace.Flight.Touch;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Someone out of their seat in the large ship, floating around the cabin and through the lid in its floor into the cargo bay. Places are the cabin's own.
    /// What they can bump into is a copy of the ship that never moves, in physics of its own.
    /// </summary>
    public sealed class Afloat : IRoom, IDisposable
    {
        /// <summary>The cabin's floor and railing are solid out to here in its own model. The cargo bay's has them with a hole for the lid.</summary>
        private const float FloorHole = 0.81f;
        /// <summary>The lid opens for anyone this close, in meters, and takes this long.</summary>
        private const float LidNear = 1.7f, LidTakes = 0.8f, LidRadius = 0.56f;
        private const float LooksUp = 88 * Mathf.Deg2Rad;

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
        private float _open;

        public Floater Floater { get; }
        /// <summary>Which way they look, in radians: to the right of the way from the windows into the cabin, and up.</summary>
        public float Turn, Up;

        /// <param name="bay">Null if there's no way down to one.</param>
        public Afloat(CrewDeckModel deck, CargoBayModel? bay, Vector3 at, Vector3 looks)
        {
            (_deck, _bay) = (deck, bay);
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
                Add(Find("Solid"), toCabin, 0);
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
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 at = toCabin * filter.transform.localToWorldMatrix;
            if (hole > 0)
            {
                Vector3[] points = mesh.vertices;
                int[] corners = mesh.triangles;
                var left = new List<int>();
                for (int i = 0; i < corners.Length; i += 3)
                {
                    bool far = true;
                    for (int k = 0; k < 3; k++) far &= new Vector2(points[corners[i + k]].x, points[corners[i + k]].z).magnitude >= hole;
                    if (far) left.AddRange(new[] { corners[i], corners[i + 1], corners[i + 2] });
                }
                mesh = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat, vertices = points };
                mesh.SetTriangles(left, 0);
            }
            Put(filter.name, at.GetPosition(), at.rotation).AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <param name="wanted">To the right, up and ahead of where they look, up to one long.</param>
        public void Move(CargoBay? cargo, double time, Vector3 wanted, float seconds)
        {
            Vector3 middle = At;
            if (_bay != null && cargo != null)
            {
                for (int tray = 0; tray < _trays.Length; tray++) _trays[tray].localPosition = _traysIn[tray] + _inCabin.MultiplyVector(_bay.Tray(tray).localPosition);
                for (int item = 0; item < _load.Length; item++) _load[item].SetActive(cargo.Has(item));
                _open = Mathf.MoveTowards(_open, middle.magnitude < LidNear ? 1 : 0, seconds / LidTakes);
                _deck.OpenLid(_open);
                _lid!.SetActive(_open < 0.9f);
                Physics.SyncTransforms();
            }
            Wanted = wanted;
            Vector3 way = Quaternion.Euler(0, Turn * Mathf.Rad2Deg, 0) * (Quaternion.Euler(-Up * Mathf.Rad2Deg, 0, 0) * Vector3.forward * wanted.z + Vector3.right * wanted.x) + Vector3.up * wanted.y;
            Floater.Advance(seconds, Of(Vector3.ClampMagnitude(way, 1)));
        }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Look(Vector2 looked)
        {
            Turn += looked.x;
            Up = Mathf.Clamp(Up + looked.y, -LooksUp, LooksUp);
        }

        /// <summary>Where they're pulling themselves, the way it was asked for.</summary>
        public Vector3 Wanted { get; private set; }
        public Vector3 At => Of(Floater.Middle);
        public Vector3 Velocity => Of(Floater.Velocity);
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
            if (_bay != null) _deck.OpenLid(0);
            SceneManager.UnloadSceneAsync(_scene);
        }

        private static Vector3 Of(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        private static Vec3d Of(Vector3 v) => new Vec3d(v.x, v.y, v.z);
    }
}
