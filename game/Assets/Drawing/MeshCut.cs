using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Cuts a piece out of a model that was made in one, so the piece can move.</summary>
    internal static class MeshCut
    {
        /// <param name="isPiece">Whether a point of the model belongs to the piece.</param>
        /// <param name="pivot">What the piece turns about, in the model's own place.</param>
        /// <returns>The piece, on its pivot and looking the same as before.</returns>
        public static Transform Take(Transform model, string name, Func<Vector3, bool> isPiece, Vector3 pivot)
        {
            MeshFilter filter = model.GetComponent<MeshFilter>();
            Mesh stays = UnityEngine.Object.Instantiate(filter.sharedMesh);
            Vector3[] points = stays.vertices;
            var own = new int[points.Length];
            var from = new List<int>();
            for (int i = 0; i < points.Length; i++)
            {
                own[i] = isPiece(points[i]) ? from.Count : -1;
                if (own[i] >= 0) from.Add(i);
            }
            var piece = new Mesh { name = name, vertices = from.ConvertAll(i => points[i] - pivot).ToArray(), subMeshCount = stays.subMeshCount };
            piece.normals = Picked(stays.normals);
            piece.tangents = Picked(stays.tangents);
            piece.colors = Picked(stays.colors);
            var spots = new List<Vector4>();
            for (int channel = 0; channel < 4; channel++)
            {
                stays.GetUVs(channel, spots);
                if (spots.Count > 0) piece.SetUVs(channel, Picked(spots.ToArray()));
            }
            var left = new List<int>();
            var taken = new List<int>();
            for (int part = 0; part < stays.subMeshCount; part++)
            {
                left.Clear();
                taken.Clear();
                int[] corners = stays.GetTriangles(part);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    bool all = own[corners[i]] >= 0 && own[corners[i + 1]] >= 0 && own[corners[i + 2]] >= 0;
                    for (int k = 0; k < 3; k++) (all ? taken : left).Add(all ? own[corners[i + k]] : corners[i + k]);
                }
                stays.SetTriangles(left, part, false);
                piece.SetTriangles(taken, part, false);
            }
            piece.RecalculateBounds();
            filter.sharedMesh = stays;
            var thing = new GameObject(name);
            thing.transform.SetParent(model, false);
            thing.transform.localPosition = pivot;
            thing.AddComponent<MeshFilter>().sharedMesh = piece;
            thing.AddComponent<MeshRenderer>().sharedMaterials = model.GetComponent<MeshRenderer>().sharedMaterials;
            return thing.transform;

            T[] Picked<T>(T[] all) => all.Length == 0 ? all : from.ConvertAll(i => all[i]).ToArray();
        }
    }
}
