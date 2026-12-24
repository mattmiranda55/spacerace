using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>The water falling from the pad's two stacks: streaks that the shader drops from the lip, turned to the camera.</summary>
    public sealed class WaterModel
    {
        private const int Streaks = 420;
        /// <summary>Speed up at the lip, in m/s. The rest of the throw follows from where the water lands.</summary>
        private const float Lift = 4.4f;
        private static readonly int Fallen = Shader.PropertyToID("_Fallen");

        private readonly GameObject _thing;
        private readonly Material _paint;
        private float _clock;

        public WaterModel(Transform pad, Paints paints)
        {
            _thing = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            _thing.transform.SetParent(pad, false);
            _paint = new Material(paints.Water);
            var renderer = _thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            _thing.GetComponent<MeshFilter>().sharedMesh = Build();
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

        private static Mesh Build()
        {
            var random = new System.Random(4);
            float Between(double least, double most) => (float)(least + (most - least) * random.NextDouble());
            var lips = new List<Vector3>();
            var throws = new List<Vector3>();
            var shapes = new List<Vector4>();
            var order = new List<int>();
            for (int stack = 0; stack < 2; stack++)
            {
                float turn = (float)LaunchPad.StackTurn + stack * Mathf.PI;
                var away = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var aside = new Vector3(-away.z, 0, away.x);
                for (int i = 0; i < Streaks; i++)
                {
                    float across = Between(-0.5, 0.5), seed = Between(0, 1);
                    Vector3 lip = away * (float)LaunchPad.Lip + aside * (across * (float)LaunchPad.LipWidth * 0.94f) + Vector3.up * ((float)LaunchPad.LipHeight + Between(-0.12, 0.12));
                    // It frays more at the sides than it does in the middle.
                    Vector3 thrown = -away * ((float)((LaunchPad.Lip - LaunchPad.Splash) / Deluge.Fall) * Between(0.88, 1.12)) + aside * (across * Between(0, 0.9)) + Vector3.up * (Lift + Between(-0.25, 0.25));
                    for (int corner = 0; corner < 4; corner++)
                    {
                        lips.Add(lip);
                        throws.Add(thrown);
                        shapes.Add(new Vector4(corner % 2 * 2 - 1, corner / 2 * 2 - 1, seed, Between(0, 1)));
                    }
                    int first = order.Count / 6 * 4;
                    order.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
                }
            }
            var mesh = new Mesh { name = "Water" };
            mesh.SetVertices(lips);
            mesh.SetUVs(0, shapes);
            mesh.SetUVs(1, throws);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(new Vector3(0, 3, 0), new Vector3(20, 10, 20));
            return mesh;
        }
    }
}
