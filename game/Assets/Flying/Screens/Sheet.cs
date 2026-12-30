using System;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SpaceRace.Flying
{
    /// <summary>
    /// What one of the screens in a cabin shows. Places on it are the ones in art/crew-cabin/displays/displays.html, where the screens were drawn first,
    /// and its picture of what never changes comes from there.
    /// </summary>
    internal abstract class Sheet : IDisposable
    {
        protected static readonly Color White = new Color32(0xf3, 0xef, 0xe4, 255), Dim = new Color32(0x8f, 0xa3, 0xc8, 255), Blue = new Color32(0x5f, 0xb4, 0xff, 255),
            Green = new Color32(0x8d, 0xf0, 0x6a, 255), Gold = new Color32(0xff, 0xc0, 0x4d, 255), Red = new Color32(0xff, 0x6a, 0x45, 255), Edge = new Color32(0x58, 0x77, 0xb4, 255), Deep = new Color32(0x0b, 0x1a, 0x45, 255);

        protected enum From { Left, Middle, Right }

        private readonly UIDocument _document;
        protected readonly VisualElement Page;
        protected readonly float Wide, Tall;
        public readonly RenderTexture Picture;

        /// <param name="scale">Pixels in the picture for each one of the page.</param>
        protected Sheet(string name, int wide, int tall, float scale)
        {
            (Wide, Tall) = (wide, tall);
            // Seen from across the cabin it needs smaller copies of itself, or it shimmers.
            Picture = new RenderTexture(Mathf.RoundToInt(wide * scale), Mathf.RoundToInt(tall * scale), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Screen " + name, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp,
            };
            Picture.Create();
            _document = MenuLook.NewPicture("Screen " + name, Picture, scale);
            Page = new VisualElement { pickingMode = PickingMode.Ignore };
            Page.AddToClassList("sheet");
            (Page.style.width, Page.style.height) = (wide, tall);
            _document.rootVisualElement.Add(Page);
        }

        /// <summary>Nobody pays for a screen that nobody sees.</summary>
        public bool On { set => Page.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        /// <summary>Text with its middle at a height.</summary>
        /// <param name="x">Where it starts, ends or has its middle.</param>
        protected Label Text(float x, float y, float size, Color color, From from = From.Left, bool bold = false, string text = "")
        {
            const float room = 700;
            Label label = Widgets.Text(text, bold ? "sheet-bold" : "sheet-text");
            Page.Add(label);
            IStyle style = label.style;
            style.position = Position.Absolute;
            (style.fontSize, style.color, style.height, style.top) = (size, color, size * 1.6f, y - size * 0.8f);
            style.unityTextAlign = from switch { From.Left => TextAnchor.MiddleLeft, From.Middle => TextAnchor.MiddleCenter, _ => TextAnchor.MiddleRight };
            if (from == From.Right) style.right = Wide - x;
            else style.left = from == From.Left ? x : x - room / 2;
            if (from == From.Middle) style.width = room;
            return label;
        }

        /// <summary>A number with a smaller unit after it. Gives back the number.</summary>
        protected Label Number(float x, float y, float size, string unit, float unitSize, Color unitColor, From from)
        {
            const float room = 400;
            VisualElement row = Widgets.Box("sheet-row");
            Label number = Widgets.Text("", "sheet-text"), after = Widgets.Text(unit, "sheet-text");
            (number.style.fontSize, number.style.color) = (size, White);
            (after.style.fontSize, after.style.color, after.style.marginLeft, after.style.marginTop) = (unitSize, unitColor, 5, (size - unitSize) * 0.25f);
            row.Add(number);
            row.Add(after);
            (row.style.width, row.style.height, row.style.top) = (room, size * 1.6f, y - size * 0.8f);
            row.style.left = from == From.Right ? x - room : x - room / 2;
            row.style.justifyContent = from == From.Right ? Justify.FlexEnd : Justify.Center;
            Page.Add(row);
            return number;
        }

        protected VisualElement Backing(Texture picture)
        {
            var back = new VisualElement { pickingMode = PickingMode.Ignore };
            back.AddToClassList("drawn");
            back.style.backgroundImage = Background.FromTexture2D((Texture2D)picture);
            Page.Add(back);
            return back;
        }

        protected Drawn Shapes(Action<Painter2D> draw)
        {
            var shapes = new Drawn((painter, size) => draw(painter));
            Page.Add(shapes);
            return shapes;
        }

        /// <summary>Only says it when it's new, because a label that changes is laid out again.</summary>
        protected static void Say(Label label, string text, Color? color = null)
        {
            if (label.text != text) label.text = text;
            if (color is Color c && label.style.color.value != c) label.style.color = c;
        }

        // The same few shapes the pictures are drawn with. Angles are in degrees, clockwise from the right.

        protected static Vector2 At(Vector2 middle, float far, float angle) => middle + far * new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

        protected static void Stroke(Painter2D p, Color color, float width, params Vector2[] points)
        {
            (p.strokeColor, p.lineWidth, p.lineJoin, p.lineCap) = (color, width, LineJoin.Round, LineCap.Round);
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.Stroke();
        }

        protected static void Ring(Painter2D p, Vector2 at, float radius, Color color, float width, float from = 0, float to = 360)
        {
            (p.strokeColor, p.lineWidth, p.lineCap) = (color, width, LineCap.Butt);
            p.BeginPath();
            p.Arc(at, radius, from, to);
            p.Stroke();
        }

        protected static void Disc(Painter2D p, Vector2 at, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(at, radius, 0, 360);
            p.Fill();
        }

        protected static void Box(Painter2D p, float x, float y, float w, float h, float r, Color? edge, Color? fill, float width = 2)
        {
            r = Mathf.Min(r, w / 2, h / 2);
            p.BeginPath();
            p.Arc(new Vector2(x + r, y + r), r, 180, 270);
            p.Arc(new Vector2(x + w - r, y + r), r, 270, 360);
            p.Arc(new Vector2(x + w - r, y + h - r), r, 0, 90);
            p.Arc(new Vector2(x + r, y + h - r), r, 90, 180);
            p.ClosePath();
            if (fill is Color inside)
            {
                p.fillColor = inside;
                p.Fill();
            }
            if (!(edge is Color color)) return;
            (p.strokeColor, p.lineWidth) = (color, width);
            p.Stroke();
        }

        /// <summary>The ground in a round window, for someone who looks at the horizon through it.</summary>
        /// <param name="down">How far below the middle the horizon is.</param>
        /// <param name="roll">How far they're rolled to the right, in degrees.</param>
        protected static void Ground(Painter2D p, Vector2 middle, float radius, float down, float roll, Color color)
        {
            if (down >= radius) return;
            float side = down <= -radius ? -90 : Mathf.Asin(down / radius) * Mathf.Rad2Deg;
            p.fillColor = color;
            p.BeginPath();
            p.Arc(middle, radius, side - roll, 180 - side - roll);
            p.ClosePath();
            p.Fill();
        }

        /// <summary>A level line in that window, as much of it as fits, from one place across it to another.</summary>
        protected static void Level(Painter2D p, Vector2 middle, float radius, float down, float roll, float from, float to, Color color, float width)
        {
            if (Mathf.Abs(down) >= radius) return;
            float most = Mathf.Sqrt(radius * radius - down * down);
            (from, to) = (Mathf.Max(from, -most), Mathf.Min(to, most));
            if (from < to) Stroke(p, color, width, Turned(middle, from, down, roll), Turned(middle, to, down, roll));
        }

        protected static Vector2 Turned(Vector2 middle, float x, float y, float roll)
        {
            float a = -roll * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return middle + new Vector2(x * c - y * s, x * s + y * c);
        }

        public virtual void Dispose()
        {
            if (_document != null)
            {
                PanelSettings panel = _document.panelSettings;
                Object.Destroy(_document.gameObject);
                Object.Destroy(panel);
            }
            Picture.Release();
            Object.Destroy(Picture);
        }
    }

    /// <summary>One of the three big ones. They have the same line of facts along the bottom.</summary>
    internal abstract class BigSheet : Sheet
    {
        private Label _state = null!, _pointing = null!, _clock = null!;

        protected BigSheet(string name) : base(name, 1800, 1084, 0.75f) { }

        protected void AddFoot()
        {
            _state = Text(Wide * 0.40f, Tall - 30, 27, White, From.Middle);
            _pointing = Text(Wide * 0.60f, Tall - 30, 27, White, From.Middle);
            _clock = Text(Wide - 46, Tall - 41, 28, White, From.Right);
        }

        protected void Foot(string state, string pointing, double? clock)
        {
            Say(_state, state);
            Say(_pointing, pointing);
            Say(_clock, clock is double seconds ? "E " + CrewReadout.Clock(seconds) : "");
        }
    }
}
