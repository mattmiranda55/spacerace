using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Someone on the large ship's ladder: feet on its steps and hands on its rails, one of each at a time. Its shape is in art/ship-cabin/deck.py.</summary>
    public sealed class LadderClimber
    {
        /// <summary>How far apart its steps are, in meters, and how many there are up to the deck.</summary>
        public const float Rung = 0.27f;
        private const int Rungs = 10;
        /// <summary>Its middle, where it stands on the floor, and how much closer to the windows it gets with every meter up.</summary>
        private const float Across = -2.75f, Foot = 0.74f, Slope = 0.2963f;
        /// <summary>The rails are this far to each side and in front of it. There's nothing to hold below or above these heights.</summary>
        private const float RailAside = 0.30f, RailAhead = 0.09f, RailLow = 0.80f, RailHigh = 3.68f;
        /// <summary>An ankle is this far in front of its step, above it and to the side.</summary>
        private const float AnkleAhead = 0.13f, AnkleAside = 0.11f;
        /// <summary>A hand holds on this far above the step of the foot that moves with it, and a foot swings out this far on the way.</summary>
        private const float HandsAbove = 1.25f, SwingsOut = 0.07f;
        private const float Curls = 58, Thumb = 26;

        private readonly AstronautMover _body;
        private readonly Limbs _limbs;
        private readonly float _ankleHigh;

        public LadderClimber(AstronautMover body)
        {
            _body = body;
            _limbs = new Limbs(body);
            _ankleHigh = body.Model.Root.InverseTransformPoint(_limbs.Left.Ankle).y;
        }

        private static float At(float height) => Foot - Slope * height;

        /// <summary>Puts hands and feet on the ladder, once the body is where it belongs in the scene.</summary>
        /// <param name="feet">Where the body stands in the cabin, facing the windows.</param>
        /// <param name="how">From 0 for standing at the ladder to 1 for being on it.</param>
        public void Climb(Vector3 feet, float how)
        {
            _body.StandStill();
            Transform root = _body.Model.Root;
            float climbed = Mathf.Max(feet.y, 0) / Rung;
            foreach (Limbs.Side side in new[] { _limbs.Left, _limbs.Right })
            {
                var (step, swings) = Step(climbed, side.Way < 0 ? 0 : 1);
                float height = Mathf.Min(step, Rungs) * Rung;
                var ankle = new Vector3(Across - side.Way * AnkleAside, height + _ankleHigh, At(height) + AnkleAhead + SwingsOut * swings);
                Limbs.Step(side, Vector3.Lerp(side.Ankle, Scene(ankle), how), side.FootTurn, root.rotation * new Vector3(side.Way * 0.15f, 0.1f, 1));
            }
            foreach (Limbs.Side side in new[] { _limbs.Left, _limbs.Right })
            {
                // Each hand moves with the other side's foot.
                var (step, swings) = Step(climbed, side.Way < 0 ? 1 : 0);
                float height = Mathf.Clamp(step * Rung + HandsAbove, RailLow, RailHigh);
                var grip = new Vector3(Across - side.Way * RailAside, height, At(height) + RailAhead + 0.02f + SwingsOut * 0.6f * swings);
                // The palm is on the outside of the rail, and the fingers go over it and in.
                Vector3 along = root.rotation * new Vector3(-side.Way * 0.25f, 0.35f, 1).normalized, palm = Vector3.ProjectOnPlane(root.rotation * new Vector3(-side.Way, -0.2f, 0), along).normalized;
                Limbs.Hold(side, Scene(grip) - palm * 0.03f, along, palm, root.rotation * new Vector3(side.Way * 0.6f, -1, -0.4f), Curls * (1 - 0.6f * swings), Thumb, how);
            }

            Vector3 Scene(Vector3 cabin) => root.TransformPoint(Quaternion.Euler(0, 180, 0) * (cabin - feet));
        }

        /// <summary>Which step a foot is on, and how much it's in the middle of getting there. It takes every other one, and goes up while the other foot stands.</summary>
        /// <param name="first">The first step it stands on.</param>
        private static (float step, float swings) Step(float climbed, int first)
        {
            float pair = Mathf.Floor((climbed - first) / 2), part = climbed - first - pair * 2;
            // The first half of the time it moves up two, and after that it waits for the body to come along.
            float up = Mathf.SmoothStep(0, 1, part);
            return (first + 2 * (pair + up), part < 1 ? Mathf.Sin(Mathf.PI * part) : 0);
        }
    }
}
