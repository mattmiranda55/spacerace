using System;
using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpaceRace.Drawing
{
    /// <summary>Draws one or more rockets with the camera on one of them. Everything that moves goes through <see cref="Frame"/>, in one order.</summary>
    public abstract class FlightView
    {
        public readonly ChaseCamera Chase = new ChaseCamera();
        public readonly IReadOnlyList<FlyingModel> Rockets;
        private readonly Scenery _scenery;
        public PadModel Pad => _scenery.Pad;
        public HeavyPadModel HeavyPad => _scenery.HeavyPad;
        /// <summary>Where the first rocket stood before it flew.</summary>
        public virtual LaunchPad StartedFrom => LaunchPad.Trench;
        /// <summary>Where the catch tower's arms are.</summary>
        protected virtual CatchTower.Pose Arms => CatchTower.Waiting;
        /// <summary>A booster stands on the raised pad again.</summary>
        protected virtual bool BackOnPad => false;
        public Camera Lens => _scenery.Lens;
        private readonly bool[] _drawn;
        private readonly Plasma?[] _plasma;
        private readonly Scorch[] _scorch;
        private readonly int[] _eventsSeen;
        private bool _padSettled, _counting;
        /// <summary>In seconds.</summary>
        private const double SinksIn = 1.5;
        private double _sunk;

        /// <summary>Flame, smoke and camera shake. Null leaves them out, for measuring how steady the rest is.</summary>
        public Effects? Effects;
        /// <summary>What happened since the last frame, and to which rocket.</summary>
        public readonly List<(int rocket, FlightEvent what)> News = new List<(int, FlightEvent)>();

        /// <summary>What crashes have done to the ground so far.</summary>
        public readonly List<Crater> Craters = new List<Crater>();

        /// <summary>Turns a 64-bit position into a drawn one. The jitter test swaps in the old game's mistake.</summary>
        public Func<Vec3d, Vec3d, Vector3> Placed = ToUnity.Position;

        protected FlightView(Scenery scenery, params FlyingModel[] rockets)
        {
            _scenery = scenery; Rockets = rockets;
            _drawn = new bool[rockets.Length];
            _plasma = new Plasma?[rockets.Length];
            _scorch = new Scorch[rockets.Length];
            for (int i = 0; i < rockets.Length; i++) _scorch[i] = new Scorch(rockets[i].Root, i);
            _eventsSeen = new int[rockets.Length];
        }

        /// <summary>Which rocket the camera is on.</summary>
        protected abstract int Followed { get; }
        /// <summary>Null while there's no such rocket.</summary>
        public abstract Flight.Flight? FlightOf(int rocket);
        public abstract Placement NowOf(int rocket);
        protected abstract void Advance(double seconds);
        /// <summary>Draws what flies and isn't a rocket.</summary>
        protected virtual void DrawOthers() { }
        /// <summary>A station is too small to see from farther than this, in meters.</summary>
        private const double StationSeenWithin = 60_000;
        /// <summary>Draws the station, if there is one near enough.</summary>
        /// <param name="inside">The camera is in it, or in a docked capsule with its hatch open.</param>
        /// <param name="between">How far the picture is from the last step but one to the last.</param>
        protected void DrawStation(Station? station, Dock? dock, Placement at, double between, bool inside = false)
        {
            bool near = station != null && (at.Base - Chase.Position).Length < StationSeenWithin;
            if (_scenery.ShowStation(near ? station : null, dock, inside, between) is Transform drawn && near) Place(drawn, at);
        }

        /// <summary>Its launch pad has hold of the first rocket.</summary>
        protected abstract bool HeldByPad { get; }

        public Flight.Flight Flight => FlightOf(Followed)!;
        public Placement Now => NowOf(Followed);
        public FlyingModel Rocket => Rockets[Followed];

        /// <summary>A crew is on board, and its arm swings away during the countdown.</summary>
        protected virtual bool Crewed => false;
        /// <summary>Whether the camera is inside a rocket.</summary>
        public bool Inside => Chase.Eyes != null;

        /// <param name="toGo">Seconds left of a countdown, or null. The flight waits for it, but water and smoke go on.</param>
        public void Frame(double seconds, double? toGo = null)
        {
            _counting = toGo != null;
            Rockets[0].ToGo = toGo;
            Advance(_counting ? 0 : seconds);
            ReadNews();
            Craters.Clear();
            for (int i = 0; i < Rockets.Count; i++) if (FlightOf(i)?.State.Crater is Crater crater) Craters.Add(crater);

            LookDown(seconds);
            Chase.Follow(Now);
            Effects?.Advance(this, seconds, toGo <= Countdown.Final);
            Quatd look = Effects == null ? Chase.Attitude : Chase.Attitude * Effects.Shake;
            Lens.transform.SetPositionAndRotation(Vector3.zero, ToUnity.Rotation(look));

            bool glows = Effects?.Burning ?? false;
            for (int i = 0; i < Rockets.Count; i++) glows |= DrawRocket(i, seconds);
            DrawOthers();
            // The glow stops at whatever is in front of it, so it has to know how far away everything is.
            Lens.GetUniversalAdditionalCameraData().requiresDepthTexture = glows;
            Effects?.Draw(Chase.Position, Now.Time);
            _scenery.Close = Inside;
            _scenery.Follow(Chase.Position);
            _scenery.Craters.Show(Craters);
            _scenery.Craters.Place(Chase.Position, Now.Time);
            if (Pad.Root.gameObject.activeSelf) DrawPad(seconds);
            GroundModel ground = _scenery.Ground;
            if (!ground.Root.gameObject.activeSelf) return;
            ground.Follow(Now.Base, Now.Time);
            Place(ground.Root, ground.At(Now.Time));
        }

        /// <summary>Lets the camera sink to the crater, so it isn't left looking at where the rocket's middle was.</summary>
        private void LookDown(double seconds)
        {
            Crater? hole = Flight.State.Crater;
            _sunk = hole == null ? 0 : _sunk + (1 - _sunk) * (1 - Math.Exp(-seconds / SinksIn));
            Chase.Lowered = hole is Crater crater ? _sunk * (Chase.Focus - Now.Attitude.InverseRotate(CelestialBody.Earth.Turned(Now.Time).Rotate(crater.At) - Now.Base).Y) : 0;
        }

        private void DrawPad(double seconds)
        {
            HeavyPadModel heavy = _scenery.HeavyPad;
            bool raised = StartedFrom == LaunchPad.Raised;
            if (!_padSettled)
            {
                Pad.Settle(HeldByPad && !raised ? Rockets[0].Height : 0, Rockets[0].Width, HeldByPad && !raised && Crewed);
                heavy.Settle(HeldByPad && raised, HeldByPad && raised && Crewed);
            }
            else if (!HeldByPad)
            {
                Pad.Release(seconds);
                heavy.Release(seconds);
                if (Crewed) SwingCrewArm(true);
            }
            else if (Crewed) SwingCrewArm(_counting);
            _padSettled = true;
            heavy.Swing(Arms);
            heavy.Hold(BackOnPad, seconds);
            Pad.Water.Show(raised ? null : Effects?.Deluge, seconds);
            heavy.Water.Show(raised ? Effects?.Deluge : null, seconds);
            Place(Pad.Root, Pad.At(Now.Time));
            Pad.Grass.Draw(Lens);
            Place(heavy.Root, heavy.At(Now.Time));

            void SwingCrewArm(bool away)
            {
                if (raised) heavy.SwingCrewArm(seconds, away);
                else Pad.SwingCrewArm(seconds, away);
            }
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

        /// <returns>Whether the air in front of it glows.</returns>
        private bool DrawRocket(int i, double seconds)
        {
            Flight.Flight? flight = FlightOf(i);
            // A blast leaves nothing of it but pieces.
            bool whole = flight != null && !(flight.State.Exploded && Effects != null);
            Rockets[i].Root.gameObject.SetActive(whole);
            if (flight == null || !whole) return false;
            if (!_drawn[i]) Rockets[i].Settle(flight);
            _drawn[i] = true;
            Place(Rockets[i].Root, NowOf(i));
            Rockets[i].Show(flight, NowOf(i), seconds, Effects != null);
            if (Effects == null) return false;
            Reentry air = Reentry.Of(flight, Rockets[i].Widest(flight));
            // The first is made right away, so the graphics chip has everything ready long before it's needed.
            _scorch[i].Show(flight, Rockets[i].Widest(flight), air.Heat, seconds);
            foreach (var (which, spot) in _scorch[i].Shed) Effects.Shed(this, i, which, spot);
            if (_plasma[i] == null && (i == 0 || air.Glow > 0)) _plasma[i] = new Plasma(Rockets[i].Root, _scenery.Paints);
            return _plasma[i]?.Show(air, ToUnity.Vector(flight.SurfaceVelocity), Rockets[i].Widest(flight), NowOf(i).Time, Inside) ?? false;
        }

        private protected void Place(Transform thing, Placement pose) =>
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

        /// <param name="trunk">Only a capsule has one.</param>
        public MissionView(MissionClock clock, RocketModel upper, RocketModel booster, RocketModel? trunk, Scenery scenery)
            : base(scenery, trunk == null ? new[] { upper, booster } : new[] { upper, booster, trunk }) { _clock = clock; }

        protected override void DrawOthers() => DrawStation(_clock.Mission.Station, _clock.Mission.Dock, _clock.Station, _clock.Part, Inside && _clock.Mission.Nose is { Hatch: > 0 });

        private const int Trunk = 2;

        protected override bool Crewed => _clock.Mission.Upper.Rocket.Crewed;

        protected override bool HeldByPad => _clock.Mission.Upper.State.Phase == FlightPhase.Grounded && !_clock.Mission.Upper.State.EngineOn;
        protected override int Followed => (int)_clock.Mission.Flown;
        public override Flight.Flight? FlightOf(int rocket) => rocket == Trunk ? _clock.Mission.Trunk : _clock.Mission.Of((MissionHalf)rocket);
        public override Placement NowOf(int rocket) => rocket == Trunk ? _clock.Trunk : (MissionHalf)rocket == MissionHalf.Upper ? _clock.Upper : _clock.Booster;
        protected override void Advance(double seconds) => _clock.Advance(seconds);
    }
}
