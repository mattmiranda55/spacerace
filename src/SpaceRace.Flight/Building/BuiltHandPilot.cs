namespace SpaceRace.Flight
{
    /// <summary>
    /// Flies a rocket from the VAB by hand. The stick swings the nose, which stays where it's put, if there's anything aboard
    /// to steer it. With <see cref="Assist"/> on, the nose never goes further from the airflow than the rocket can come back from.
    /// </summary>
    public sealed class BuiltHandPilot : HandControls
    {
        public bool Assist = true;
        private int _stage;
        /// <summary>Where a ship with wings heads for with its belly to the wind.</summary>
        public HomePilot? Home;

        /// <summary>Told to stop the engine, but waiting because the rocket would tumble without it. More throttle calls it off, and without the assist it stops at once.</summary>
        public bool Stopping { get; private set; }

        public override void Fly(Flight flight)
        {
            var built = (BuiltFlight)flight;
            if (built.State.Phase == FlightPhase.Crashed) return;
            if (Home != null && built.HasWings && (built.State.BellyFirst || Assist && Home.Landing))
            {
                Stopping = false;
                LetGoOfNose();
                bool lands = Assist && (Home.Landing || Home.FlipHeight(built) != null);
                if (!lands) MoveThrottle(built);
                Home.FlyByHand(built, Stick(built), Assist, lands && Climb > 0);
                return;
            }
            bool helps = Assist && built.Guided && built.State.Phase == FlightPhase.Flying;
            // The next stage's engine was never told to stop.
            Stopping &= helps && built.State.EngineOn && Climb <= 0 && built.State.NextStage == _stage;
            _stage = built.State.NextStage;
            if (!built.Guided) built.State.NoseTarget = Vec3d.Zero;
            else if (!helps) SwingNose(built);
            else SwingNose(built, way => built.WithinReach(way, !Stopping));
            // Solid boosters burn on whatever it's told, so there's nothing to wait for.
            MoveThrottle(built, helps && built.Engine?.Solid != true ? () => Stopping = true : (System.Action?)null);
            if (Stopping && built.HoldsWithoutEngines) built.CutOff();
            Stopping &= built.State.EngineOn;
        }
    }
}
