using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Where a rocket's speed went. Everything the engines gave has to turn up as speed gained or as a loss
    /// to gravity, air or steering, so <see cref="Unexplained"/> should be next to nothing.
    /// Watch only while the flight is stepping, not across a coast.
    /// </summary>
    public sealed class DeltaVLedger
    {
        private bool _started;
        private double _startSpeed, _speed, _time;
        private (double thrust, double gravity, double air, double steering) _last;

        public double Engines { get; private set; }
        public double GravityLoss { get; private set; }
        public double AirLoss { get; private set; }
        public double SteeringLoss { get; private set; }
        public double SpeedGained => _speed - _startSpeed;
        public double Unexplained => Engines - GravityLoss - AirLoss - SteeringLoss - SpeedGained;

        public void Watch(Flight flight)
        {
            if (flight.State.Phase != FlightPhase.Flying) return;
            Readings now = flight.Read();
            Vec3d way = flight.State.Velocity.Normalized;
            double thrust = now.ThrustAcceleration.Length;
            var rates = (thrust, gravity: -Vec3d.Dot(now.Gravity, way), air: -Vec3d.Dot(now.AirAcceleration, way),
                steering: thrust - Vec3d.Dot(now.ThrustAcceleration, way));
            _speed = flight.State.Velocity.Length;
            if (_started)
            {
                double half = (flight.State.Time - _time) / 2;
                Engines += (_last.thrust + rates.thrust) * half;
                GravityLoss += (_last.gravity + rates.gravity) * half;
                AirLoss += (_last.air + rates.air) * half;
                SteeringLoss += (_last.steering + rates.steering) * half;
            }
            else
            {
                _startSpeed = _speed;
                _started = true;
            }
            _last = rates;
            _time = flight.State.Time;
        }
    }
}
