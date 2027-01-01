using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a capsule by hand once it's free of its rocket. In space the stick swings its nose and the throttle works its engines. On its
    /// heat shield the stick points its lift instead, and with the assist it heads home whenever the stick is let go and opens its parachutes in time.
    /// Next to a station it stays pointed at the port, and the same keys move it: ahead along its nose, sideways, up and down.
    /// </summary>
    public sealed class CapsuleHandPilot : HandControls
    {
        private readonly CapsulePilot _home;
        private readonly Dock? _dock;
        private readonly Nudging _nudging = new Nudging();

        public CapsuleHandPilot(CapsulePilot home, Dock? dock = null) { _home = home; _dock = dock; }

        public bool Assist = true;
        /// <summary>The way that's up for whoever steers, along the rocket's own axes. It's across the nose.</summary>
        public Vec3d Upward = CapsuleVisitor.SeatUp;
        /// <summary>The keys move it.</summary>
        public static bool Moves(Flight flight, Dock? dock) => Nudging.Within(dock) && !flight.State.BellyFirst && !flight.UnderParachutes && flight.Jets != null;

        public override void Fly(Flight flight)
        {
            FlightState s = flight.State;
            if (s.Phase != FlightPhase.Flying) return;
            s.SideCounts = false;
            if ((s.BellyFirst || flight.UnderParachutes) && flight.HasShield)
            {
                LetGoOfNose();
                flight.CutOff();
                _home.FlyByHand(flight, Stick(flight), Assist);
                return;
            }
            if (Moves(flight, _dock))
            {
                LetGoOfNose();
                flight.CutOff();
                _nudging.Move(flight, _dock!, new Vec3d(Right, Climb, Forward), Upward, Assist);
                return;
            }
            s.SideTarget = Vec3d.Zero;
            SwingNose(flight);
            if (flight.Engine != null) MoveThrottle(flight);
        }
    }
}
