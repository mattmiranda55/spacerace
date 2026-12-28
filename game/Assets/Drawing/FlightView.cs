using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Draws one or more rockets with the camera on one of them. Everything that moves goes through <see cref="Frame"/>, in one order.</summary>
    public abstract class FlightView
    {
        public readonly ChaseCamera Chase = new ChaseCamera();
        public readonly IReadOnlyList<FlyingModel> Rockets;
        private readonly Scenery _scenery;
        public PadModel Pad => _scenery.Pad;
        /// <summary>Where the first rocket stood before it flew.</summary>
        public virtual LaunchPad StartedFrom => LaunchPad.Trench;
        /// <summary>Where the catch tower's arms are.</summary>
        protected virtual CatchTower.Pose Arms => CatchTower.Waiting;
        /// <summary>A booster stands on the raised pad again.</summary>
        protected virtual bool BackOnPad => false;
        public Camera Lens => _scenery.Lens;
        private readonly bool[] _drawn;
        private readonly int[] _eventsSeen;
        private bool _padSettled, _counting;

        /// <summary>Flame, smoke and camera shake. Null leaves them out, for measuring how steady the rest is.</summary>
        public Effects? Effects;
        /// <summary>What happened since the last frame, and to which rocket.</summary>
        public readonly List<(int rocket, FlightEvent what)> News = new List<(int, FlightEvent)>();

        /// <summary>Turns a 64-bit position into a drawn one. The jitter test swaps in the old game's mistake.</summary>
        public Func<Vec3d, Vec3d, Vector3> Placed = ToUnity.Position;

        protected FlightView(Scenery scenery, params FlyingModel[] rockets)
        {
            _scenery = scenery; Rockets = rockets;
            _drawn = new bool[rockets.Length];
            _eventsSeen = new int[rockets.Length];
        }

        /// <summary>Which rocket the camera is on.</summary>
        protected abstract int Followed { get; }
        /// <summary>Null while there's no such rocket.</summary>
        public abstract Flight.Flight? FlightOf(int rocket);
        public abstract Placement NowOf(int rocket);
        protected abstract void Advance(double seconds);
        /// <summary>Its launch pad has hold of the first rocket.</summary>
        protected abstract bool HeldByPad { get; }

        public Flight.Flight Flight => FlightOf(Followed)!;
        public Placement Now => NowOf(Followed);
        public FlyingModel Rocket => Rockets[Followed];

        /// <summary>A crew is on board, and its arm swings away during the countdown.</summary>
        protected virtual bool Crewed => false;
        /// <summary>Whether the camera is inside a rocket.</summary>
        public bool Inside => Chase.Eyes != null;

        /// <param name="counting">The flight waits for a countdown, but water and smoke go on.</param>
        /// <param name="water">Whether the pad's water is on during it.</param>
        public void Frame(double seconds, bool counting = false, bool water = true)
        {
            _counting = counting;
            Advance(counting ? 0 : seconds);
            ReadNews();

            Chase.Follow(Now);
            Effects?.Advance(this, seconds, counting && water);
            Quatd look = Effects == null ? Chase.Attitude : Chase.Attitude * Effects.Shake;
            Lens.transform.SetPositionAndRotation(Vector3.zero, ToUnity.Rotation(look));

            for (int i = 0; i < Rockets.Count; i++) DrawRocket(i, seconds);
            Effects?.Draw(Chase.Position, Now.Time);
            _scenery.Close = Inside;
            _scenery.Follow(Chase.Position);
            if (Pad.Root.gameObject.activeSelf) DrawPad(seconds);
            GroundModel ground = _scenery.Ground;
            if (!ground.Root.gameObject.activeSelf) return;
            ground.Follow(Now.Base, Now.Time);
            Place(ground.Root, ground.At(Now.Time));
        }

        private void DrawPad(double seconds)
        {
            HeavyPadModel heavy = _scenery.HeavyPad;
            bool raised = StartedFrom == LaunchPad.Raised;
            if (!_padSettled)
            {
                Pad.Settle(HeldByPad && !raised ? Rockets[0].Height : 0, Rockets[0].Width, HeldByPad && Crewed);
                heavy.Settle(HeldByPad && raised);
            }
            else if (!HeldByPad)
            {
                Pad.Release(seconds);
                heavy.Release(seconds);
                if (Crewed) Pad.SwingCrewArm(seconds, true);
            }
            else if (Crewed) Pad.SwingCrewArm(seconds, _counting);
            _padSettled = true;
            heavy.Swing(Arms);
            if (BackOnPad) heavy.Hold(seconds);
            Pad.Water.Show(raised ? null : Effects?.Deluge, seconds);
            heavy.Water.Show(raised ? Effects?.Deluge : null, seconds);
            Place(Pad.Root, Pad.At(Now.Time));
            Pad.Grass.Draw(Lens);
            Place(heavy.Root, heavy.At(Now.Time));
        }

        private void ReadNews()
        {
            News.Clear();
            for (int i = 0; i < Rockets.Count; i++)
            {
                if (!(FlightOf(i) is Flight.Flight flight)) continue;
                for (; _eventsSeen[i] < flight.Events.Count; _eventsSeen[i]++) News.Add((i, flight.Events[_eventsSeen[i]]));
            }
        }

        private void DrawRocket(int i, double seconds)
        {
            Flight.Flight? flight = FlightOf(i);
            Rockets[i].Root.gameObject.SetActive(flight != null);
            if (flight == null) return;
            if (!_drawn[i]) Rockets[i].Settle(flight);
            _drawn[i] = true;
            Place(Rockets[i].Root, NowOf(i));
            Rockets[i].Show(flight, NowOf(i), seconds, Effects != null);
        }

        private void Place(Transform thing, Placement pose) =>
            thing.SetPositionAndRotation(Placed(pose.Base, Chase.Position), ToUnity.Rotation(pose.Attitude));
    }

    /// <summary>One rocket.</summary>
    public sealed class SoloView : FlightView
    {
        private readonly FlightClock _clock;
        private readonly bool _held;

        public SoloView(FlightClock clock, RocketModel rocket, Scenery scenery, bool held = false)
            : base(scenery, rocket) { _clock = clock; _held = held; }

        protected override bool HeldByPad => _held;
        protected override int Followed => 0;
        public override Flight.Flight? FlightOf(int rocket) => _clock.Flight;
        public override Placement NowOf(int rocket) => _clock.Now;
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }

    /// <summary>Both halves of a launch, with the camera on the one the player is with.</summary>
    public sealed class MissionView : FlightView
    {
        private readonly MissionClock _clock;

        public MissionView(MissionClock clock, RocketModel upper, RocketModel booster, Scenery scenery)
            : base(scenery, upper, booster) { _clock = clock; }

        protected override bool Crewed => _clock.Mission.Upper.Rocket.Crewed;

        protected override bool HeldByPad => _clock.Mission.Upper.State.Phase == FlightPhase.Grounded && !_clock.Mission.Upper.State.EngineOn;
        protected override int Followed => (int)_clock.Mission.Flown;
        public override Flight.Flight? FlightOf(int rocket) => _clock.Mission.Of((MissionHalf)rocket);
        public override Placement NowOf(int rocket) => (MissionHalf)rocket == MissionHalf.Upper ? _clock.Upper : _clock.Booster;
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }
}
