using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SpaceRace.Editor
{
    /// <summary>Makes the look test's materials and scene from what art/outer-banks/export.py saved. Run it again after each export.</summary>
    public static class SiteBuilder
    {
        private const string Folder = "Assets/LookTest/", Site = Folder + "Site/", Materials = Folder + "Materials/";
        private const string Model = Site + "OuterBanks.fbx", Renderer = "Assets/Settings/Site_Renderer.asset", Pipeline = "Assets/Settings/PC_RPAsset.asset";
        private const string SceneFile = "Assets/Scenes/LookTest.unity";

        // Single triangles, seen from both sides.
        private static readonly string[] TwoSided = { "Blade", "Oat", "Needles", "Foam" };
        private static readonly string[] Plants = { "Sea oats", "Pines" };

        private sealed class Paint
        {
            public string name = "", a = "", b = "";
            public float rough, metal, glow, scale, bump, lo, hi;
            public float[] stretch = { };
            public string[]? blend;
        }

        [MenuItem("Space Race/Build look test")]
        public static void Build()
        {
            Texture noise = ImportNoise();
            Texture film = ImportFlat("Film.png", 4096, TextureImporterFormat.RGBA32, true);
            Texture sky = ImportFlat("Sky.exr", 8192, TextureImporterFormat.BC6H, false);
            Directory.CreateDirectory(Materials);
            Dictionary<string, Material> paints = MakePaints(noise);
            ImportModel(paints);

            Material skyPaint = Make("Sky", "Space Race/Baked sky");
            skyPaint.SetTexture("_Sky", sky);
            Material filmPaint = Make("Film", "Space Race/Film");
            filmPaint.SetTexture("_Film", film);
            ScriptableRendererFeature creases = MakeRenderer(filmPaint);
            MakeScene(skyPaint, creases);
            AssetDatabase.SaveAssets();
        }

        private static Texture ImportNoise()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Site + "Noise.png");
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
            return Load<Texture>(Site + "Noise.png");
        }

        private static Texture ImportFlat(string file, int size, TextureImporterFormat format, bool srgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Site + file);
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = false;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            // The film table has to stay 48 high. The sky has to be a multiple of 4 to be compressed.
            importer.npotScale = srgb ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            SetFormat(importer, size, format);
            return Load<Texture>(Site + file);
        }

        private static void SetFormat(TextureImporter importer, int size, TextureImporterFormat format)
        {
            importer.maxTextureSize = size;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = size, format = format });
            importer.SaveAndReimport();
        }

        private static Dictionary<string, Material> MakePaints(Texture noise)
        {
            List<Paint> list = JsonConvert.DeserializeObject<List<Paint>>(File.ReadAllText(Site + "materials.json"))!;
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
                material.SetTexture("_Noise", noise);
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
            Material sea = made["Sea"];
            sea.SetVector("_Lumps", Vector4.one * 0.25f);
            sea.SetFloat("_Bump", 0.12f);
            return made;
        }

        private static void ImportModel(Dictionary<string, Material> paints)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            foreach (KeyValuePair<string, Material> paint in paints)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), paint.Key), paint.Value);
            importer.SaveAndReimport();
        }

        /// <summary>The game's renderer plus shading in creases and the film look. Returns the creases.</summary>
        private static ScriptableRendererFeature MakeRenderer(Material film)
        {
            AssetDatabase.DeleteAsset(Renderer);
            AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", Renderer);
            var renderer = Load<UniversalRendererData>(Renderer);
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

            var pipeline = new SerializedObject(Load<UniversalRenderPipelineAsset>(Pipeline));
            SerializedProperty renderers = pipeline.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = renderer;
            pipeline.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return creases;
        }

        private static void MakeScene(Material sky, ScriptableRendererFeature creases)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var site = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Model));
            Vector3 eye = Mark("Mark eye"), look = Mark("Mark look"), sunAt = Mark("Mark sun");
            Vector3 Mark(string name) => site.transform.Find(name).position;
            // Meters in Blender, east, north and up.
            Vector3 At(float x, float y, float z) => new Vector3(-x, z, -y);
            if (Vector3.Distance(eye, At(20, -46, 4)) > 0.01f) throw new Exception($"The camera came out at {eye}, so the axes aren't what this expects.");

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            var lens = new GameObject("Camera", typeof(AudioListener)).AddComponent<Camera>();
            lens.fieldOfView = 2 * Mathf.Atan(18f / 31 / 1.6f) * Mathf.Rad2Deg;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 20_000;
            lens.allowHDR = true;
            var extra = lens.gameObject.AddComponent<UniversalAdditionalCameraData>();
            extra.SetRenderer(1);
            extra.dithering = true;
            lens.transform.position = eye;
            lens.transform.LookAt(look);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex("#FFBE82");
            sun.intensity = 4.8f / Mathf.PI;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(-sunAt);
            RenderSettings.sun = sun;

            var mirror = new GameObject("Mirror").AddComponent<ReflectionProbe>();
            mirror.mode = ReflectionProbeMode.Realtime;
            mirror.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            mirror.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            mirror.resolution = 256;
            mirror.hdr = true;
            mirror.farClipPlane = 2000;
            mirror.size = Vector3.one * 2000;
            mirror.transform.position = At(9, -14, 7);

            var test = new GameObject("Look test").AddComponent<LookTest.LookTest>();
            var fields = new SerializedObject(test);
            fields.FindProperty("_lens").objectReferenceValue = lens;
            fields.FindProperty("_sun").objectReferenceValue = sun;
            fields.FindProperty("_mirror").objectReferenceValue = mirror;
            fields.FindProperty("_creases").objectReferenceValue = creases;
            Fill("_plants", Plants, (slot, name) => slot.objectReferenceValue = site.transform.Find(name).GetComponent<Renderer>());
            var views = new (string Name, Vector3 From, Vector3 To)[]
            {
                ("Postcard", eye, look),
                ("In the grass", At(-34, -30, 1.6f), At(0, 0, 9)),
                ("On the pad", At(9, -13, 1.8f), At(-2, 2, 11)),
                ("From above", At(70, -95, 60), At(-10, 40, 0)),
            };
            Fill("_views", views, (slot, view) =>
            {
                slot.FindPropertyRelative("Name").stringValue = view.Name;
                slot.FindPropertyRelative("From").vector3Value = view.From;
                slot.FindPropertyRelative("To").vector3Value = view.To;
            });
            fields.ApplyModifiedPropertiesWithoutUndo();
            void Fill<T>(string field, T[] values, Action<SerializedProperty, T> set)
            {
                SerializedProperty list = fields.FindProperty(field);
                list.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++) set(list.GetArrayElementAtIndex(i), values[i]);
            }

            EditorSceneManager.SaveScene(scene, SceneFile);
            if (EditorBuildSettings.scenes.All(s => s.path != SceneFile))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(SceneFile, true)).ToArray();
        }

        private static Material Make(string name, string shader)
        {
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException(path);
        }

        private static Color Hex(string text) => ColorUtility.TryParseHtmlString(text, out Color color) ? color : throw new FormatException(text);
    }
}
