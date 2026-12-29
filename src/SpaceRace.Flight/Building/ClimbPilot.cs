using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Takes any rocket from the VAB to orbit and sets its stages off on the way. A stage goes once it's empty. One that can land
    /// goes while it still has enough to come home on. The payload stays with the player.
    /// </summary>
    public sealed class ClimbPilot : IPilot
    {
        private readonly OrbitPilot _up;
        private readonly double _reserve;
        /// <summary>The stage that <see cref="_comeHome"/> is for.</summary>
        private int _lookedAt = -1;
        private List<HashSet<int>> _comeHome = new List<HashSet<int>>();
        private bool _lettingGo;

        /// <param name="altitude">Height of the orbit in meters.</param>
        /// <param name="reserve">Share of its propellant that a stage keeps for landing.</param>
        public ClimbPilot(double altitude, double reserve)
        {
            _up = OrbitPilot.ForBuilt(altitude);
            _reserve = reserve;
        }

        /// <summary>It's in orbit, or there's nothing left to get there with.</summary>
        public bool Done => _up.Now == OrbitPilot.Step.Done;

        public void Fly(Flight flight)
        {
            var rocket = (BuiltFlight)flight;
            FlightState s = rocket.State;
            // The countdown lights the first stage.
            if (Done || s.Phase == FlightPhase.Crashed || s.NextStage == 0) return;
            // The next engine may be another stage away.
            int before = s.NextStage;
            if (!rocket.Parting && !rocket.HotStaging) Stage(rocket);
            if (rocket.Parting || _lettingGo || s.NextStage != before) s.NoseTarget = rocket.SurfaceVelocity;
            else _up.Fly(rocket);
            // A new stage lights by itself, also when it's going high enough already.
            if (_up.Now == OrbitPilot.Step.Coast && s.EngineOn && !rocket.HotStaging && rocket.HoldsWithoutEngines) rocket.CutOff();
            if (s.NoseTarget.LengthSquared > 0) s.NoseTarget = rocket.WithinReach(s.NoseTarget);
        }

        /// <summary>Sets the next stage off if it's time.</summary>
        private void Stage(BuiltFlight rocket)
        {
            FlightState s = rocket.State;
            if (s.NextStage != _lookedAt)
            {
                _lettingGo = false;
                _lookedAt = s.NextStage;
                _comeHome = s.NextStage < rocket.Built.StageCount ? rocket.NextLetsGo().gone.Where(rocket.CouldComeHome).ToList() : new List<HashSet<int>>();
            }
            if (s.NextStage >= rocket.Built.StageCount) return;
            var (kept, gone) = rocket.NextLetsGo();
            // What's left has no engine, so it's the payload.
            if (!rocket.CanPush(kept)) return;
            if (!rocket.CanPush())
            {
                rocket.NextStage();
                return;
            }
            if (gone.Count == 0)
            {
                // Only a fairing opens before it has to.
                if (rocket.NextOnlyOpens && rocket.Altitude > rocket.Body.Air.Top) rocket.NextStage();
                return;
            }
            if (!gone.Any(rocket.CanPush))
            {
                rocket.NextStage();
                return;
            }
            if (_comeHome.Count == 0 || !_lettingGo && _up.Now == OrbitPilot.Step.Climb && _comeHome.Min(rocket.ShareLeft) > _reserve) return;
            _lettingGo = true;
            // A ring has the next engine burning before it lets go, so nothing ever flies without one.
            if (rocket.NextIsHot)
            {
                rocket.NextStage();
                return;
            }
            if (s.EngineOn && rocket.HoldsWithoutEngines) rocket.CutOff();
            if (!s.EngineOn && (rocket.Read().DynamicPressure < Ascent.ThinAir || rocket.Altitude > Ascent.Apoapsis(rocket) - 1_000)) rocket.NextStage();
        }
    }
}
