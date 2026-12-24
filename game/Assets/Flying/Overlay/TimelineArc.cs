using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>The clock, under an arc that turns as time passes. Now is at the top, what's done is on the left.</summary>
    public sealed class TimelineArc : VisualElement
    {
        private const float Radius = 300, Dot = 8, OutsideAway = 21, InsideAway = 35, LetterWidth = 10.4f, LabelGap = 14, LabelWidth = 200, LabelHeight = 20;
        /// <summary>Degrees from the top where the arc leaves the screen, and where dots end up however far off they are.</summary>
        private const float End = 70, Farthest = 62;
        /// <summary>Seconds. A smaller number spreads out what's near now, and squeezes what isn't.</summary>
        private const double Spread = 95;
        private static readonly Vector2 Middle = new Vector2(400, 372);

        /// <summary>Which names win when two would overlap. The ones left out come last.</summary>
        private static readonly string[] Important = { Timeline.Crash, Timeline.Liftoff, Timeline.Landing, Timeline.Parted, Timeline.Deploy, Timeline.LandingBurn,
            Timeline.BoostBack, Timeline.Meco, Timeline.SecondBurn };

        private readonly Drawn _arc;
        private readonly Figures _clock = new Figures(54, "clock");
        private readonly Label _name = Widgets.Text("", "mission-name"), _faster = Widgets.Text("", "faster");
        private readonly List<Label> _labels = new List<Label>();
        private readonly List<(float from, float to, bool inside)> _taken = new List<(float, float, bool)>();
        private List<Milestone> _milestones = new List<Milestone>();
        private double _now;

        public TimelineArc()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("timeline");
            _arc = new Drawn(Draw);
            Add(_arc);
            Add(_clock);
            Add(_name);
            Add(_faster);
        }

        public void Name(string name)
        {
            if (_name.text != name) _name.text = name;
        }

        /// <param name="now">Seconds since the engines first lit.</param>
        public void Show(List<Milestone> milestones, double now, string faster)
        {
            milestones.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : a.Time.CompareTo(b.Time));
            _milestones = milestones;
            _now = now;
            int seconds = now < 0 ? (int)Math.Ceiling(-now) : (int)now;
            _clock.Show($"T{(now < 0 ? '-' : '+')}{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}");
            if (_faster.text != faster) _faster.text = faster;
            PlaceLabels();
            _arc.MarkDirtyRepaint();
        }

        private static int Rank(Milestone milestone)
        {
            int at = Array.IndexOf(Important, milestone.Name);
            return at < 0 ? Important.Length : at;
        }

        private float Angle(double time)
        {
            double away = time - _now;
            return (float)(Math.Sign(away) * Farthest * (1 - Math.Exp(-Math.Abs(away) / Spread)));
        }

        /// <summary>The booster's names go inside the arc once there are two halves, so they stay apart from the other half's.</summary>
        private void PlaceLabels()
        {
            _taken.Clear();
            bool twoHalves = _milestones.Exists(m => m.Half == MissionHalf.Upper) && _milestones.Exists(m => m.Half == MissionHalf.Booster);
            for (int i = 0; i < Math.Max(_milestones.Count, _labels.Count); i++)
            {
                if (i == _labels.Count)
                {
                    Label made = Widgets.Text("", "milestone");
                    _labels.Add(made);
                    Add(made);
                }
                Label label = _labels[i];
                label.style.display = i < _milestones.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= _milestones.Count) continue;
                Milestone milestone = _milestones[i];
                bool inside = twoHalves && milestone.Half == MissionHalf.Booster;
                float angle = Angle(milestone.Time), radius = Radius + (inside ? -InsideAway : OutsideAway);
                float half = (milestone.Name.Length * LetterWidth + LabelGap) / 2 / radius * Mathf.Rad2Deg;
                bool free = !_taken.Exists(t => t.inside == inside && t.from < angle + half && t.to > angle - half);
                if (free) _taken.Add((angle - half, angle + half, inside));
                if (label.text != milestone.Name) label.text = milestone.Name;
                label.style.opacity = !free ? 0 : milestone.Done ? 0.6f : 1;
                Vector2 at = FlightOverlay.Around(Middle, radius, angle);
                label.style.translate = new Translate(at.x - LabelWidth / 2, at.y - LabelHeight / 2);
                label.style.rotate = new Rotate(angle);
            }
        }

        private void Draw(Painter2D painter, Vector2 size)
        {
            painter.lineWidth = 4;
            Dial.Arc(painter, Middle, Radius, 0, End, FlightOverlay.Faint);
            Dial.Arc(painter, Middle, Radius, -End, 0, FlightOverlay.Cream);
            painter.lineWidth = 3;
            painter.strokeColor = FlightOverlay.Cream;
            // Most important last, so it's on top.
            for (int i = _milestones.Count - 1; i >= 0; i--)
            {
                painter.fillColor = _milestones[i].Done ? FlightOverlay.Cream : FlightOverlay.Dark;
                painter.BeginPath();
                painter.Arc(FlightOverlay.Around(Middle, Radius, Angle(_milestones[i].Time)), Dot, 0, 360);
                painter.ClosePath();
                painter.Fill();
                painter.Stroke();
            }
            Vector2 top = Middle - new Vector2(0, Radius - 9);
            Drawn.Polygon(painter, MenuLook.Mustard, top, top + new Vector2(8, 14), top + new Vector2(-8, 14));
        }
    }
}
