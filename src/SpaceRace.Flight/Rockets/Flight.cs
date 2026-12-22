using System;
using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>Flies a rocket: a player, an autopilot or a replay. Called once before every step.</summary>
    public interface IPilot
    {
        void Fly(Flight flight);
    }

    /// <summary>What the instruments read at one moment.</summary>
    public readonly struct Readings
    {
        public readonly double Altitude, Density, DynamicPressure, Mach, AngleOfAttack, Mass, Thrust;
        /// <summary>Accelerations in world axes, m/s^2.</summary>
        public readonly Vec3d ThrustAcceleration, AirAcceleration, Gravity;

        public Readings(double altitude, double density, double q, double mach, double angleOfAttack,
            double mass, double thrust, Vec3d thrustAcceleration, Vec3d airAcceleration, Vec3d gravity)
        {
            Altitude = altitude; Density = density; DynamicPressure = q; Mach = mach; AngleOfAttack = angleOfAttack;
            Mass = mass; Thrust = thrust; ThrustAcceleration = thrustAcceleration;
            AirAcceleration = airAcceleration; Gravity = gravity;
        }
    }

    /// <summary>
    /// One rocket's flight. The rocket is a single rigid body. The same start and the same inputs always give
    /// exactly the same flight. Knows nothing about drawing, input or the career.
    /// </summary>
    public sealed class Flight
    {
        /// <summary>Seconds per step. Fixed, so a slow computer flies the same flight.</summary>
        public const double StepLength = 0.02;

        public const double MaxLandingDrift = 3;
        public const double MaxLandingTilt = 10 * Constants.Degree;

        public readonly Rocket Rocket;
        public readonly CelestialBody Body;
        private readonly List<FlightEvent> _events = new List<FlightEvent>();
        private FlightState _state;

        public Flight(Rocket rocket, CelestialBody body, GroundSite site, double time = 0)
        {
            Rocket = rocket;
            Body = body;
            _state = new FlightState
            {
                Time = time, Propellant = rocket.FullTanks(), Fairing = rocket.HasFairing, Spot = site
            };
            StandOnGround();
        }

        /// <summary>Carries on from a saved state.</summary>
        public Flight(Rocket rocket, CelestialBody body, FlightState state)
        {
            Rocket = rocket;
            Body = body;
            _state = state.Copy();
        }

        public FlightState State => _state;
        public IReadOnlyList<FlightEvent> Events => _events;

        public MassProperties Mass => Rocket.Mass(_state.Stage, _state.Fairing, _state.Propellant);
        public EngineSpec? Engine => Rocket.Stages[_state.Stage].Engine;
        public Vec3d Nose => _state.Attitude.Rotate(Vec3d.UnitY);
        public double Altitude => Body.Altitude(_state.Position);
        public Vec3d SurfaceVelocity => Body.SurfaceVelocity(_state.Position, _state.Velocity);
        public Orbit Orbit => Orbit.FromState(_state.Position, _state.Velocity, Body.Mu);

        /// <summary>A height on the rocket's center line, in the world.</summary>
        public Vec3d PointAt(double height) => _state.Position + Nose * (height - Mass.Center);

        /// <summary>How far the feet (or base) are above the ground.</summary>
        public double FootAltitude => Body.Altitude(PointAt(Rocket.Foot(_state.Stage)));

        // --- What a pilot can do ---

        public void Ignite()
        {
            if (_state.EngineOn || _state.Phase == FlightPhase.Crashed) return;
            if (Engine == null || _state.Propellant[_state.Stage] <= 0) return;
            _state.EngineOn = true;
            Record(FlightEventKind.Ignition, $"stage {_state.Stage + 1}");
        }

        public void CutOff()
        {
            if (!_state.EngineOn) return;
            _state.EngineOn = false;
            Record(FlightEventKind.EngineCutoff, $"stage {_state.Stage + 1}");
        }

        /// <summary>Lets go of the lowest stage. The rest carries on.</summary>
        public void Separate()
        {
            if (_state.Phase != FlightPhase.Flying || _state.Stage + 1 >= Rocket.Stages.Count) return;
            CutOff();
            double before = Mass.Center;
            _state.Propellant[_state.Stage] = 0;
            _state.Stage++;
            // The fairing's shell is fixed to its base, so it can't stay when the base goes.
            if (_state.Fairing && !StageHasShell()) _state.Fairing = false;
            MoveCenter(before);
            Record(FlightEventKind.StageSeparation, $"stage {_state.Stage}");
        }

        public void DropFairing()
        {
            if (!_state.Fairing || _state.Phase != FlightPhase.Flying) return;
            double before = Mass.Center;
            _state.Fairing = false;
            MoveCenter(before);
            Record(FlightEventKind.FairingDropped);
        }

        // --- Time ---

        public void Step(IPilot? pilot = null)
        {
            if (_state.Phase == FlightPhase.Crashed) return;
            pilot?.Fly(this);
            double airBefore = Altitude - Body.Air.Top;

            double left = StepLength;
            if (_state.EngineOn)
            {
                double burnTime = _state.Propellant[_state.Stage] / (Engine!.MassFlow * RealThrottle);
                if (burnTime <= left)
                {
                    // Burn to the last drop, then finish the step without the engine.
                    Advance(burnTime);
                    left -= burnTime;
                    _state.Propellant[_state.Stage] = 0;
                    _state.EngineOn = false;
                    Record(FlightEventKind.OutOfPropellant, $"stage {_state.Stage + 1}");
                }
            }
            Advance(left);

            if (_state.Phase != FlightPhase.Flying) return;
            double airAfter = Altitude - Body.Air.Top;
            if (airBefore < 0 && airAfter >= 0) Record(FlightEventKind.ReachedSpace);
            if (airBefore >= 0 && airAfter < 0) Record(FlightEventKind.EnteredAir);
            CheckGround();
        }

        /// <summary>
        /// Whether the craft can skip ahead: engine off, above the air, and staying above it for that long.
        /// </summary>
        public bool CanCoast(double seconds)
        {
            if (_state.Phase != FlightPhase.Flying || _state.EngineOn || Altitude < Body.Air.Top) return false;
            return Orbit.TimeToFallBelow(Body.Radius + Body.Air.Top) > seconds;
        }

        /// <summary>
        /// Skips ahead along the orbit in one go, however far. This is time warp. The craft keeps facing the same way.
        /// </summary>
        public void Coast(double seconds)
        {
            if (seconds < 0 || !CanCoast(seconds)) throw new InvalidOperationException("Can't coast now.");
            (_state.Position, _state.Velocity) = Kepler.Propagate(_state.Position, _state.Velocity, Body.Mu, seconds);
            _state.TurnRate = Vec3d.Zero;
            _state.Time += seconds;
        }

        public Readings Read()
        {
            MassProperties mass = Mass;
            Evaluate(_state.Position, _state.Velocity, _state.Attitude, _state.TurnRate, mass, Steer(mass), out Forces f);
            double altitude = Altitude;
            double density = Body.Air.Density(altitude);
            Vec3d wind = SurfaceVelocity;
            double speed = wind.Length;
            return new Readings(altitude, density, density * speed * speed / 2,
                speed / Atmosphere.SpeedOfSound(altitude), speed > 0.1 ? Vec3d.Angle(Nose, wind) : 0,
                mass.Mass, f.Thrust.Length, f.Thrust / mass.Mass, f.Air / mass.Mass, Body.Gravity(_state.Position));
        }

        // --- Inside ---

        private double RealThrottle => Math.Clamp(_state.Throttle, Engine!.MinThrottle, 1);

        private readonly struct Steering
        {
            public readonly Vec3d Swing, Thrusters;
            public Steering(Vec3d swing, Vec3d thrusters) { Swing = swing; Thrusters = thrusters; }
        }

        private struct Forces { public Vec3d Thrust, Air; }

        private readonly struct Rates
        {
            public readonly Vec3d Velocity, Acceleration, TurnAcceleration;
            public readonly Quatd Turning;
            public Rates(Vec3d velocity, Vec3d acceleration, Quatd turning, Vec3d turnAcceleration)
            {
                Velocity = velocity; Acceleration = acceleration; Turning = turning; TurnAcceleration = turnAcceleration;
            }
        }

        private double ThrustNow(Vec3d position) =>
            _state.EngineOn ? Engine!.FullThrust(Body.Air.Pressure(Body.Altitude(position))) * RealThrottle : 0;

        private Steering Steer(MassProperties mass)
        {
            Rocket.Stage stage = Rocket.Stages[_state.Stage];
            double maxSwing = stage.Engine == null ? 0
                : ThrustNow(_state.Position) * Math.Sin(stage.Engine.Gimbal * Constants.Degree);
            Vec3d air = AirPush(_state.Position, _state.Velocity, _state.Attitude, _state.TurnRate, mass).torque;
            var (swing, thrusters) = AttitudeControl.Solve(_state, mass, air,
                stage.GimbalHeight - mass.Center, maxSwing, Rocket.ThrusterTorque(_state.Stage));
            return new Steering(swing, thrusters);
        }

        private (Vec3d force, Vec3d torque) AirPush(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass)
        {
            double altitude = Body.Altitude(r);
            double density = Body.Air.Density(altitude);
            if (density <= 0) return (Vec3d.Zero, Vec3d.Zero);
            Vec3d wind = attitude.InverseRotate(Body.SurfaceVelocity(r, v));
            return Rocket.Shape(_state.Stage, _state.Fairing)
                .Push(wind, turn, density, Atmosphere.SpeedOfSound(altitude), mass.Center);
        }

        private Rates Evaluate(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass, Steering steering, out Forces forces)
        {
            double thrust = ThrustNow(r);
            Vec3d swing = steering.Swing;
            double along = Math.Sqrt(Math.Max(thrust * thrust - swing.LengthSquared, 0));
            var push = new Vec3d(swing.X, along, swing.Z);
            double arm = Rocket.Stages[_state.Stage].GimbalHeight - mass.Center;
            Vec3d torque = new Vec3d(arm * swing.Z, 0, -arm * swing.X) + steering.Thrusters;

            var (airForce, airTorque) = AirPush(r, v, attitude, turn, mass);
            torque += airTorque;

            forces.Thrust = attitude.Rotate(push);
            forces.Air = attitude.Rotate(airForce);
            Vec3d acceleration = (forces.Thrust + forces.Air) / mass.Mass + Body.Gravity(r);

            // Euler's equations for a body that's round about Y.
            double difference = mass.PitchInertia - mass.RollInertia;
            var turnAcceleration = new Vec3d(
                (torque.X - difference * turn.Y * turn.Z) / mass.PitchInertia,
                torque.Y / mass.RollInertia,
                (torque.Z + difference * turn.X * turn.Y) / mass.PitchInertia);
            Quatd spin = attitude * new Quatd(0, turn.X / 2, turn.Y / 2, turn.Z / 2);
            return new Rates(v, acceleration, spin, turnAcceleration);
        }

        private void Advance(double dt)
        {
            if (dt <= 0) return;
            if (_state.Phase == FlightPhase.Grounded)
            {
                double thrust = ThrustNow(_state.Position);
                if (thrust <= Mass.Mass * Body.Gravity(_state.Position).Length)
                {
                    BurnPropellant(dt);
                    _state.Time += dt;
                    StandOnGround();
                    return;
                }
                _state.Phase = FlightPhase.Flying;
                Record(FlightEventKind.Liftoff);
            }

            // Fourth-order Runge-Kutta. Steering is set once per step, like a real flight computer.
            Vec3d r = _state.Position, v = _state.Velocity, w = _state.TurnRate;
            Quatd q = _state.Attitude;
            MassProperties start = Mass;
            Steering steering = Steer(start);
            Rates a = Evaluate(r, v, q, w, start, steering, out _);
            BurnPropellant(dt / 2);
            MassProperties middle = Mass;
            Rates b = Evaluate(r + a.Velocity * (dt / 2), v + a.Acceleration * (dt / 2),
                Add(q, a.Turning, dt / 2), w + a.TurnAcceleration * (dt / 2), middle, steering, out _);
            Rates c = Evaluate(r + b.Velocity * (dt / 2), v + b.Acceleration * (dt / 2),
                Add(q, b.Turning, dt / 2), w + b.TurnAcceleration * (dt / 2), middle, steering, out _);
            BurnPropellant(dt / 2);
            Rates d = Evaluate(r + c.Velocity * dt, v + c.Acceleration * dt,
                Add(q, c.Turning, dt), w + c.TurnAcceleration * dt, Mass, steering, out _);

            _state.Position = r + (a.Velocity + 2 * b.Velocity + 2 * c.Velocity + d.Velocity) * (dt / 6);
            _state.Velocity = v + (a.Acceleration + 2 * b.Acceleration + 2 * c.Acceleration + d.Acceleration) * (dt / 6);
            _state.TurnRate = w + (a.TurnAcceleration + 2 * b.TurnAcceleration + 2 * c.TurnAcceleration + d.TurnAcceleration) * (dt / 6);
            _state.Attitude = Add(Add(Add(Add(q, a.Turning, dt / 6), b.Turning, dt / 3), c.Turning, dt / 3), d.Turning, dt / 6).Normalized;
            _state.Time += dt;
        }

        private static Quatd Add(Quatd q, Quatd rate, double dt) =>
            new Quatd(q.W + rate.W * dt, q.X + rate.X * dt, q.Y + rate.Y * dt, q.Z + rate.Z * dt);

        private void BurnPropellant(double dt)
        {
            if (!_state.EngineOn) return;
            double left = _state.Propellant[_state.Stage] - Engine!.MassFlow * RealThrottle * dt;
            _state.Propellant[_state.Stage] = Math.Max(left, 0);
        }

        private bool StageHasShell()
        {
            foreach (Rocket.PlacedPart p in Rocket.Parts)
                if (p.Stage >= _state.Stage && p.Spec.Shell != null) return true;
            return false;
        }

        /// <summary>Parts just left, so the center of mass is somewhere else on the rocket.</summary>
        private void MoveCenter(double before)
        {
            var shift = new Vec3d(0, Mass.Center - before, 0);
            _state.Position += _state.Attitude.Rotate(shift);
            _state.Velocity += _state.Attitude.Rotate(Vec3d.Cross(_state.TurnRate, shift));
        }

        private void StandOnGround()
        {
            Vec3d ground = Body.PointAbove(_state.Spot, 0, _state.Time);
            Vec3d up = CelestialBody.Up(ground);
            _state.Position = ground + up * (Mass.Center - Rocket.Foot(_state.Stage));
            _state.Velocity = Body.GroundVelocity(_state.Position);
            // Nose up, body X east.
            Quatd upright = Quatd.Between(Vec3d.UnitY, up);
            Vec3d east = upright.InverseRotate(CelestialBody.East(ground));
            _state.Attitude = (upright * Quatd.FromAxisAngle(Vec3d.UnitY, Math.Atan2(-east.Z, east.X))).Normalized;
            _state.TurnRate = _state.Attitude.InverseRotate(Body.Spin);
        }

        private void CheckGround()
        {
            Vec3d up = CelestialBody.Up(_state.Position);
            Vec3d foot = PointAt(Rocket.Foot(_state.Stage));
            if (Body.Altitude(foot) > 0) return;
            Vec3d speed = SurfaceVelocity;
            double down = -Vec3d.Dot(speed, up);
            if (down <= 0) return;

            double drift = speed.Without(up).Length;
            double tilt = Vec3d.Angle(Nose, up);
            LegSpec? legs = Rocket.Legs(_state.Stage);
            string how = FormattableString.Invariant(
                $"{down:F1} m/s down, {drift:F1} m/s sideways, {tilt / Constants.Degree:F1} deg tilt");
            _state.EngineOn = false;
            bool safe = legs != null && down <= legs.MaxDescentSpeed && drift <= MaxLandingDrift && tilt <= MaxLandingTilt;
            if (!safe)
            {
                _state.Phase = FlightPhase.Crashed;
                Record(FlightEventKind.Crashed, how);
                return;
            }
            Record(FlightEventKind.Landed, how);
            _state.Phase = FlightPhase.Grounded;
            _state.Spot = Body.SiteUnder(foot, _state.Time);
            StandOnGround();
        }

        private void Record(FlightEventKind kind, string detail = "") => _events.Add(new FlightEvent(_state.Time, kind, detail));
    }
}
