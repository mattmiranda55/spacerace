using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.SceneManagement;
using Touch = SpaceRace.Flight.Touch;

namespace SpaceRace.Walking
{
    /// <summary>
    /// A copy of the launch site that's only there to bump into. It never moves, and has its own place in Unity's physics, because
    /// what's on screen moves with the planet and around the camera. X is east, Y is up and Z is north of the pad's middle.
    /// </summary>
    public sealed partial class SiteSolids : ISolids
    {
        /// <summary>These bend out of the way.</summary>
        private static readonly string[] Soft = { "Needles" };
        private static readonly string[] Sandy = { "Dune", "Sand", "Grass", "Gravel" };
        private static readonly string[] Stony = { "Concrete", "Pale concrete", "Scorched", "Tarmac", "Brick", "White paint", "Navy letters", "Pad concrete", "Pad navy", "Pad white", "Pad red", "Crew concrete", "Crew floor", "Crew floor lit", "Ship floor lit", "Walkway floor", "Walkway floor lit" };
        /// <summary>Flames and water are drawn with other shaders. The second one is glass.</summary>
        private static readonly string[] Hard = { "Space Race/Surface", "Space Race/Visor" };

        /// <summary>The sea starts here, in meters east.</summary>
        private const double Shore = 219;
        private const double Farthest = 800;
        /// <summary>How far the ground around the site goes past where anyone can walk, and how big its squares are.</summary>
        private const float Border = 40, Square = 20;

        private readonly PhysicsScene _physics;
        private readonly Scene _scene;
        private readonly CapsuleCollider _person;
        private readonly Collider[] _inside = new Collider[16];
        /// <summary>For each mesh, the first triangle and the footing of each of its materials.</summary>
        private readonly Dictionary<Mesh, (int from, Footing footing)[]> _footings = new Dictionary<Mesh, (int, Footing)[]>();
        private readonly Dictionary<Mesh, Mesh> _hard = new Dictionary<Mesh, Mesh>();

        /// <param name="groundAt">How high the round ground is drawn some meters from the pad.</param>
        /// <param name="modeled">Whether the site's own model takes the ground's place at a spot east and north.</param>
        public SiteSolids(Func<double, double> groundAt, Func<double, double, bool> modeled)
        {
            _scene = SceneManager.CreateScene("Solids", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            _physics = _scene.GetPhysicsScene();
            _person = Shape<CapsuleCollider>("Person");
            _person.radius = (float)Walker.Radius;
            _person.height = (float)Walker.Tall;
            _person.center = Vector3.up * (_person.height / 2);
            Mesh ground = Around(groundAt, modeled);
            _footings.Add(ground, new[] { (0, Footing.Sand) });
            Add(ground, "Ground", Matrix4x4.identity);
        }

        /// <summary>Makes everything that's showing under a drawn thing solid.</summary>
        /// <param name="place">Where the thing stands on the site.</param>
        /// <param name="but">What to leave out, with everything under it.</param>
        public void Add(Transform drawn, Matrix4x4 place, Transform? but = null)
        {
            foreach (MeshFilter filter in drawn.GetComponentsInChildren<MeshFilter>())
            {
                // The lighter model of something that's here already.
                if (filter.name.EndsWith("_LOD1") || but != null && filter.transform.IsChildOf(but)) continue;
                if (!filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || filter.sharedMesh == null) continue;
                Material[] materials = renderer.sharedMaterials;
                if (materials.Any(material => !Hard.Contains(material.shader.name)) || materials.All(IsSoft)) continue;
                Add(Hardened(filter.sharedMesh, materials), filter.name, place * drawn.worldToLocalMatrix * filter.transform.localToWorldMatrix);
            }
        }

        /// <summary>Makes one drawn mesh solid that will move.</summary>
        /// <returns>What to move.</returns>
        public Transform AddOne(Transform drawn, Matrix4x4 at) => Add(Hardened(drawn.GetComponent<MeshFilter>().sharedMesh, drawn.GetComponent<MeshRenderer>().sharedMaterials), drawn.name, at);

        /// <summary>A wall nobody sees.</summary>
        public void Block(Matrix4x4 at, Vector3 size)
        {
            var wall = new GameObject("Wall");
            SceneManager.MoveGameObjectToScene(wall, _scene);
            wall.transform.SetPositionAndRotation(at.GetPosition(), at.rotation);
            wall.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Something to measure with. Unity only says how deep two shapes are in each other if both are in the same scene, so it's kept far below everything.</summary>
        private T Shape<T>(string name) where T : Collider
        {
            var thing = new GameObject(name);
            SceneManager.MoveGameObjectToScene(thing, _scene);
            thing.transform.position = Vector3.down * 10_000;
            return thing.AddComponent<T>();
        }

        private static bool IsSoft(Material material) => Soft.Contains(material.name);

        private Transform Add(Mesh mesh, string name, Matrix4x4 at)
        {
            var solid = new GameObject(name);
            SceneManager.MoveGameObjectToScene(solid, _scene);
            solid.transform.SetPositionAndRotation(at.GetPosition(), at.rotation);
            solid.transform.localScale = at.lossyScale;
            solid.AddComponent<MeshCollider>().sharedMesh = mesh;
            return solid.transform;
        }

        /// <summary>The parts of a mesh that don't bend out of the way.</summary>
        private Mesh Hardened(Mesh mesh, Material[] materials)
        {
            if (_hard.TryGetValue(mesh, out Mesh hard)) return hard;
            int[] parts = Enumerable.Range(0, mesh.subMeshCount).Where(part => !IsSoft(materials[part])).ToArray();
            hard = mesh;
            if (parts.Length < mesh.subMeshCount)
            {
                hard = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat, vertices = mesh.vertices, subMeshCount = parts.Length };
                for (int i = 0; i < parts.Length; i++) hard.SetTriangles(mesh.GetTriangles(parts[i]), i);
            }
            _hard.Add(mesh, hard);
            _footings.Add(hard, parts.Select((part, i) => (hard.GetSubMesh(i).indexStart / 3, Under(materials[part].name))).ToArray());
            return hard;

            static Footing Under(string paint) => Sandy.Contains(paint) ? Footing.Sand : Stony.Contains(paint) ? Footing.Stone : Footing.Metal;
        }

        /// <summary>The flat land around the modeled site.</summary>
        private static Mesh Around(Func<double, double> groundAt, Func<double, double, bool> modeled)
        {
            int side = Mathf.CeilToInt((float)(Farthest + Border) / Square), row = 2 * side + 1;
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int n = -side; n <= side; n++)
                for (int e = -side; e <= side; e++)
                {
                    float east = e * Square + (float)Shore % Square, north = n * Square;
                    points.Add(new Vector3(east, (float)groundAt(Math.Sqrt(east * east + north * north)), north));
                    if (n == side || e == side || modeled(east + Square / 2, north + Square / 2)) continue;
                    int at = points.Count - 1;
                    corners.AddRange(new[] { at, at + row, at + 1, at + 1, at + row, at + row + 1 });
                }
            var mesh = new Mesh { name = "Ground" };
            mesh.SetVertices(points);
            mesh.SetTriangles(corners, 0);
            return mesh;
        }

        public Touch? Sweep(Vec3d feet, Vec3d direction, double distance)
        {
            var (low, high, radius) = Capsule(feet);
            if (!_physics.CapsuleCast(low, high, radius, Of(direction), out RaycastHit hit, (float)distance)) return null;
            return new Touch(hit.distance, Of(hit.normal), Footing.Stone);
        }

        public Touch? Under(Vec3d point, double reach)
        {
            if (!_physics.Raycast(Of(point), Vector3.down, out RaycastHit hit, (float)reach)) return null;
            return new Touch(hit.distance, Of(hit.normal), Under(hit));
        }

        private Footing Under(RaycastHit hit)
        {
            // Only the truck and walls nobody sees aren't meshes.
            Footing footing = Footing.Metal;
            if (!(hit.collider is MeshCollider ground)) return footing;
            foreach (var (from, of) in _footings[ground.sharedMesh])
                if (hit.triangleIndex >= from) footing = of;
            return footing;
        }

        public Vec3d WayOut(Vec3d feet)
        {
            var (low, high, radius) = Capsule(feet);
            int count = _physics.OverlapCapsule(low, high, radius, _inside, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            Vector3 total = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Transform other = _inside[i].transform;
                if (Physics.ComputePenetration(_person, Of(feet) + total, Quaternion.identity, _inside[i], other.position, other.rotation, out Vector3 way, out float far)) total += way * far;
            }
            return Of(total);
        }

        public bool Allows(Vec3d feet) => feet.X < Shore && feet.X * feet.X + feet.Z * feet.Z < Farthest * Farthest;

        private static (Vector3 low, Vector3 high, float radius) Capsule(Vec3d feet)
        {
            Vector3 at = Of(feet);
            return (at + Vector3.up * (float)Walker.Radius, at + Vector3.up * (float)(Walker.Tall - Walker.Radius), (float)Walker.Radius);
        }

        private static Vector3 Of(Vec3d v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        private static Vec3d Of(Vector3 v) => new Vec3d(v.x, v.y, v.z);
    }
}
