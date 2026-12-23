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
        public readonly IReadOnlyList<RocketModel> Rockets;
        public readonly PadModel Pad;
        public readonly GroundModel Ground;
        public readonly Camera Lens;
        private readonly bool[] _drawn;
        private readonly int[] _eventsSeen;

        /// <summary>Flame, smoke and camera shake. Null leaves them out, for measuring how steady the rest is.</summary>
        public Effects? Effects;
        /// <summary>What happened since the last frame, and to which rocket.</summary>
        public readonly List<(int rocket, FlightEvent what)> News = new List<(int, FlightEvent)>();

        /// <summary>Turns a 64-bit position into a drawn one. The jitter test swaps in the old game's mistake.</summary>
        public Func<Vec3d, Vec3d, Vector3> Placed = ToUnity.Position;

        protected FlightView(PadModel pad, GroundModel ground, Camera lens, params RocketModel[] rockets)
        {
            Pad = pad; Ground = ground; Lens = lens; Rockets = rockets;
            _drawn = new bool[rockets.Length];
            _eventsSeen = new int[rockets.Length];
        }

        /// <summary>Which rocket the camera is on.</summary>
        protected abstract int Followed { get; }
        /// <summary>Null while there's no such rocket.</summary>
        public abstract Flight.Flight? FlightOf(int rocket);
        public abstract Placement NowOf(int rocket);
        protected abstract void Advance(double seconds);

        public Flight.Flight Flight => FlightOf(Followed)!;
        public Placement Now => NowOf(Followed);
        public RocketModel Rocket => Rockets[Followed];

        public void Frame(double seconds)
        {
            Advance(seconds);
            ReadNews();

            Chase.Follow(Now);
            Effects?.Advance(this, seconds);
            Quatd look = Effects == null ? Chase.Attitude : Chase.Attitude * Effects.Shake;
            Lens.transform.SetPositionAndRotation(Vector3.zero, ToUnity.Rotation(look));

            for (int i = 0; i < Rockets.Count; i++) DrawRocket(i, seconds);
            Effects?.Draw(Chase.Position, Now.Time);
            if (Pad.Root.gameObject.activeSelf) Place(Pad.Root, Pad.At(Now.Time));
            if (!Ground.Root.gameObject.activeSelf) return;
            Ground.Follow(Now.Base, Now.Time);
            Place(Ground.Root, Ground.At(Now.Time));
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
            if (!_drawn[i]) Rockets[i].Settle(flight.State);
            _drawn[i] = true;
            Place(Rockets[i].Root, NowOf(i));
            Rockets[i].Show(flight.State, NowOf(i).Time, seconds, Effects == null ? (Exhaust?)null : Exhaust.Of(flight, NowOf(i)));
        }

        private void Place(Transform thing, Placement pose) =>
            thing.SetPositionAndRotation(Placed(pose.Base, Chase.Position), ToUnity.Rotation(pose.Attitude));
    }

    /// <summary>One rocket.</summary>
    public sealed class SoloView : FlightView
    {
        private readonly FlightClock _clock;

        public SoloView(FlightClock clock, RocketModel rocket, PadModel pad, GroundModel ground, Camera lens)
            : base(pad, ground, lens, rocket) { _clock = clock; }

        protected override int Followed => 0;
        public override Flight.Flight? FlightOf(int rocket) => _clock.Flight;
        public override Placement NowOf(int rocket) => _clock.Now;
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }

    /// <summary>Both halves of a launch, with the camera on the one the player is with.</summary>
    public sealed class MissionView : FlightView
    {
        private readonly MissionClock _clock;

        public MissionView(MissionClock clock, RocketModel upper, RocketModel booster, PadModel pad, GroundModel ground, Camera lens)
            : base(pad, ground, lens, upper, booster) { _clock = clock; }

        protected override int Followed => (int)_clock.Mission.Flown;
        public override Flight.Flight? FlightOf(int rocket) => _clock.Mission.Of((MissionHalf)rocket);
        public override Placement NowOf(int rocket) => (MissionHalf)rocket == MissionHalf.Upper ? _clock.Upper : _clock.Booster;
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }
}
