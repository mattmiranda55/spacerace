using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SpaceRace.Drawing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceRace.Editor
{
    /// <summary>Turns what art/outer-banks/export.py saved into the game's materials and renderer. Run it again after each export.</summary>
    public static class ArtBuilder
    {
        internal const string Folder = "Assets/Art/", PaintsFile = "Assets/Materials/Paints.asset";
        private const string Materials = Folder + "Materials/", Renderer = "Assets/Settings/PC_Renderer.asset";

        // Single triangles, seen from both sides.
        private static readonly string[] TwoSided = { "Needles" };

        private sealed class Paint
        {
            public string name = "", a = "", b = "";
            public float[]? holes;
            /// <summary>The picture with the light of the lamps around it.</summary>
            public string? lamps;
            public float rough, metal, glow, scale, bump, lo, hi, streak, shaded;
            public float[] stretch = { };
            /// <summary>Stones, pits, cracks and blown sand.</summary>
            public float[]? stone;
            public string[]? blend;
        }

        [MenuItem("Space Race/Build art")]
        public static void Build()
        {
            Texture noise = ImportNoise();
            Texture film = ImportFlat("Film.png", 4096, TextureImporterFormat.RGBA32, srgb: true);
            Texture coast = ImportFlat("Coast.exr", 512, TextureImporterFormat.RGBAHalf, small: true, repeats: false);
            var paints = Load<Paints>(PaintsFile);
            // Smaller copies of the sky are what rough things mirror.
            paints.SkyPicture = ImportFlat("Sky.exr", 8192, TextureImporterFormat.BC6H, small: true);
            paints.ClearSky = ImportFlat("Clear sky.exr", 1024, TextureImporterFormat.RGBAHalf);
            paints.SkyLight = ImportFlat("Sky light.exr", 64, TextureImporterFormat.RGBAHalf);

            Directory.CreateDirectory(Materials);
            List<Paint> list = JsonConvert.DeserializeObject<List<Paint>>(File.ReadAllText(Folder + "materials.json"))!;
            list.AddRange(JsonConvert.DeserializeObject<List<Paint>>(File.ReadAllText(Folder + "truck materials.json"))!);
            foreach (string crew in CrewBuilder.Models) list.AddRange(JsonConvert.DeserializeObject<List<Paint>>(File.ReadAllText(Folder + crew + " materials.json"))!);
            Dictionary<string, Material> made = MakeSurfaces(list, noise);
            paints.Site = ImportModel("Outer Banks.fbx", made, readable: true);
            paints.HeavyPad = ImportModel("Heavy pad.fbx", made, readable: true);
            paints.Parts = ImportModel("Rocket parts.fbx", made, readable: true);
            TruckBuilder.Fill(paints, made);
            CrewBuilder.Fill(paints, made, noise);
            Vector3 arm = paints.Site.transform.Find("Arm low").localPosition;
            if (Vector3.Distance(arm, new Vector3(10.9f, 0, -5.4f)) > 0.01f) throw new Exception($"The tower came out at {arm}, so the axes aren't what the game expects.");

            paints.Planet = MakePlanet(list, noise, coast);
            paints.Sky = Make("Sky", "Space Race/Sky");
            paints.Water = Make("Water", "Space Race/Water");
            paints.Cloth = Make("Cloth", "Space Race/Cloth");
            paints.Cloth.SetTexture("_Noise", noise);
            paints.Grass = Make("Grass", "Space Race/Grass");
            paints.Grass.SetTexture("_Noise", noise);
            paints.GrassMap = (Texture2D)ImportFlat("Grass.png", 1024, TextureImporterFormat.RGBA32, repeats: false, readable: true);
            Material filmPaint = Make("Film", "Space Race/Film");
            filmPaint.SetTexture("_Film", film);
            AddToRenderer(filmPaint);
            AstronautBuilder.Fill(paints);
            EditorUtility.SetDirty(paints);
            AssetDatabase.SaveAssets();
        }

        private static Texture ImportNoise()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "Noise.png");
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.SingleChannel;
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            settings.textureShape = TextureImporterShape.Texture3D;
            settings.flipbookColumns = 16;
            settings.flipbookRows = 8;
            settings.sRGBTexture = false;
            settings.mipmapEnabled = true;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.filterMode = FilterMode.Trilinear;
            importer.SetTextureSettings(settings);
            SetFormat(importer, 2048, TextureImporterFormat.R8);
            return Load<Texture>(Folder + "Noise.png");
        }

        internal static Texture ImportFlat(string file, int size, TextureImporterFormat format, bool srgb = false, bool small = false, bool repeats = true, bool readable = false)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + file);
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = small;
            importer.isReadable = readable;
            importer.filterMode = small ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.wrapModeU = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.wrapModeV = TextureWrapMode.Clamp;
            // A compressed picture's sides have to be multiples of 4.
            importer.npotScale = format == TextureImporterFormat.BC6H ? TextureImporterNPOTScale.ToNearest : TextureImporterNPOTScale.None;
            SetFormat(importer, size, format);
            return Load<Texture>(Folder + file);
        }

        internal static void SetFormat(TextureImporter importer, int size, TextureImporterFormat format)
        {
            importer.maxTextureSize = size;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = size, format = format });
            Reimport(importer);
        }

        /// <summary>Imports it again if its settings changed. A changed file was already imported when Unity started, and big pictures take minutes.</summary>
        internal static void Reimport(AssetImporter importer)
        {
            string settings = importer.assetPath + ".meta", before = File.ReadAllText(settings);
            AssetDatabase.WriteImportSettingsIfDirty(importer.assetPath);
            if (File.ReadAllText(settings) != before) AssetDatabase.ImportAsset(importer.assetPath, ImportAssetOptions.ForceUpdate);
        }

        private static Dictionary<string, Material> MakeSurfaces(List<Paint> list, Texture noise)
        {
            var made = new Dictionary<string, Material>();
            foreach (Paint paint in list)
            {
                Material material = Make(paint.name, "Space Race/Surface");
                bool glows = paint.glow > 0;
                material.SetColor("_ColorA", glows ? Color.black : Hex(paint.a));
                material.SetColor("_ColorB", glows ? Color.black : Hex(paint.b));
                material.SetColor("_Glow", glows ? Hex(paint.a).linear * paint.glow : Color.black);
                material.SetFloat("_Rough", paint.rough);
                material.SetFloat("_Metal", paint.metal);
                // Blender's up is z.
                material.SetVector("_Lumps", new Vector4(paint.stretch[0], paint.stretch[2], paint.stretch[1], 0) * paint.scale);
                material.SetVector("_Mix", new Vector4(paint.lo, paint.hi, 0, 0));
                material.SetFloat("_Bump", paint.bump * 0.12f / paint.scale);
                material.SetFloat("_Streak", paint.streak);
                material.SetFloat("_Shaded", paint.shaded);
                material.SetVector("_Stone", paint.stone is { } stone ? new Vector4(stone[0], stone[1], stone[2], stone[3]) : Vector4.zero);
                material.SetColor("_Blown", Hex(list.Single(p => p.name == "Sand").b));
                material.SetTexture("_Noise", noise);
                material.SetVector("_Holes", paint.holes is { } holes ? new Vector4(holes[0], holes[1], 0, 0) : Vector4.zero);
                if (paint.lamps != null) CrewBuilder.Light(material, paint.lamps);
                material.SetFloat("_Cull", (float)(TwoSided.Contains(paint.name) ? CullMode.Off : CullMode.Back));
                made.Add(paint.name, material);
            }
            foreach (Paint paint in list.Where(p => p.blend != null))
            {
                Material material = made[paint.name];
                Paint sand = Named(0), scrub = Named(1), wet = Named(2);
                Paint Named(int i) => list.Single(p => p.name == paint.blend![i]);
                material.SetColor("_ColorA", Hex(sand.a));
                material.SetColor("_ColorB", Hex(sand.b));
                material.SetVector("_Lumps", Vector4.one * sand.scale);
                material.SetVector("_Mix", new Vector4(sand.lo, sand.hi, 0, 0));
                material.SetFloat("_Bump", sand.bump * 0.12f / sand.scale);
                material.SetColor("_ScrubA", Hex(scrub.a));
                material.SetColor("_ScrubB", Hex(scrub.b));
                material.SetColor("_WetA", Hex(wet.a));
                material.SetColor("_WetB", Hex(wet.b));
                material.SetFloat("_Dune", 1);
                material.EnableKeyword("_DUNE");
            }
            return made;
        }

        private static Material MakePlanet(List<Paint> list, Texture noise, Texture coast)
        {
            AssetDatabase.DeleteAsset(Materials + "Planet.mat");
            Material planet = Make("Planet", "Space Race/Planet");
            planet.SetTexture("_Noise", noise);
            planet.SetTexture("_Coast", coast);
            Paint sand = list.Single(p => p.name == "Sand"), scrub = list.Single(p => p.name == "Scrub");
            planet.SetColor("_SandA", Hex(sand.a));
            planet.SetColor("_SandB", Hex(sand.b));
            planet.SetColor("_ScrubA", Hex(scrub.a));
            planet.SetColor("_ScrubB", Hex(scrub.b));
            return planet;
        }

        internal static GameObject ImportModel(string file, Dictionary<string, Material> paints, bool readable = false)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + file);
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            // The workshop works out what the mouse can touch from the points of a part, and walking does the same for what's solid.
            importer.isReadable = readable;
            foreach (KeyValuePair<string, Material> paint in paints)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), paint.Key), paint.Value);
            Reimport(importer);
            return Load<GameObject>(Folder + file);
        }

        /// <summary>Shading in creases and the film look, once.</summary>
        private static void AddToRenderer(Material film)
        {
            var renderer = Load<UniversalRendererData>(Renderer);
            if (renderer.rendererFeatures.Count > 0) return;
            var creases = (ScriptableRendererFeature)ScriptableObject.CreateInstance("ScreenSpaceAmbientOcclusion");
            creases.name = "Creases";
            var look = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            look.name = "Film";
            look.passMaterial = film;
            look.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            look.fetchColorBuffer = true;

            var settings = new SerializedObject(creases);
            settings.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            settings.FindProperty("m_Settings.Radius").floatValue = 0.5f;
            settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.1f;
            settings.FindProperty("m_Settings.Falloff").floatValue = 250;
            settings.FindProperty("m_Settings.Downsample").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();

            var wide = new SerializedObject(renderer);
            SerializedProperty features = wide.FindProperty("m_RendererFeatures"), map = wide.FindProperty("m_RendererFeatureMap");
            foreach (ScriptableRendererFeature feature in new[] { creases, look })
            {
                AssetDatabase.AddObjectToAsset(feature, renderer);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            }
            wide.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        internal static Material Make(string name, string shader)
        {
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException(path);
        }

        private static Color Hex(string text) => ColorUtility.TryParseHtmlString(text, out Color color) ? color : throw new FormatException(text);
    }
}
