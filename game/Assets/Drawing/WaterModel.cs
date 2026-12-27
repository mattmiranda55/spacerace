using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>The water a launch pad pours under its engines: streaks that the shader drops from a lip, turned to the camera.</summary>
    public sealed class WaterModel
    {
        /// <summary>From one stack, and from the whole ring.</summary>
        private const int Streaks = 420, RingStreaks = 1100, Nozzles = 32;
        /// <summary>Speed up at the lip, in m/s. The rest of the throw follows from where the water lands.</summary>
        private const float Lift = 4.4f;
        private static readonly int Fallen = Shader.PropertyToID("_Fallen");

        private readonly GameObject _thing;
        private readonly Material _paint;
        private float _clock;

        public WaterModel(Transform root, LaunchPad pad, Paints paints)
        {
            _thing = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            _thing.transform.SetParent(root, false);
            _paint = new Material(paints.Water);
            var renderer = _thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _thing.GetComponent<MeshFilter>().sharedMesh = pad == LaunchPad.Raised ? FromRing() : FromStacks();
            _thing.SetActive(false);
        }

        /// <param name="deluge">Null for none.</param>
        public void Show(Deluge? deluge, double seconds)
        {
            bool falling = deluge != null && deluge.Falling;
            _thing.SetActive(falling);
            if (!falling) return;
            _clock = Mathf.Repeat(_clock + (float)(seconds / Deluge.Fall), 1024);
            _paint.SetVector(Fallen, new Vector4((float)(deluge!.Tail / Deluge.Fall), (float)(deluge.Front / Deluge.Fall), _clock, (float)Deluge.Fall));
        }

        /// <summary>One drop's way: where it leaves, and how fast.</summary>
        private delegate (Vector3 lip, Vector3 thrown) Spout(int number);

        private static float Between(System.Random random, double least, double most) => (float)(least + (most - least) * random.NextDouble());

        /// <summary>A sheet from each of the trench pad's two stacks.</summary>
        private static Mesh FromStacks()
        {
            var random = new System.Random(4);
            float Some(double least, double most) => Between(random, least, most);
            return Build(random, Streaks * 2, number =>
            {
                float turn = (float)LaunchPad.StackTurn + number / Streaks * Mathf.PI;
                var away = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var aside = new Vector3(-away.z, 0, away.x);
                float across = Some(-0.5, 0.5);
                Vector3 lip = away * (float)LaunchPad.Lip + aside * (across * (float)LaunchPad.LipWidth * 0.94f) + Vector3.up * ((float)LaunchPad.LipHeight + Some(-0.12, 0.12));
                // It frays more at the sides than it does in the middle.
                Vector3 thrown = -away * ((float)((LaunchPad.Lip - LaunchPad.Splash) / Deluge.Fall) * Some(0.88, 1.12)) + aside * (across * Some(0, 0.9)) + Vector3.up * (Lift + Some(-0.25, 0.25));
                return (lip, thrown);
            });
        }

        /// <summary>From nozzles all round the raised pad's hole, in under the engines.</summary>
        private static Mesh FromRing()
        {
            var random = new System.Random(5);
            float Some(double least, double most) => Between(random, least, most);
            return Build(random, RingStreaks, number =>
            {
                float turn = (number % Nozzles + 0.5f) / Nozzles * 2 * Mathf.PI;
                var away = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var aside = new Vector3(-away.z, 0, away.x);
                return (away * (float)LaunchPad.RingOut + Vector3.up * (float)LaunchPad.RingHeight, -away * Some(4.2, 5.2) + aside * Some(-0.7, 0.7) + Vector3.up * Some(0.7, 1.3));
            });
        }

        private static Mesh Build(System.Random random, int streaks, Spout spout)
        {
            var lips = new List<Vector3>();
            var throws = new List<Vector3>();
            var shapes = new List<Vector4>();
            var order = new List<int>();
            for (int i = 0; i < streaks; i++)
            {
                float seed = Between(random, 0, 1);
                var (lip, thrown) = spout(i);
                for (int corner = 0; corner < 4; corner++)
                {
                    lips.Add(lip);
                    throws.Add(thrown);
                    shapes.Add(new Vector4(corner % 2 * 2 - 1, corner / 2 * 2 - 1, seed, Between(random, 0, 1)));
                }
                int first = i * 4;
                order.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
            }
            var mesh = new Mesh { name = "Water" };
            mesh.SetVertices(lips);
            mesh.SetUVs(0, shapes);
            mesh.SetUVs(1, throws);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(new Vector3(0, 8, 0), new Vector3(24, 24, 24));
            return mesh;
        }
    }
}
