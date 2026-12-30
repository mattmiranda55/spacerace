using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>The four seats, the air in the cabin, and how its skin holds up.</summary>
    internal sealed class CabinSheet : BigSheet
    {
        private readonly VisualElement _seated;
        private readonly Drawn _shapes;
        private readonly Label _shield, _hull;
        private (float shield, float hull) _skin;

        public CabinSheet(Paints paints) : base("cabin")
        {
            Backing(paints.CabinBack);
            _seated = Backing(paints.CabinSeatedBack);
            _shapes = Shapes(p =>
            {
                foreach (var (x, share, color) in new[] { (1244f, _skin.shield, Green), (1588f, _skin.hull, Blue) })
                    if (share > 0.02f) Box(p, x - 118, 912, 236 * share, 14, 7, null, color);
            });
            _shield = Number(1244, 862, 68, "%", 32, Dim, From.Middle);
            _hull = Number(1588, 862, 68, "%", 32, Dim, From.Middle);
            AddFoot();
        }

        public void Show(CrewReadout crew, Flight.Flight flight)
        {
            _seated.style.display = crew.Now.Seated ? DisplayStyle.Flex : DisplayStyle.None;
            var (shield, hull) = crew.Skin;
            _skin = ((float)shield, (float)hull);
            Say(_shield, FormattableString.Invariant($"{Math.Floor(shield * 100):F0}"));
            Say(_hull, FormattableString.Invariant($"{Math.Floor(hull * 100):F0}"));
            Foot(crew.Doing, Bearing.At(flight).ToString(), crew.Now.Clock);
            _shapes.MarkDirtyRepaint();
        }
    }

    /// <summary>A tablet clipped over the panel, with a list on it.</summary>
    internal abstract class TabletSheet : Sheet
    {
        protected static readonly Color Past = new Color32(0x8b, 0x95, 0xab, 255), Page0 = new Color32(0x0c, 0x12, 0x20, 255);
        private readonly Label _title, _corner;
        protected readonly Drawn Marks;

        protected TabletSheet(string name) : base(name, 680, 980, 0.75f)
        {
            Page.style.backgroundColor = Page0;
            var bar = new VisualElement();
            (bar.style.position, bar.style.width, bar.style.height, bar.style.backgroundColor) = (Position.Absolute, Wide, 74, (Color)new Color32(0xe9, 0xe4, 0xd6, 255));
            Page.Add(bar);
            _title = Text(34, 39, 38, new Color32(0x1c, 0x22, 0x30, 255), bold: true);
            _corner = Text(Wide - 34, 39, 30, new Color32(0x6a, 0x6f, 0x7c, 255), From.Right);
            Marks = Shapes(Draw);
        }

        protected void Head(string title, string corner)
        {
            Say(_title, title);
            Say(_corner, corner);
            Marks.MarkDirtyRepaint();
        }

        protected abstract void Draw(Painter2D p);
    }

    /// <summary>What to do on the way up or home, ticked off as the flight does it.</summary>
    internal sealed class ChecklistSheet : TabletSheet
    {
        private const int Most = 11;
        private readonly Label[] _names = new Label[Most];
        private IReadOnlyList<Line> _steps = Array.Empty<Line>();

        public ChecklistSheet() : base("tablet")
        {
            for (int i = 0; i < Most; i++) _names[i] = Text(98, 132 + i * 76, 34, White);
        }

        public void Show(CrewReadout crew)
        {
            _steps = crew.Checklist;
            int done = 0, next = -1;
            for (int i = 0; i < _steps.Count; i++)
                if (_steps[i].Done) done++;
                else if (next < 0) next = i;
            for (int i = 0; i < Most; i++) Say(_names[i], i < _steps.Count ? _steps[i].Name : "", i < _steps.Count && _steps[i].Done ? Past : i == next ? Gold : White);
            Head(crew.ListTitle, $"{done} of {_steps.Count}");
        }

        protected override void Draw(Painter2D p)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                float y = 132 + i * 76;
                Box(p, 34, y - 20, 40, 40, 8, _steps[i].Done ? Green : new Color32(0x76, 0x82, 0x9c, 255), null, 4);
                if (_steps[i].Done) Stroke(p, Green, 5, new Vector2(43, y), new Vector2(52, y + 9), new Vector2(66, y - 10));
                Stroke(p, new Color32(0x26, 0x30, 0x46, 255), 2, new Vector2(34, y + 38), new Vector2(Wide - 34, y + 38));
            }
        }
    }

    /// <summary>What happened on this flight and when, and what comes next.</summary>
    internal sealed class TodaySheet : TabletSheet
    {
        private const int Most = 10, Above = 6;
        private readonly Label[] _times = new Label[Most], _names = new Label[Most];
        private int _shown, _last;

        public TodaySheet() : base("timeline")
        {
            for (int i = 0; i < Most; i++)
            {
                _times[i] = Text(166, 134 + i * 86, 31, White, From.Right);
                _names[i] = Text(236, 134 + i * 86, 36, White);
            }
        }

        public void Show(CrewReadout crew, List<(double? time, string name, bool done)> rows)
        {
            int last = rows.FindLastIndex(row => row.done), from = Mathf.Clamp(last - Above, 0, Mathf.Max(rows.Count - Most, 0));
            (_shown, _last) = (Mathf.Min(rows.Count - from, Most), last - from);
            for (int i = 0; i < Most; i++)
            {
                bool used = i < _shown;
                Say(_times[i], used && rows[from + i].time is double time ? CrewReadout.Clock(time) : "", i < _last ? Past : White);
                Say(_names[i], used ? rows[from + i].name : "", i < _last ? Past : i == _last ? Gold : White);
            }
            Head("Today", crew.Now.Clock is double clock ? "E " + CrewReadout.Clock(clock) : "");
        }

        protected override void Draw(Painter2D p)
        {
            if (_shown == 0) return;
            float End(int row) => 134 + row * 86;
            Stroke(p, new Color32(0x33, 0x40, 0x5c, 255), 6, new Vector2(196, 118), new Vector2(196, End(_shown - 1)));
            if (_last >= 0) Stroke(p, Blue, 6, new Vector2(196, 118), new Vector2(196, End(_last)));
            for (int i = 0; i < _shown; i++)
            {
                var at = new Vector2(196, End(i));
                Disc(p, at, i == _last ? 17 : 12, i < _last ? Blue : Page0);
                Ring(p, at, i == _last ? 17 : 12, i == _last ? Gold : i < _last ? Blue : Dim, 5);
            }
        }
    }
}
