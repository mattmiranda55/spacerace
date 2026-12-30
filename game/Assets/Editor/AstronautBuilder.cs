using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceRace.Editor
{
    /// <summary>Turns what art/astronaut's light.py saved into astronauts the game can show.</summary>
    public static class AstronautBuilder
    {
        private const string Folder = ArtBuilder.Folder + "Astronaut/";
        /// <summary>How much of the picture's height an astronaut fills when the next, lighter model takes over. The last one is when it's gone.</summary>
        private static readonly float[] Switches = { 0.35f, 0.13f, 0.004f };

        [MenuItem("Space Race/Build astronauts")]
        public static void Build()
        {
            var paints = ArtBuilder.Load<Paints>(ArtBuilder.PaintsFile);
            Fill(paints);
            EditorUtility.SetDirty(paints);
            AssetDatabase.SaveAssets();
        }

        public static void Fill(Paints paints)
        {
            Material smoke = Glass("Launch visor", new Color(0.96f, 0.86f, 0.74f), 0.02f, 0.66f, 0.05f), gold = Glass("Sun visor", new Color(0.91f, 0.66f, 0.28f), 0.6f, 0.3f, 0.08f),
                bubble = Glass("Bubble", Color.white, 0, 0.92f, 0.04f);
            paints.LaunchSuit = Import("Launch suit", new Dictionary<string, Material> { ["Astronaut visor"] = smoke });
            paints.SpacewalkSuit = Import("Spacewalk suit", new Dictionary<string, Material> { ["Spacewalk sun visor"] = gold, ["Spacewalk bubble"] = bubble });
        }

        internal static Material Glass(string name, Color shine, float mirror, float through, float rough)
        {
            Material glass = ArtBuilder.Make(name, "Space Race/Visor");
            glass.SetColor("_Shine", shine);
            glass.SetFloat("_Mirror", mirror);
            glass.SetFloat("_Through", through);
            glass.SetFloat("_Rough", rough);
            return glass;
        }

        private static Suit Import(string name, Dictionary<string, Material> paints)
        {
            for (int level = 0; level < Switches.Length; level++)
            {
                string part = $"{name}_LOD{level}";
                Material cloth = ArtBuilder.Make(part, "Space Race/Suit");
                cloth.SetTexture("_Color", Picture(part + " color", true, TextureImporterFormat.BC7));
                cloth.SetTexture("_Normal", Picture(part + " normal", false, TextureImporterFormat.BC5));
                cloth.SetTexture("_Surface", Picture(part + " surface", false, TextureImporterFormat.BC7));
                paints.Add(part, cloth);
            }

            string file = Folder + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(file);
            importer.importCameras = importer.importLights = false;
            importer.importAnimation = true;
            // The game takes the helmet out of the way of the astronaut's own eyes.
            importer.isReadable = name.StartsWith("Spacewalk");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            // Turned on, the astronaut would look backward.
            importer.bakeAxisConversion = false;
            foreach (KeyValuePair<string, Material> paint in paints)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), paint.Key), paint.Value);
            // Blender puts the skeleton's name in front of each clip's.
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips) clip.name = clip.name.Split('|').Last();
            importer.clipAnimations = clips;
            ArtBuilder.Reimport(importer);

            AnimationClip[] poses = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(clip => !clip.name.StartsWith("__")).ToArray();
            string kind = name.Split(' ')[0];
            return new Suit { Model = Ready(name, ArtBuilder.Load<GameObject>(file), poses.Single(pose => pose.name == "Stand")), Poses = poses, Moves = ImportMoves(kind + " moves").Concat(ImportMoves(kind + " floats")).ToArray() };
        }

        /// <summary>The clips that art/astronaut/moves.py and float.py made, which come without a body.</summary>
        private static AnimationClip[] ImportMoves(string name)
        {
            string file = Folder + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(file);
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = false;
            // Without this Unity leaves out the top of the skeleton, and the clips would look for bones that aren't there.
            importer.preserveHierarchy = true;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = clip.name.Split('|').Last();
                clip.loopTime = clip.name != "Jump" && clip.name != "Land";
            }
            importer.clipAnimations = clips;
            ArtBuilder.Reimport(importer);
            return AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(clip => !clip.name.StartsWith("__")).ToArray();
        }

        private static Texture Picture(string name, bool color, TextureImporterFormat format)
        {
            string file = Folder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            importer.textureType = format == TextureImporterFormat.BC5 ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = color;
            // The alpha is smoothness.
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.wrapMode = TextureWrapMode.Clamp;
            ArtBuilder.SetFormat(importer, 2048, format);
            return ArtBuilder.Load<Texture>(file);
        }

        /// <summary>The model with its three levels set up, saved so the game can copy it.</summary>
        private static GameObject Ready(string name, GameObject model, AnimationClip stand)
        {
            var thing = (GameObject)PrefabUtility.InstantiatePrefab(model);
            // The file holds whichever pose was saved last.
            stand.SampleAnimation(thing, 0);
            SkinnedMeshRenderer[] all = thing.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer one in all)
            {
                bool glass = one.sharedMaterial.shader.name == "Space Race/Visor";
                one.shadowCastingMode = glass ? ShadowCastingMode.Off : ShadowCastingMode.On;
                one.lightProbeUsage = LightProbeUsage.Off;
                one.reflectionProbeUsage = ReflectionProbeUsage.Off;
                one.skinnedMotionVectors = false;
            }
            LODGroup levels = thing.TryGetComponent(out LODGroup made) ? made : thing.AddComponent<LODGroup>();
            // Unity multiplies the size by this before it picks a level.
            float bias = QualitySettings.lodBias;
            levels.SetLODs(Switches.Select((size, level) => new LOD(Mathf.Min(size * bias, 0.99f - level * 0.01f), all.Where(one => one.name.EndsWith($"_LOD{level}")).ToArray<Renderer>())).ToArray());
            levels.RecalculateBounds();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(thing, Folder + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(thing);
            return saved;
        }
    }
}
