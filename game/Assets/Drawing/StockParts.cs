using System.IO;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Reads data/ from the repository in the editor, and from the copy inside a built app.</summary>
    public static class StockParts
    {
        public static Catalog Load() => Catalog.FromJson(Read("parts.json"), Read("designs.json"));

        public static string Read(string file)
        {
            string data = Application.isEditor ? Path.Combine(Application.dataPath, "../../data") : Path.Combine(Application.streamingAssetsPath, "data");
            return File.ReadAllText(Path.Combine(data, file));
        }
    }
}
