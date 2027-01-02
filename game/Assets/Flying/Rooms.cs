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
    /// Everything that someone afloat in or next to a ship can bump into: a copy of the ship that never moves, in physics of its own. Places are the cabin's own.
    /// </summary>
    public abstract class Rooms : IRoom, IDisposable
    {
        protected readonly Transform Cabin;
        /// <summary>From the rocket's own model to the cabin, and back.</summary>
        public readonly Matrix4x4 FromRocket, ToRocket;
        private readonly PhysicsScene _physics;
        private readonly Scene _scene;
        private readonly SphereCollider _person;
        private readonly Collider[] _near = new Collider[16];
        /// <summary>What moves, and what's drawn for it.</summary>
        private readonly List<(Transform solid, Transform drawn)> _moving = new List<(Transform, Transform)>();
        private bool _hasOutside;

        protected Rooms(Transform cabin, Transform rocket)
        {
            Cabin = cabin;
            FromRocket = cabin.worldToLocalMatrix * rocket.localToWorldMatrix;
            ToRocket = FromRocket.inverse;
            _scene = SceneManager.CreateScene("Ship", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            _physics = _scene.GetPhysicsScene();
            _person = Put("Person", Vector3.down * 1_000, Quaternion.identity).AddComponent<SphereCollider>();
            Radius = (float)Floater.Radius;
        }

        /// <summary>How big around they are, in meters. A jet pack makes them bigger.</summary>
        public float Radius { get => _person.radius; set => _person.radius = value; }

        /// <summary>From how far they can get back into the seat, in meters.</summary>
        public virtual float SeatReach => 1.5f;
        /// <summary>Where they float when they've just got up.</summary>
        /// <param name="eyes">Where their eyes were in the seat.</param>
        public abstract Vector3 GetsUp(Vector3 eyes);
        /// <summary>The other suit is in reach.</summary>
        public abstract bool AtLockers(Vector3 at);
        /// <summary>From here they're outside the ship, and from here they're in it again.</summary>
        public abstract bool Leaves(Vector3 at);
        public abstract bool Returns(Vector3 at);
        /// <summary>Which way is up for someone there, as a turn from the cabin's own.</summary>
        public virtual Quaternion Upright(Vector3 at) => Quaternion.identity;
        /// <summary>1 where the lamps inside reach, and 0 out in space.</summary>
        public abstract float Indoors(Vector3 at);
        /// <summary>How far it is to the way in, in meters.</summary>
        public abstract double ToDoor(Vector3 at);
        /// <summary>Moves what moves in the ship, and opens what opens for them.</summary>
        /// <param name="mayLeave">The way out is open and stays that way.</param>
        public abstract void Follow(Afloat who, bool mayLeave);
        /// <summary>Where they pull themselves to get out of the way of a hatch, or zero.</summary>
        public virtual Vector3 OutOfTheWay(Vector3 at) => Vector3.zero;
        /// <summary>The jet pack that hangs in reach, or -1, and where someone's eyes are who hangs in one of them and which way they look.</summary>
        public virtual int PackNear(Vector3 at) => -1;
        public virtual (Vector3 at, Vector3 ahead) Hanger(int pack) => throw new InvalidOperationException("No jet packs hang here.");
        /// <summary>Where someone is who works a robot arm, in the cabin's axes: their eyes, how they're turned with their head up and their face to the controls, and what each hand holds.</summary>
        public sealed class Console
        {
            public Vector3 Eyes, Left, Right;
            public Quaternion Stands;
            public Vector3 Up => Stands * Vector3.up;
        }

        /// <summary>The controls that are in reach, or null.</summary>
        public virtual Console? ControlsNear(Vector3 at) => null;
        /// <summary>There are things to hold on to all over the outside.</summary>
        public virtual bool HasHandholds => false;
        /// <summary>They change from one suit into the other here.</summary>
        public virtual void ChangesSuit(Vector3 at) { }
        protected virtual IEnumerable<MeshFilter> Doors => Array.Empty<MeshFilter>();
        /// <summary>Whether a point of the ship's outside is where a room is. The rooms have shapes of their own.</summary>
        protected abstract bool IsWithin(Vector3 place);

        /// <summary>Puts in the ship's outside, once.</summary>
        public virtual void AddOutside(IEnumerable<MeshFilter> outside)
        {
            if (_hasOutside) return;
            _hasOutside = true;
            Matrix4x4 toCabin = Cabin.worldToLocalMatrix;
            foreach (MeshFilter filter in outside)
            {
                Matrix4x4 at = toCabin * filter.transform.localToWorldMatrix;
                Add(filter, Cut(filter.sharedMesh, point => IsWithin(at.MultiplyPoint3x4(point)), false, 1));
            }
            foreach (MeshFilter filter in Doors) _moving.Add((Add(filter, filter.sharedMesh).transform, filter.transform));
            Physics.SyncTransforms();
        }

        /// <summary>Puts everything that moves where it's drawn.</summary>
        protected void Sync()
        {
            Matrix4x4 toCabin = Cabin.worldToLocalMatrix;
            foreach (var (solid, drawn) in _moving)
            {
                Matrix4x4 at = toCabin * drawn.localToWorldMatrix;
                // Moving one that stands still would cost as much as one that moves.
                if ((solid.localPosition - at.GetPosition()).sqrMagnitude > 1e-6f || Quaternion.Angle(solid.localRotation, at.rotation) > 0.05f) solid.SetLocalPositionAndRotation(at.GetPosition(), at.rotation);
            }
            Physics.SyncTransforms();
        }

        protected GameObject Put(string name, Vector3 at, Quaternion turn)
        {
            var thing = new GameObject(name);
            SceneManager.MoveGameObjectToScene(thing, _scene);
            thing.transform.SetPositionAndRotation(at, turn);
            return thing;
        }

        protected GameObject Block(string name, Vector3 at, Vector3 size)
        {
            GameObject block = Put(name, at, Quaternion.identity);
            block.AddComponent<BoxCollider>().size = size;
            return block;
        }

        protected GameObject Add(MeshFilter filter, Mesh? mesh = null)
        {
            Matrix4x4 at = Cabin.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            GameObject thing = Put(filter.name, at.GetPosition(), at.rotation);
            thing.transform.localScale = at.lossyScale;
            thing.AddComponent<MeshCollider>().sharedMesh = mesh != null ? mesh : filter.sharedMesh;
            return thing;
        }

        /// <summary>The triangles that are in some place, or all the others.</summary>
        /// <param name="needs">How many of its corners have to be there.</param>
        protected static Mesh Cut(Mesh mesh, Func<Vector3, bool> there, bool keeps, int needs = 3)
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

        public Touch? Sweep(Vec3d middle, Vec3d direction, double distance) =>
            _physics.SphereCast(Of(middle), Radius, Of(direction), out RaycastHit hit, (float)distance) ? new Touch(hit.distance, Of(hit.normal)) : (Touch?)null;

        public Vec3d WayOut(Vec3d middle)
        {
            int count = _physics.OverlapSphere(Of(middle), Radius, _near, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Vector3 total = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Transform other = _near[i].transform;
                if (Physics.ComputePenetration(_person, Of(middle) + total, Quaternion.identity, _near[i], other.position, other.rotation, out Vector3 way, out float far)) total += way * far;
            }
            return Of(total);
        }

        public bool InReach(Vec3d middle, double reach) => Touches(Of(middle), (float)reach);
        public bool Touches(Vector3 at, float reach) => _physics.OverlapSphere(at, reach, _near, Physics.AllLayers, QueryTriggerInteraction.Ignore) > 0;

        /// <summary>How far something this thick gets from a place before it touches anything, up to a distance.</summary>
        public float Free(Vector3 at, Vector3 way, float radius, float far) => _physics.SphereCast(at, radius, way, out RaycastHit hit, far) ? hit.distance : far;

        /// <summary>What a hand finds that way.</summary>
        /// <param name="outward">The way its surface faces.</param>
        public bool Feel(Vector3 from, Vector3 way, float far, out Vector3 at, out Vector3 outward)
        {
            bool found = _physics.Raycast(from, way, out RaycastHit hit, far);
            (at, outward) = (hit.point, hit.normal);
            return found;
        }

        public virtual void Dispose() => SceneManager.UnloadSceneAsync(_scene);

        internal static Vector3 Of(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        internal static Vec3d Of(Vector3 v) => new Vec3d(v.x, v.y, v.z);

        /// <summary>The same things to bump into, along the rocket's own axes.</summary>
        public sealed class FromTheRocket : IRoom
        {
            private readonly Rooms _of;
            public FromTheRocket(Rooms of) { _of = of; }

            private Vec3d In(Vec3d place) => Of(_of.FromRocket.MultiplyPoint3x4(ToUnity.Vector(place)));
            private Vec3d Along(Vec3d way) => Of(_of.FromRocket.MultiplyVector(ToUnity.Vector(way)));
            private Vec3d Back(Vec3d way) => ToUnity.Back(_of.ToRocket.MultiplyVector(Of(way)));

            public Touch? Sweep(Vec3d middle, Vec3d direction, double distance) => _of.Sweep(In(middle), Along(direction), distance) is Touch touch ? new Touch(touch.Distance, Back(touch.Normal)) : (Touch?)null;
            public Vec3d WayOut(Vec3d middle) => Back(_of.WayOut(In(middle)));
            public bool InReach(Vec3d middle, double reach) => _of.InReach(In(middle), reach);
        }
    }
}
