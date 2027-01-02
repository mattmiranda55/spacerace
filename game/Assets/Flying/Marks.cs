using System;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Marks spots on the ground with signs that are the same size from any distance. A spot outside the picture
    /// gets a faint sign on the edge nearest to it.
    /// </summary>
    public sealed class Marks
    {
        private const int Pixels = 64;
        /// <summary>Share of the picture, from the bottom, that the overlay covers.</summary>
        private const float Overlaid = 0.31f;
        private static readonly Color PadColor = Color.white, LandingColor = new Color(1, 0.85f, 0.2f);

        private readonly Texture2D _ring = Sign((x, y) => Math.Abs(Math.Sqrt(x * x + y * y) - 0.8));
        private readonly Texture2D _cross = Sign((x, y) => Math.Max(Math.Abs(Math.Abs(x) - Math.Abs(y)) * 0.7, Math.Max(Math.Abs(x), Math.Abs(y)) - 0.8));

        public void Pad(Vec3d spot, FlightView view) => Draw(_ring, PadColor, spot, view);

        public void Landing(Vec3d spot, FlightView view) => Draw(_cross, LandingColor, spot, view);

        /// <summary>A station's port has a sign on it from this far, in meters, until the visitor is this close.</summary>
        private const double PortFrom = 60_000, PortTo = 12;
        /// <summary>The port that something is on its way to.</summary>
        /// <param name="station">Where it's drawn. The flight itself is up to a step ahead of that, and a station goes about 45 m in one.</param>
        public void Port(Dock dock, Placement station, FlightView view)
        {
            if (dock.Free && dock.Distance < PortFrom && dock.Distance > PortTo) Draw(_ring, LandingColor, station.PointAt(dock.Port.At), view);
        }

        /// <summary>What a robot arm's hand is on its way to.</summary>
        public void Spot(Vec3d spot, FlightView view) => Draw(_ring, LandingColor, spot, view);

        private static void Draw(Texture2D sign, Color color, Vec3d spot, FlightView view)
        {
            Vector3 seen = view.Lens.transform.InverseTransformPoint(ToUnity.Position(spot, view.Chase.Position));
            float tall = Mathf.Tan(view.Lens.fieldOfView * Mathf.Deg2Rad / 2);
            float line = Screen.height / 36f, halfWidth = Screen.width / 2f - line * 2, up = Screen.height / 2f - line * 2, down = Screen.height * (0.5f - Overlaid);
            var at = new Vector2(seen.x, -seen.y) * (Screen.height / 2f / tall);
            float over = Mathf.Max(Mathf.Abs(at.x) / halfWidth, at.y < 0 ? -at.y / up : at.y / down);
            // Behind the camera or outside the picture: as far that way as fits.
            bool inView = seen.z > 0 && over <= seen.z;
            at = inView ? at / seen.z : at / over;
            at += new Vector2(Screen.width / 2f, Screen.height / 2f);

            if (!inView) color.a = 0.5f;
            float size = line * 1.4f;
            GUI.color = color;
            GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), sign);
            GUI.color = Color.white;
        }

        /// <summary>Draws where the distance to a line is small. Coordinates run from -1 to 1.</summary>
        private static Texture2D Sign(Func<double, double, double> away)
        {
            const double half = 0.1, soft = 2.0 / Pixels;
            var pixels = new Color32[Pixels * Pixels];
            for (int i = 0; i < pixels.Length; i++)
            {
                double x = (i % Pixels + 0.5) * 2 / Pixels - 1, y = (i / Pixels + 0.5) * 2 / Pixels - 1;
                pixels[i] = new Color32(255, 255, 255, (byte)(255 * Math.Clamp((half - away(x, y)) / soft + 0.5, 0, 1)));
            }
            var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
