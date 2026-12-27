using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Editor
{
    /// <summary>Turns what art/kei-truck/export.py saved into a truck the game can show.</summary>
    public static class TruckBuilder
    {
        /// <summary>How much of the picture's height it fills when the lighter model takes over, and when it's gone.</summary>
        private static readonly float[] Switches = { 0.16f, 0.004f };

        public static void Fill(Paints paints, Dictionary<string, Material> made)
        {
            paints.BeaconLit = made["Truck beacon lit"];
            paints.BrakesLit = made["Truck brake lamps lit"];
            var withGlass = new Dictionary<string, Material>(made) { ["Truck window"] = AstronautBuilder.Glass("Truck window", new Color(0.93f, 0.97f, 0.95f), 0, 0.93f, 0.03f) };
            paints.Truck = Ready(ArtBuilder.ImportModel("Kei truck.fbx", withGlass));
        }

        private static GameObject Ready(GameObject model)
        {
            var thing = (GameObject)PrefabUtility.InstantiatePrefab(model);
            MeshRenderer[] all = thing.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer one in all)
            {
                one.lightProbeUsage = LightProbeUsage.Off;
                one.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            LODGroup levels = thing.TryGetComponent(out LODGroup made) ? made : thing.AddComponent<LODGroup>();
            // Unity multiplies the size by this before it picks a level.
            float bias = QualitySettings.lodBias;
            levels.SetLODs(Switches.Select((size, level) => new LOD(Mathf.Min(size * bias, 0.99f - level * 0.01f), all.Where(one => one.name.EndsWith($"_LOD{level}")).ToArray<Renderer>())).ToArray());
            levels.RecalculateBounds();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(thing, ArtBuilder.Folder + "Kei truck.prefab");
            Object.DestroyImmediate(thing);
            return saved;
        }
    }
}
