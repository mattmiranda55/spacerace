using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceRace.Editor
{
    /// <summary>Turns what art/crew-tower, art/crew-cabin, art/ship-cabin, art/ship-bay, art/station, art/astronaut/spacewalk and art/tower saved into towers, cabins, station parts and a jet pack the game can show.</summary>
    public static class CrewBuilder
    {
        internal static readonly string[] Models = { "Crew tower", "Crew capsule", "Ship cabin", "Ship walkway", "Ship bay", "Satellites", "Airlock", "Jet pack", "Station parts", "Station rooms" };
        private static readonly string[] Screens = { "attitude", "orbit", "cabin", "tablet", "timeline", "deck", "standby", "arm", "arm-hand", "arm-elbow" };
        private const float LampPower = 1.25f, ScreenPower = 1.1f;
        /// <summary>How much of the picture's height the outside fills when the lighter model takes over, and where it's gone. The rooms inside go first.</summary>
        private const float OutsideFar = 0.3f, OutsideGone = 0.002f;

        public static void Fill(Paints paints, Dictionary<string, Material> made, Texture noise)
        {
            var all = new Dictionary<string, Material>(made);
            all["Crew window"] = AstronautBuilder.Glass("Crew window", new Color(0.92f, 0.96f, 0.97f), 0, 0.86f, 0.03f);
            paints.CapsuleWindowDark = AstronautBuilder.Glass("Capsule window dark", new Color(0.8f, 0.86f, 0.9f), 0.06f, 0.12f, 0.05f);
            paints.CapsuleWindowClear = AstronautBuilder.Glass("Capsule window", new Color(0.95f, 0.97f, 0.97f), 0, 0.93f, 0.03f);
            all["Capsule window"] = paints.CapsuleWindowDark;
            foreach (string screen in Screens)
            {
                Material material = ArtBuilder.Make("Screen " + screen, "Space Race/Surface");
                material.SetColor("_ColorA", new Color(0.02f, 0.025f, 0.03f));
                material.SetColor("_ColorB", new Color(0.02f, 0.025f, 0.03f));
                material.SetFloat("_Rough", 0.22f);
                material.SetFloat("_Shaded", 1);
                material.SetTexture("_Noise", noise);
                material.SetTexture("_Lamps", ArtBuilder.ImportFlat($"Displays/{screen}.png", 2048, TextureImporterFormat.BC7, srgb: true, small: true, repeats: false));
                material.SetFloat("_LampPower", ScreenPower);
                material.EnableKeyword("_SCREEN");
                all["Screen " + screen] = material;
            }
            Texture Back(string name) => ArtBuilder.ImportFlat($"Displays/{name}.png", 2048, TextureImporterFormat.BC7, srgb: true, repeats: false);
            (paints.AttitudeBack, paints.OrbitBack, paints.CabinBack, paints.CabinSeatedBack, paints.ArmBack) = (Back("attitude-back"), Back("orbit-back"), Back("cabin-back"), Back("cabin-seated-back"), Back("arm-back"));
            paints.Globe = ArtBuilder.Make("Globe", "Space Race/Globe");
            paints.Globe.SetTexture("_Land", ArtBuilder.ImportFlat("Displays/land.png", 2048, TextureImporterFormat.R8));
            all["Ship solid"] = made["Ship floor lit"];
            paints.CrewTower = Ready(ArtBuilder.ImportModel("Crew tower.fbx", all, readable: true), "Crew tower", new[] { "Arm inside", "Cab", "Landing", "Stop hand" }, 45, all["Crew dark glass"]);
            paints.Capsule = Ready(ArtBuilder.ImportModel("Crew capsule.fbx", all, readable: true), "Crew capsule", Array.Empty<string>(), 0, null, at: 4.55f, turn: 155, hidden: new[] { "Cabin", "Screens", "Tunnel", "Ceiling hatch", "Hatch post", "Solid", "Hatch solid" });
            // Its lift and landing aren't rooms, because they show from the ground on their way up a tower with open sides.
            paints.ShipWalkway = Ready(ArtBuilder.ImportModel("Ship walkway.fbx", all, readable: true), "Ship walkway", new[] { "Arm inside" }, 45, all["Crew dark glass"]);
            paints.ShipCabin = Ready(ArtBuilder.ImportModel("Ship cabin.fbx", all, readable: true), "Ship cabin", Array.Empty<string>(), 0, null, at: 0.5f, turn: 180, hidden: new[] { "Cabin", "Screens", "Hatch", "Lid", "Solid" });
            paints.ShipBay = Ready(ArtBuilder.ImportModel("Ship bay.fbx", all, readable: true), "Ship bay", Array.Empty<string>(), 0, null, turn: 180, hidden: new[] { "Solid", "Tray solid", "Cork solid" });
            paints.Airlock = Ready(ArtBuilder.ImportModel("Airlock.fbx", all, readable: true), "Airlock", Array.Empty<string>(), 0, null, hidden: new[] { "Solid" });
            paints.JetPack = Ready(ArtBuilder.ImportModel("Jet pack.fbx", all), "Jet pack", Array.Empty<string>(), 0, null);
            paints.Satellites = ArtBuilder.ImportModel("Satellites.fbx", all);
            paints.StationParts = ArtBuilder.ImportModel("Station parts.fbx", all, readable: true);
            paints.StationRooms = ArtBuilder.ImportModel("Station rooms.fbx", all, readable: true);
        }

        internal static void Light(Material material, string lamps)
        {
            material.SetTexture("_Lamps", ArtBuilder.ImportFlat(lamps + ".exr", 4096, TextureImporterFormat.BC6H, repeats: false));
            material.SetFloat("_LampPower", LampPower);
            material.EnableKeyword("_LAMPS");
        }

        /// <param name="rooms">What pieces inside start with. They're gone this many meters away.</param>
        /// <param name="farGlass">What windows are made of when there's nothing behind them.</param>
        /// <param name="at">How far the model stands above its own place, and how far it's turned. That's for the capsule, whose hatch has to face the tower.</param>
        /// <param name="hidden">What isn't drawn until someone asks for it.</param>
        private static GameObject Ready(GameObject model, string name, string[] rooms, float roomsGone, Material? farGlass, float at = 0, float turn = 0, params string[] hidden)
        {
            var thing = (GameObject)PrefabUtility.InstantiatePrefab(model);
            MeshRenderer[] all = thing.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer one in all)
            {
                one.lightProbeUsage = LightProbeUsage.Off;
                one.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (one.name.EndsWith("_LOD1") && farGlass != null) one.sharedMaterials = one.sharedMaterials.Select(paint => paint.shader.name == "Space Race/Visor" ? farGlass : paint).ToArray();
                if (one.sharedMaterials.All(paint => paint.shader.name == "Space Race/Visor")) one.shadowCastingMode = ShadowCastingMode.Off;
            }
            // Unity multiplies the size by this before it picks a level.
            float bias = QualitySettings.lodBias;
            MeshRenderer[] inside = all.Where(one => rooms.Any(room => one.name.StartsWith(room))).ToArray();
            LODGroup levels = thing.TryGetComponent(out LODGroup had) ? had : thing.AddComponent<LODGroup>();
            Renderer[] far = all.Where(one => one.name.EndsWith("_LOD1")).ToArray<Renderer>(), near = all.Except(inside).Except(far).ToArray<Renderer>();
            levels.SetLODs(far.Length == 0 ? new[] { new LOD(OutsideGone * bias, near) } : new[] { new LOD(OutsideFar * bias, near), new LOD(OutsideGone * bias, far) });
            levels.RecalculateBounds();
            if (inside.Length > 0)
            {
                var room = new GameObject("Rooms");
                room.transform.SetParent(thing.transform, false);
                LODGroup close = room.AddComponent<LODGroup>();
                close.SetLODs(new[] { new LOD(0.5f, inside) });
                close.RecalculateBounds();
                // As a share of the picture's height at that distance, for a view as tall as someone on foot has.
                float size = close.size / (2 * roomsGone * Mathf.Tan(33 * Mathf.Deg2Rad));
                close.SetLODs(new[] { new LOD(Mathf.Min(size * bias, 0.9f), inside) });
            }
            foreach (string piece in hidden) thing.transform.Find(piece).gameObject.SetActive(false);
            if (turn != 0)
            {
                var part = new GameObject(name);
                thing.transform.SetParent(part.transform, false);
                thing.transform.SetLocalPositionAndRotation(new Vector3(0, at, 0), Quaternion.Euler(0, turn, 0));
                thing = part;
            }
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(thing, ArtBuilder.Folder + name + ".prefab");
            Object.DestroyImmediate(thing);
            return saved;
        }
    }
}
