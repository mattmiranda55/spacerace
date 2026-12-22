using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Draws one flight. Everything that moves goes through <see cref="Frame"/>, in one order.</summary>
    public sealed class FlightView
    {
        public readonly FlightClock Clock;
        public readonly ChaseCamera Chase = new ChaseCamera();
        public readonly RocketModel Rocket;
        public readonly PadModel Pad;
        public readonly GroundModel Ground;
        public readonly Camera Lens;

        /// <summary>Turns a 64-bit position into a drawn one. The jitter test swaps in the old game's mistake.</summary>
        public Func<Vec3d, Vec3d, Vector3> Placed = ToUnity.Position;

        public FlightView(FlightClock clock, RocketModel rocket, PadModel pad, GroundModel ground, Camera lens)
        {
            Clock = clock; Rocket = rocket; Pad = pad; Ground = ground; Lens = lens;
            Rocket.Settle(clock.Flight.State);
        }

        public void Frame(double seconds)
        {
            Clock.Advance(seconds);

            Chase.Follow(Clock.Now);
            Lens.transform.SetPositionAndRotation(Vector3.zero, ToUnity.Rotation(Chase.Attitude));

            Place(Rocket.Root, Clock.Now);
            Rocket.Show(Clock.Flight.State, Clock.Now.Time, seconds);
            if (Pad.Root.gameObject.activeSelf) Place(Pad.Root, Pad.At(Clock.Now.Time));
            if (!Ground.Root.gameObject.activeSelf) return;
            Ground.Follow(Clock.Now.Base, Clock.Now.Time);
            Place(Ground.Root, Ground.At(Clock.Now.Time));
        }

        private void Place(Transform thing, Placement pose) =>
            thing.SetPositionAndRotation(Placed(pose.Base, Chase.Position), ToUnity.Rotation(pose.Attitude));
    }
}
