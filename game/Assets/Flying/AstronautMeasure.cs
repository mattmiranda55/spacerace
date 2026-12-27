using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Measuring;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>Stands astronauts beside the hopper, saves pictures of them and times frames with none, two and eight in view. Quits when it's done.</summary>
    public sealed class AstronautMeasure : MeasureRun
    {
        public const string Argument = "-astronauts";

        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Nobody = new FrameTimer.Speed(), Two = new FrameTimer.Speed(), Eight = new FrameTimer.Speed();
            public bool LostFocus, Passed;
        }

        private const double TimedFor = 10, EyeHeight = 1.66;
        private HopperFlight _hopper = null!;
        private Paints _paints = null!;
        private readonly List<AstronautModel> _crew = new List<AstronautModel>();

        public void Begin(HopperFlight hopper, Paints paints, string path)
        {
            _hopper = hopper;
            _paints = paints;
            base.Begin(hopper, path);
        }

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            _hopper.ShowOverlay(false);
            ChaseCamera chase = _hopper.View.Chase;
            chase.Distance = 15;
            chase.Pitch = 0;
            chase.Focus = 1.5;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            // The rocket's own middle isn't on the ground.
            chase.Focus += EyeHeight - CelestialBody.Earth.Altitude(chase.Position);
            yield return null;
            var results = new Results();
            yield return Picture("00 nobody");
            yield return Timed(speed => results.Nobody = speed);

            Stand(_paints.LaunchSuit, "Stand", 3.4f, -0.75f, 20);
            Stand(_paints.SpacewalkSuit, "Stand", 3.4f, 0.75f, -20);
            yield return Picture("01 both");
            yield return Timed(speed => results.Two = speed);
            foreach (AstronautModel one in _crew) one.Visor(1);
            yield return Picture("02 visors up");
            Clear();

            Stand(_paints.LaunchSuit, "Stand", 0.95f, 0, 25).Visor(1);
            yield return Picture("03 launch suit close");
            Clear();
            Stand(_paints.SpacewalkSuit, "Stand", 1.05f, 0, 25).Visor(1);
            yield return Picture("04 spacewalk suit close");
            Clear();

            for (int i = 0; i < _paints.LaunchSuit.Poses.Length; i++) Stand(_paints.LaunchSuit, _paints.LaunchSuit.Poses[i].name, 4.5f, (i - 1.5f) * 1.6f, 25);
            yield return Picture("05 launch suit poses");
            Clear();
            for (int i = 0; i < _paints.SpacewalkSuit.Poses.Length; i++) Stand(_paints.SpacewalkSuit, _paints.SpacewalkSuit.Poses[i].name, 5, (i - 2) * 1.6f, 25);
            yield return Picture("06 spacewalk suit poses");
            Clear();
            // One pair for each level of detail.
            for (int i = 0; i < 6; i++)
            {
                float ahead = new[] { 3, 7, 14 }[i / 2];
                Stand(i % 2 == 0 ? _paints.LaunchSuit : _paints.SpacewalkSuit, "Stand", ahead, ahead * (i - 2.5f) * 0.32f, i < 2 ? 180 : 25);
            }
            yield return Picture("07 from behind and farther");
            Clear();

            // All of them near enough for the most detailed models.
            for (int i = 0; i < 8; i++) Stand(i % 2 == 0 ? _paints.LaunchSuit : _paints.SpacewalkSuit, "Walk", i < 4 ? 2.6f : 3.4f, (i % 4 - 1.5f) * 0.95f + (i < 4 ? 0 : 0.45f), 30);
            yield return Picture("08 eight");
            yield return Timed(speed => results.Eight = speed);

            results.LostFocus = LostFocus;
            results.Passed = new[] { results.Nobody, results.Two, results.Eight }.All(speed => speed.Slowest1PercentMs < 17.5);
            results.Save(SavePath);
            Debug.Log($"Astronauts {(results.Passed ? "kept up" : "FAILED")}: {SavePath}");
            Application.Quit(results.Passed ? 0 : 1);
        }

        /// <summary>Puts one on the ground, some meters ahead of the camera and to its right.</summary>
        /// <param name="turned">Degrees away from looking at the camera.</param>
        private AstronautModel Stand(Suit suit, string pose, float ahead, float right, float turned)
        {
            Transform lens = _hopper.View.Lens.transform, rocket = _hopper.View.Rocket.Root;
            Vector3 up = rocket.up, forward = Vector3.ProjectOnPlane(lens.forward, up).normalized;
            float height = (float)CelestialBody.Earth.Altitude(_hopper.View.Chase.Position);
            var one = new AstronautModel(suit);
            one.Root.SetPositionAndRotation(lens.position + forward * ahead + lens.right * right - up * height, Quaternion.AngleAxis(turned, up) * Quaternion.LookRotation(-forward, up));
            // The rocket stands still on the planet, so whatever hangs on it does too.
            one.Root.SetParent(rocket, true);
            one.Pose(pose);
            _crew.Add(one);
            return one;
        }

        private void Clear()
        {
            foreach (AstronautModel one in _crew) DestroyImmediate(one.Root.gameObject);
            _crew.Clear();
        }

        private static IEnumerator Timed(Action<FrameTimer.Speed> done)
        {
            RealTime(true);
            // The first frames still have what came before in them.
            for (int i = 0; i < 10; i++) yield return null;
            var timer = new FrameTimer();
            for (double t = 0; t < TimedFor; t += Time.unscaledDeltaTime) { yield return null; timer.Tick(); }
            done(timer.Read());
        }
    }
}
