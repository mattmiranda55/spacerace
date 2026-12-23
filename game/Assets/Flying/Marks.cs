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
        private static readonly Color PadColor = Color.white, LandingColor = new Color(1, 0.85f, 0.2f);

        private readonly Texture2D _ring = Sign((x, y) => Math.Abs(Math.Sqrt(x * x + y * y) - 0.8));
        private readonly Texture2D _cross = Sign((x, y) => Math.Max(Math.Abs(Math.Abs(x) - Math.Abs(y)) * 0.7, Math.Max(Math.Abs(x), Math.Abs(y)) - 0.8));

        public void Pad(Vec3d spot, FlightView view, Instruments instruments) => Draw(_ring, "Pad", "Pad, out of view", PadColor, spot, view, instruments, -1.1f);

        public void Landing(Vec3d spot, FlightView view, Instruments instruments) => Draw(_cross, "Lands here", "Lands here, out of view", LandingColor, spot, view, instruments, 0.1f);

        private static void Draw(Texture2D sign, string name, string nameOutside, Color color, Vec3d spot, FlightView view, Instruments instruments, float textRise)
        {
            Vector3 seen = view.Lens.transform.InverseTransformPoint(ToUnity.Position(spot, view.Chase.Position));
            float tall = Mathf.Tan(view.Lens.fieldOfView * Mathf.Deg2Rad / 2);
            float line = instruments.Line, halfWidth = Screen.width / 2f - line * 2, halfHeight = Screen.height / 2f - line * 2;
            var at = new Vector2(seen.x, -seen.y) * (Screen.height / 2f / tall);
            float over = Mathf.Max(Mathf.Abs(at.x) / halfWidth, Mathf.Abs(at.y) / halfHeight);
            // Behind the camera or outside the picture: as far that way as fits.
            bool inView = seen.z > 0 && over <= seen.z;
            at = inView ? at / seen.z : at / over;
            at += new Vector2(Screen.width / 2f, Screen.height / 2f);

            if (!inView)
            {
                name = nameOutside;
                color.a = 0.5f;
            }
            float size = line * 1.4f;
            GUI.color = color;
            GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), sign);
            GUI.color = Color.white;
            float side = at.x > Screen.width - line * 9 ? -line * 8 : size * 0.6f;
            instruments.DrawText(at.x + side, at.y + textRise * line, name, color);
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
