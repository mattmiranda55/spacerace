using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Menus
{
    /// <summary>A shape style sheets can't make. It fills its parent and lets clicks through.</summary>
    public sealed class Drawn : VisualElement
    {
        /// <param name="draw">Gets the size it has to fill.</param>
        public Drawn(Action<Painter2D, Vector2> draw)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("drawn");
            generateVisualContent += context =>
            {
                if (contentRect.width >= 1 && contentRect.height >= 1) draw(context.painter2D, contentRect.size);
            };
        }

        public static void Polygon(Painter2D painter, Color color, params Vector2[] corners)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(corners[0]);
            for (int i = 1; i < corners.Length; i++) painter.LineTo(corners[i]);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
