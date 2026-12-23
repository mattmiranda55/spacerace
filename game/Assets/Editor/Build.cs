using System;
using System.IO;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace SpaceRace.Editor
{
    public static class Build
    {
        private const string Root = "..";
        private const string App = Root + "/out/SpaceRace.app";

        /// <summary>Run with: Unity -batchmode -quit -projectPath game -executeMethod SpaceRace.Editor.Build.Mac</summary>
        [MenuItem("Space Race/Build Mac app")]
        public static void Mac()
        {
            PlayerSettings.bundleVersion = XDocument.Load(Root + "/Directory.Build.props").Root!.Element("PropertyGroup")!.Element("Version")!.Value;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                locationPathName = App,
                target = BuildTarget.StandaloneOSX,
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception($"Build {report.summary.result}.");

            string data = App + "/Contents/Resources/Data/StreamingAssets/data";
            Directory.CreateDirectory(data);
            foreach (string file in Directory.GetFiles(Root + "/data", "*.json"))
                File.Copy(file, Path.Combine(data, Path.GetFileName(file)), true);

            // The fonts' licenses ask for a copy of themselves beside the fonts.
            string licenses = App + "/Contents/Resources/Data/StreamingAssets/font licenses";
            Directory.CreateDirectory(licenses);
            foreach (string file in Directory.GetFiles("Assets/Menus/Fonts", "*.txt"))
                File.Copy(file, Path.Combine(licenses, Path.GetFileName(file)), true);
        }
    }
}
