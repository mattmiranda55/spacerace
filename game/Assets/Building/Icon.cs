using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Building
{
    /// <summary>A line drawing on a 24 by 24 grid, in the color its text would be.</summary>
    public sealed class Icon : VisualElement
    {
        // M, L, H, V, C and Z as in SVG, all from the top left corner. O is an arc: middle, radius, first and last angle.
        public const string
            Place = "M12 3V14M8 10L12 14L16 10M4 20H20",
            Move = "M12 2V22M2 12H22M9 5L12 2L15 5M9 19L12 22L15 19M5 9L2 12L5 15M19 9L22 12L19 15",
            Turn = "O12 12 8 0 312M20 3V8H15",
            Snap = "M6 3V12O12 12 6 180 0V3H14V12O12 12 2 0 180V3ZM6 7H10M14 7H18",
            Fairing = "M10 3C6 7 5 11 5 17H10ZM14 3C18 7 19 11 19 17H14ZM6 21H18",
            Undo = "M4 9H14O14 14 5 -90 90H10M8 5L4 9L8 13",
            Redo = "M20 9H10O10 14 5 270 90H14M16 5L20 9L16 13",
            Save = "M5 4H16L19 7V20H5ZM8 4V9H15V4M8 20V14H16V20",
            Open = "M3 6H9L11 9H21V19H3Z",
            New = "M6 3H14L18 7V21H6ZM14 3V7H18M12 11V17M9 14H15",
            Launch = "M12 2C16 6 16 11 15 16H9C8 11 8 6 12 2ZM9 12L5 16V20L9 17M15 12L19 16V20L15 17M12 19V22",
            Leave = "M10 4H4V20H10M9 12H20M16 8L20 12L16 16",
            Bin = "M4 7H20M9 7V4H15V7M6 7L7 21H17L18 7M10 11V17M14 11V17",
            Stack = "M4 4H14V8H4ZM4 10H14V14H4ZM4 16H14V20H4ZM19 4V8M19 10V14M19 16V20",
            Split = "M12 1C15 4 15 6 15 8H9C9 6 9 4 12 1ZM4 11.5H20M9 15H15V22H9Z";

        private readonly string _path;

        public Icon(string path)
        {
            _path = path;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float scale = contentRect.width / 24;
            if (!(scale > 0)) return;
            Painter2D painter = context.painter2D;
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = 2.1f * scale;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            var at = Vector2.zero;
            int i = 0;
            while (i < _path.Length)
            {
                char command = _path[i++];
                switch (command)
                {
                    case 'M': painter.MoveTo((at = Point()) * scale); break;
                    case 'L': painter.LineTo((at = Point()) * scale); break;
                    case 'H': painter.LineTo((at = new Vector2(Number(), at.y)) * scale); break;
                    case 'V': painter.LineTo((at = new Vector2(at.x, Number())) * scale); break;
                    case 'C': painter.BezierCurveTo(Point() * scale, Point() * scale, (at = Point()) * scale); break;
                    case 'Z': painter.ClosePath(); break;
                    case 'O':
                        Vector2 middle = Point();
                        float radius = Number(), from = Number(), to = Number();
                        if (at == Vector2.zero) painter.MoveTo(Round(from) * scale);
                        painter.Arc(middle * scale, radius * scale, from, to, to < from ? ArcDirection.CounterClockwise : ArcDirection.Clockwise);
                        at = Round(to);
                        break;
                    default: throw new FormatException($"An icon can't have {command} in it: {_path}");

                    Vector2 Round(float angle) => middle + radius * new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                }
            }
            painter.Stroke();

            Vector2 Point() => new Vector2(Number(), Number());

            float Number()
            {
                while (_path[i] == ' ') i++;
                int start = i;
                while (i < _path.Length && (char.IsDigit(_path[i]) || _path[i] == '.' || _path[i] == '-')) i++;
                return float.Parse(_path.Substring(start, i - start), CultureInfo.InvariantCulture);
            }
        }
    }
}
