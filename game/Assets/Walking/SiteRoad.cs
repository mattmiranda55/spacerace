using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.SceneManagement;
using Touch = SpaceRace.Flight.Touch;

namespace SpaceRace.Walking
{
    /// <summary>The same solids for the truck, which is one of them itself for whoever walks around.</summary>
    public sealed partial class SiteSolids : IRoad
    {
        /// <summary>The truck has a layer of its own, so it doesn't bump into itself.</summary>
        private const int TruckLayer = 31, NotTheTruck = ~(1 << TruckLayer);
        /// <summary>Boxes in the truck's shape: the middle and the size of each. The nose leans, so the cab has three.</summary>
        private static readonly (Vector3 at, Vector3 size)[] Boxes =
        {
            (new Vector3(0, 0.7f, 0.06f), new Vector3(1.5f, 0.8f, 1.26f)), (new Vector3(0, 1.27f, -0.08f), new Vector3(1.44f, 0.34f, 0.96f)), (new Vector3(0, 1.62f, -0.22f), new Vector3(1.36f, 0.4f, 0.68f)),
            (new Vector3(0, 0.62f, -1.78f), new Vector3(1.48f, 0.21f, 2.26f)), (new Vector3(-0.735f, 0.89f, -1.78f), new Vector3(0.05f, 0.32f, 2.26f)), (new Vector3(0.735f, 0.89f, -1.78f), new Vector3(0.05f, 0.32f, 2.26f)),
            (new Vector3(0, 0.89f, -2.91f), new Vector3(1.48f, 0.32f, 0.05f)), (new Vector3(0, 1.3f, -0.63f), new Vector3(1.4f, 1.2f, 0.05f)),
        };

        private Transform? _truck;
        private SphereCollider? _ball;

        /// <summary>Puts the truck somewhere for people to bump into.</summary>
        public void Stand(Vec3d place, Quatd turn)
        {
            if (_truck == null)
            {
                var thing = new GameObject("Truck") { layer = TruckLayer };
                SceneManager.MoveGameObjectToScene(thing, _scene);
                _truck = thing.transform;
                foreach (var (at, size) in Boxes)
                {
                    BoxCollider box = thing.AddComponent<BoxCollider>();
                    (box.center, box.size) = (at, size);
                }
            }
            _truck.SetPositionAndRotation(Of(place), Of(turn));
            Physics.SyncTransforms();
        }

        public Touch? Along(Vec3d from, Vec3d way, double reach)
        {
            if (!_physics.Raycast(Of(from), Of(way), out RaycastHit hit, (float)reach, NotTheTruck)) return null;
            return new Touch(hit.distance, Of(hit.normal), Under(hit));
        }

        public bool Clear(Vec3d middle, Vec3d half, Quatd turn) =>
            _physics.OverlapBox(Of(middle), Of(half), _inside, Of(turn), NotTheTruck, QueryTriggerInteraction.Ignore) == 0;

        public Vec3d WayOut(Vec3d middle, double radius)
        {
            if (_ball == null) _ball = Shape<SphereCollider>("Ball");
            _ball.radius = (float)radius;
            Vector3 at = Of(middle), total = Vector3.zero;
            int count = _physics.OverlapSphere(at, _ball.radius, _inside, NotTheTruck, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform other = _inside[i].transform;
                if (Physics.ComputePenetration(_ball, at + total, Quaternion.identity, _inside[i], other.position, other.rotation, out Vector3 way, out float far)) total += way * far;
            }
            return Of(total);
        }

        internal static Quaternion Of(Quatd turn) => new Quaternion((float)turn.X, (float)turn.Y, (float)turn.Z, (float)turn.W);
    }
}
