using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Drawing
{
    /// <summary>The glowing trails of everything that burns in the air, as one mesh of strips that face the camera.</summary>
    public sealed class Streaks
    {
        private readonly Mesh _mesh = new Mesh { name = "Streaks", bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f) };
        private readonly GameObject _thing;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector4> _spots = new List<Vector4>();
        private readonly List<int> _corners = new List<int>();

        public Streaks(Paints paints)
        {
            _mesh.MarkDynamic();
            _thing = new GameObject("Streaks", typeof(MeshFilter), typeof(MeshRenderer));
            _thing.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var drawn = _thing.GetComponent<MeshRenderer>();
            drawn.sharedMaterial = paints.Streak;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            _thing.SetActive(false);
        }

        /// <summary>The camera is at 0.</summary>
        /// <param name="behind">From the piece to the end of its trail.</param>
        public void Add(Vector3 at, Vector3 behind, float wide, float bright, float own)
        {
            // From far away it still has to be a pixel or two wide.
            wide = Mathf.Max(wide, at.magnitude * 0.0016f);
            // In front of the piece, which glows too and isn't a dark spot in its own light.
            at *= Mathf.Max(1 - wide * 2.5f / Mathf.Max(at.magnitude, 0.1f), 0.2f);
            Vector3 aside = Vector3.Cross(behind, at);
            aside = aside.sqrMagnitude > 1e-6f ? aside.normalized * wide : Vector3.right * wide;
            Vector3 front = at - behind.normalized * wide;
            int first = _points.Count;
            for (int end = 0; end < 2; end++)
                for (int side = -1; side <= 1; side += 2)
                {
                    _points.Add((end == 0 ? front : at + behind) + aside * side);
                    _spots.Add(new Vector4(end, side, bright, own));
                }
            _corners.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
        }

        public void Draw()
        {
            _thing.SetActive(_points.Count > 0);
            if (_points.Count == 0) return;
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetUVs(0, _spots);
            _mesh.SetTriangles(_corners, 0, false);
            _points.Clear();
            _spots.Clear();
            _corners.Clear();
        }
    }
}
