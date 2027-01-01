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
    public partial class Flight
    {
        /// <summary>Seconds per step. Fixed, so a slow computer flies the same flight.</summary>
        public const double StepLength = 0.02;

        /// <summary>A stage is pushed off the one below at this many meters a second, and its engine lights this many seconds later. In air thick enough to turn it over, it lights at once.</summary>
        public const double StagingSpeed = 2, LightsAfter = 3;

        public const double MaxLandingDrift = 3;
        public const double MaxLandingTilt = 10 * Constants.Degree;

        private readonly Rocket? _rocket;
        public readonly CelestialBody Body;
        private readonly List<FlightEvent> _events = new List<FlightEvent>();
        private protected readonly FlightState _state;

        public Flight(Rocket rocket, CelestialBody body, GroundSite site, double time = 0)
        {
            _rocket = rocket;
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
            _rocket = rocket;
            Body = body;
            _state = state.Copy();
        }

        private protected Flight(CelestialBody body, FlightState state)
        {
            Body = body;
            _state = state;
        }

        /// <summary>The stock design it's flying. A rocket from the VAB doesn't have one.</summary>
        public Rocket Rocket => _rocket ?? throw new InvalidOperationException("This rocket was built in the VAB.");

        public FlightState State => _state;
        public IReadOnlyList<FlightEvent> Events => _events;
        /// <summary>The last stage it let go of, as a craft of its own.</summary>
        public Flight? Dropped { get; private set; }

        public virtual MassProperties Mass => Rocket.Mass(_state.Stage, _state.Fairing, _state.Propellant);
        /// <summary>The engine the throttle works on.</summary>
        public virtual EngineSpec? Engine => Rocket.Stages[_state.Stage].Engine;
        public Vec3d Nose => _state.Attitude.Rotate(Vec3d.UnitY);
        public double Altitude => Body.Altitude(_state.Position);
        public Vec3d SurfaceVelocity => Body.SurfaceVelocity(_state.Position, _state.Velocity);
        public Orbit Orbit => Orbit.FromState(_state.Position, _state.Velocity, Body.Mu);

        /// <summary>A height on the rocket's center line, in the world.</summary>
        public Vec3d PointAt(double height) => _state.Position + _state.Attitude.Rotate(new Vec3d(0, height, 0) - Mass.Balance);

        /// <summary>How far the feet (or base) are above the ground.</summary>
        public double FootAltitude
        {
            get
            {
                Vec3d foot = LowestPoint;
                return Body.Altitude(foot) - LaunchPad.GroundUnder(Body, foot, _state.Time);
            }
        }

        /// <summary>How far it still has to go down: to the ground, or to the arms that are going to catch it.</summary>
        public virtual double HeightLeft => FootAltitude;

        /// <summary>The first point to touch the ground, in the world.</summary>
        private protected virtual Vec3d LowestPoint => PointAt(StandsAt);
        /// <summary>The height on the rocket that's level with the ground when it stands.</summary>
        public virtual double StandsAt => Rocket.Foot(_state.Stage, LegsDown);
        /// <summary>Null without enough of them to stand on.</summary>
        public virtual LegSpec? Legs => Rocket.Legs(_state.Stage);

        /// <summary>Something is still on its way out through the nose.</summary>
        public bool JawsOpen => _state.Time >= _state.JawsOpenedAt && _state.Time < _state.JawsOpenedAt + JawsSpec.ShutAfter;

        public bool LegsDown => _state.Time >= _state.LegsDownAt || Legs?.UnfoldTime == 0;

        /// <summary>The bottom of the engines, on the rocket.</summary>
        public virtual Vec3d Nozzle
        {
            get
            {
                double bottom = Rocket.Stages[_state.Stage].Bottom;
                foreach (Rocket.PlacedPart part in Rocket.Parts)
                    if (part.Stage == _state.Stage && part.Spec.Engine != null) bottom = part.Bottom;
                return new Vec3d(0, bottom, 0);
            }
        }

        /// <summary>Whether anything is burning. Solid boosters go on when the engines are off.</summary>
        public virtual bool Burning => _state.EngineOn;
        /// <summary>How many engines are burning.</summary>
        public virtual int EnginesLit => !_state.EngineOn ? 0 : _state.LandingEngines ? Engine!.LandingEngines : Engine!.Engines;
        /// <summary>Every engine there is to see from below, for a picture of them.</summary>
        public virtual IReadOnlyList<Bell> Bells => Rocket.Bells(_state.Stage, _state.EngineOn, _state.LandingEngines);
        /// <summary>What it steered with in the last step.</summary>
        private protected Steering Steered { get; private set; }
        /// <summary>How hard the thrusters turn it, in newton meters about its own axes.</summary>
        public Vec3d Thrusters => _state.Phase == FlightPhase.Flying ? Steered.Thrusters : Vec3d.Zero;

        /// <summary>The small engines it moves sideways with. Only a craft that's free of its rocket can use them.</summary>
        public virtual JetSpec? Jets => _state.Stage >= Rocket.PayloadStage ? Rocket.Jets : null;
        /// <summary>Kilograms left for them.</summary>
        public virtual double JetPropellant => _state.Propellant[^1];
        /// <summary>How much of it there is when nothing has been used.</summary>
        public virtual double JetTank => Rocket.Stages[^1].Propellant;
        /// <summary>What they use now, in kg/s. Each way has jets of its own.</summary>
        private protected double JetFlow
        {
            get
            {
                Vec3d push = JetPush;
                return push.LengthSquared > 0 ? (Math.Abs(push.X) + Math.Abs(push.Y) + Math.Abs(push.Z)) / (Jets!.Isp * Constants.StandardGravity) : 0;
            }
        }
        /// <summary>What those push with now, in newtons along its own axes.</summary>
        public Vec3d JetPush => _state.Phase == FlightPhase.Flying && _state.JetsAsked.LengthSquared > 0 && Jets is JetSpec jets && JetPropellant > 0 ? _state.JetsAsked * jets.Push : Vec3d.Zero;

        /// <summary>Which way an engine's bell is swung, in the rocket's axes: the sideways share of its push, so the sine of the angle. Zero when it isn't burning.</summary>
        /// <param name="part">Its number in the rocket's parts. It only matters for a rocket from the VAB.</param>
        public virtual Vec3d SwingOf(int part)
        {
            double thrust = ThrustNow(_state.Position);
            return thrust > 0 ? Steered.Swing.ClampedTo(thrust * Math.Sin(Engine!.Gimbal * Constants.Degree)) / thrust : Vec3d.Zero;
        }

        /// <summary>The same for all the engines together, going by the bells that can be seen to swing.</summary>
        public virtual Vec3d Swing => Engine?.Joint > 0 ? SwingOf(0) : Vec3d.Zero;

        /// <summary>What they push with, going by what the engines are rated at.</summary>
        public virtual double RatedPush => _state.EngineOn ? Engine!.Thrust * Lit(Engine) * RealThrottle(Engine) : 0;

        /// <summary>Thrust here with everything that would be lit at full throttle.</summary>
        public virtual double FullThrust => Engine == null ? 0 : Engine.FullThrust(Body.Air.Pressure(Altitude)) * Lit(Engine);

        /// <summary>Everything that could be lit, at full throttle in some air pressure. For a landing, only the engines meant for it.</summary>
        internal virtual double ThrustIn(double pressure, bool landing = false) =>
            Engine == null ? 0 : landing ? Engine.FullThrust(pressure) * Engine.LandingEngines / Engine.Engines : Engine.FullThrust(pressure);

        /// <summary>The height on the rocket that its engines swing from.</summary>
        internal virtual double EnginePivot => Rocket.Stages[_state.Stage].GimbalHeight;

        /// <summary>What the air does to it here at some speed, in its own axes.</summary>
        internal virtual Vec3d AirForce(Vec3d wind) =>
            Shape.Push(wind, Vec3d.Zero, Body.Air.Density(Altitude), Atmosphere.SpeedOfSound(Altitude), Mass.Center, _state.GridFinsOut).force;

        /// <summary>Drag when falling engines first, as coefficient times area.</summary>
        internal virtual double FallingDragArea(bool gridFins) => Shape.FallingDragArea(gridFins);

        /// <summary>How the air sees it now.</summary>
        public AeroShape Shape => Rocket.Shape(_state.Stage, _state.Fairing);
        /// <summary>Falling on a heat shield is a way down for it.</summary>
        public virtual bool HasShield => Shape.Shield != null;

        /// <summary>Null when it has none that can open now.</summary>
        public virtual ChuteSpec? Parachutes => Rocket.Parachutes(_state.Stage);
        public bool UnderParachutes => !double.IsInfinity(_state.DroguesOutAt);
        /// <summary>Whether its next parachutes can take the wind there is now. Without air to fill them they stay in too.</summary>
        public bool CanOpenParachutes
        {
            get
            {
                if (_state.Phase != FlightPhase.Flying || !(Parachutes is ChuteSpec chutes) || !double.IsInfinity(_state.MainsOutAt)) return false;
                double speed = SurfaceVelocity.Length;
                if (!UnderParachutes) return speed < chutes.Drogues.MostSpeed && Body.Air.Density(Altitude) * speed * speed / 2 > LeastPressure;
                return _state.Time > _state.DroguesOutAt + chutes.Drogues.Stretch + chutes.Drogues.Fill && speed < chutes.Mains.MostSpeed;
            }
        }
        private const double LeastPressure = 100;

        // --- What a pilot can do ---

        /// <summary>Lets the small parachutes out, or the big ones after them.</summary>
        public bool OpenParachutes()
        {
            if (!CanOpenParachutes) return false;
            if (UnderParachutes)
            {
                _state.MainsOutAt = _state.Time;
                Record(FlightEventKind.MainsOut);
                return true;
            }
            CutOff();
            _state.DroguesOutAt = _state.Time;
            Record(FlightEventKind.DroguesOut);
            return true;
        }

        public virtual void Ignite()
        {
            if (_state.EngineOn || _state.Phase == FlightPhase.Crashed || Parting) return;
            if (Engine == null || _state.Propellant[_state.Stage] <= 0) return;
            _state.EngineOn = true;
            Record(FlightEventKind.Ignition, $"stage {_state.Stage + 1}");
        }

        public void CutOff()
        {
            if (!_state.EngineOn) return;
            _state.EngineOn = false;
            Record(FlightEventKind.EngineCutoff, StageName);
        }

        /// <summary>The stages are on their way apart, so nothing may light. The upper one's engine lights by itself when that's over.</summary>
        public virtual bool Parting => !double.IsInfinity(_state.LetsGoAt) || !double.IsInfinity(_state.LightsAt);

        /// <summary>
        /// Lets go of the lowest stage and gives it back as a flight of its own. The rest carries on. A nose that opens like
        /// jaws does that first, so then this gives back nothing, and the stage is in <see cref="Dropped"/> once it's gone.
        /// </summary>
        public Flight? Separate()
        {
            if (_state.Phase != FlightPhase.Flying || _state.Stage + 1 >= Rocket.Stages.Count || Parting) return null;
            CutOff();
            if (Rocket.Jaws(_state.Stage) == null) return LetGo();
            _state.JawsOpenedAt = _state.Time;
            _state.LetsGoAt = _state.Time + JawsSpec.Opens;
            return null;
        }

        private Flight LetGo()
        {
            _state.LetsGoAt = double.PositiveInfinity;
            JawsSpec? jaws = Rocket.Jaws(_state.Stage);
            // Before the push, which adds just enough speed to matter right at the limit.
            bool thick = Read().DynamicPressure > Ascent.ThinAir;
            Flight dropped = LowestStage();
            Vec3d before = Mass.Balance;
            _state.Propellant[_state.Stage] = 0;
            _state.Stage++;
            // The fairing's shell is fixed to its base, so it can't stay when the base goes.
            if (_state.Fairing && !StageHasShell()) _state.Fairing = false;
            MoveCenter(before);
            Record(FlightEventKind.StageSeparation, $"stage {_state.Stage}");
            // A satellite only drifts off.
            if (Engine != null)
            {
                double push = (jaws == null ? StagingSpeed : JawsSpec.ThrowSpeed) * Mass.Mass * dropped.Mass.Mass / (Mass.Mass + dropped.Mass.Mass);
                foreach (var (flight, way) in new[] { (this, Vec3d.UnitY), (dropped, -Vec3d.UnitY) })
                {
                    if (jaws == null) flight.Knock(flight.Mass.Balance, way * push);
                    else flight.Throw(flight.Mass.Balance, way * push);
                }
                // A capsule only wants to be rid of its trunk.
                if (_state.Propellant[_state.Stage] > 0 && dropped.Engine != null) _state.LightsAt = _state.Time + (jaws?.ClearAfter ?? (thick ? 0 : LightsAfter));
            }
            Dropped = dropped;
            return dropped;
        }

        private Flight LowestStage()
        {
            Rocket alone = Rocket.Alone(_state.Stage);
            FlightState its = _state.Copy();
            its.Stage = 0;
            its.Propellant = new[] { _state.Propellant[_state.Stage] };
            its.Fairing = alone.HasFairing && _state.Fairing;
            its.NoseTarget = Vec3d.Zero;
            its.LightsAt = double.PositiveInfinity;
            var arm = new Vec3d(0, Rocket.Stages[_state.Stage].Bottom + alone.Mass(0, its.Fairing, its.Propellant).Center - Mass.Center, 0);
            its.Position += its.Attitude.Rotate(arm);
            its.Velocity += its.Attitude.Rotate(Vec3d.Cross(its.TurnRate, arm));
            return new Flight(alone, Body, its);
        }

        public void DropFairing()
        {
            if (!_state.Fairing || _state.Phase != FlightPhase.Flying) return;
            Vec3d before = Mass.Balance;
            _state.Fairing = false;
            MoveCenter(before);
            Record(FlightEventKind.FairingDropped);
        }

        public void PutGridFinsOut()
        {
            if (_state.GridFinsOut || _finsKeptIn || _state.Phase != FlightPhase.Flying && _state.Phase != FlightPhase.Grounded) return;
            _state.GridFinsOut = true;
            Record(FlightEventKind.GridFinsOut);
        }

        private bool _finsKeptIn;

        /// <summary>Folds them, and keeps them folded, while there's something they would hit.</summary>
        internal void KeepFinsIn(bool keep)
        {
            _finsKeptIn = keep;
            if (keep) FoldGridFins();
        }

        public void FoldGridFins() => _state.GridFinsOut = false;

        public void UnfoldLegs()
        {
            LegSpec? legs = Legs;
            if (legs == null || legs.UnfoldTime == 0 || !double.IsInfinity(_state.LegsDownAt) || _state.Phase == FlightPhase.Crashed) return;
            _state.LegsDownAt = _state.Time + legs.UnfoldTime;
            Record(FlightEventKind.LegsUnfolding);
        }

        // --- Time ---

        public void Step(IPilot? pilot = null)
        {
            if (_state.Phase == FlightPhase.Crashed)
            {
                GoOnBreaking();
                return;
            }
            DoWhatsDue();
            _state.JetsAsked = Vec3d.Zero;
            pilot?.Fly(this);
            MoveWings();
            double airBefore = Altitude - Body.Air.Top;

            double left = StepLength;
            while (left > 0)
            {
                double burnTime = Burning ? TimeToDry() : double.PositiveInfinity;
                if (burnTime > left)
                {
                    Advance(left);
                    break;
                }
                // Burn to the last drop, then finish the step without that engine.
                Advance(burnTime);
                left -= burnTime;
                RunDry();
            }

            if (_state.Phase != FlightPhase.Flying) return;
            double airAfter = Altitude - Body.Air.Top;
            if (airBefore < 0 && airAfter >= 0) Record(FlightEventKind.ReachedSpace);
            if (airBefore >= 0 && airAfter < 0) Record(FlightEventKind.EnteredAir);
            SoakUpHeat();
            if (_state.Phase == FlightPhase.Flying && Hits is string what) BreakUp(what, StoppedTo);
            if (_state.Phase == FlightPhase.Flying) CheckGround();
        }

        /// <summary>
        /// Whether the craft can skip ahead: nothing burning or about to, above the air, and staying above it for that long.
        /// </summary>
        public bool CanCoast(double seconds)
        {
            if (_state.Phase != FlightPhase.Flying || Burning || Parting || Altitude < Body.Air.Top) return false;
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

        /// <summary>Does anything that was set to happen by now.</summary>
        private void DoWhatsDue()
        {
            // Half a step early or late, whichever is nearer, so rounding never adds a step.
            double now = _state.Time + StepLength / 2;
            if (now >= _state.LetsGoAt) LetGoNow();
            if (now >= _state.LightsAt)
            {
                _state.LightsAt = double.PositiveInfinity;
                _state.Throttle = 1;
                Ignite();
            }
            if (now < _state.ShoveUntil) Knock(_state.ShoveAt, _state.Shove);
        }

        private protected virtual void LetGoNow() => LetGo();

        /// <summary>Folds the wings a little further, for one step. Only a rocket from the VAB has any that move.</summary>
        private protected virtual void MoveWings() { }

        /// <summary>A short push at a point of the rocket, in its own axes and newton seconds.</summary>
        private protected void Knock(Vec3d at, Vec3d push)
        {
            if (_state.Phase != FlightPhase.Flying) return;
            MassProperties mass = Mass;
            _state.Velocity += _state.Attitude.Rotate(push) / mass.Mass;
            _state.TurnRate += mass.Inertia.Solve(Vec3d.Cross(at - mass.Balance, push));
        }

        /// <summary>A knock at a point in the world, in world axes.</summary>
        internal void Bump(Vec3d point, Vec3d push) =>
            Knock(_state.Attitude.InverseRotate(point - _state.Position) + Mass.Balance, _state.Attitude.InverseRotate(push));

        /// <summary>The same for a twist, in newton meter seconds.</summary>
        internal void Twist(Vec3d push) => _state.TurnRate += Mass.Inertia.Solve(_state.Attitude.InverseRotate(push));

        /// <summary>The same as a knock, spread over the time jaws take to throw a stage out.</summary>
        private protected void Throw(Vec3d at, Vec3d push)
        {
            _state.Shove = push * (StepLength / JawsSpec.ThrowTime);
            _state.ShoveAt = at;
            _state.ShoveUntil = _state.Time + JawsSpec.ThrowTime;
        }

        private string StageName => $"stage {CurrentStage}";
        /// <summary>The first one is 1.</summary>
        private protected virtual int CurrentStage => _state.Stage + 1;

        /// <summary>The share of an engine part's own engines in use.</summary>
        private protected double Lit(EngineSpec engine) => _state.LandingEngines ? (double)engine.LandingEngines / engine.Engines : 1;

        private protected double RealThrottle(EngineSpec engine) => Math.Clamp(_state.Throttle, engine.MinThrottle, 1);

        private protected readonly struct Steering
        {
            /// <summary>Sideways pushes from the engines and the fins.</summary>
            public readonly Vec3d Swing, Fins;
            /// <summary>Turning force from the thrusters.</summary>
            public readonly Vec3d Thrusters;
            /// <summary>Turning force about the long axis from engines swinging opposite ways.</summary>
            public readonly double EngineRoll;

            public Steering((Vec3d swing, Vec3d fins, Vec3d thrusters, double engineRoll) s) { Swing = s.swing; Fins = s.fins; Thrusters = s.thrusters; EngineRoll = s.engineRoll; }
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
            _state.EngineOn ? Engine!.FullThrust(Body.Air.Pressure(Body.Altitude(position))) * Lit(Engine) * RealThrottle(Engine) : 0;

        /// <summary>What the engines push with, all together.</summary>
        private protected virtual double TotalThrust => ThrustNow(_state.Position);

        private protected virtual double TimeToDry() => _state.Propellant[_state.Stage] / (Engine!.MassFlow * Lit(Engine) * RealThrottle(Engine));

        private protected virtual void RunDry()
        {
            _state.Propellant[_state.Stage] = 0;
            _state.EngineOn = false;
            Record(FlightEventKind.OutOfPropellant, StageName);
        }

        private protected virtual Steering Steer(MassProperties mass)
        {
            Rocket.Stage stage = Rocket.Stages[_state.Stage];
            double maxSwing = stage.Engine == null ? 0
                : ThrustNow(_state.Position) * Math.Sin(stage.Engine.Gimbal * Constants.Degree);
            Vec3d air = AirPush(_state.Position, _state.Velocity, _state.Attitude, _state.TurnRate, mass).torque;
            return new Steering(AttitudeControl.Solve(_state, mass, air, stage.GimbalHeight - mass.Center, maxSwing,
                Shape.GridFinHeight - mass.Center, MaxFinPush(), Rocket.ThrusterTorque(_state.Stage, mass.Center)));
        }

        /// <summary>Fins only bite on air that comes along the rocket.</summary>
        private double MaxFinPush()
        {
            if (!_state.GridFinsOut) return 0;
            Vec3d wind = SurfaceVelocity;
            double along = Vec3d.Dot(Nose, wind);
            return Shape.GridFinPush(Body.Air.Density(Altitude) * Math.Abs(along) * wind.Length / 2);
        }

        private (Vec3d force, Vec3d torque) AirPush(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass)
        {
            double altitude = Body.Altitude(r);
            double density = Body.Air.Density(altitude);
            if (density <= 0) return (Vec3d.Zero, Vec3d.Zero);
            Vec3d wind = attitude.InverseRotate(Body.SurfaceVelocity(r, v));
            var (force, torque) = Shape.Push(wind, turn, density, Atmosphere.SpeedOfSound(altitude), mass.Center, _state.GridFinsOut);
            if (!UnderParachutes || !(Parachutes is ChuteSpec chutes)) return (force, torque);
            Vec3d knot = new Vec3d(0, Rocket.Stages[_state.Stage].Bottom + chutes.Knot, 0) + chutes.Opens * chutes.KnotOut - mass.Balance;
            if (Shape.Shield is ShieldSpec shield) knot -= shield.Lifts * shield.OffCenter;
            // They follow the knot, so when the capsule swings, they hold it back.
            Vec3d there = wind + Vec3d.Cross(turn, knot);
            Vec3d pull = there * (-there.Length * density / 2 * chutes.DragArea(_state.Time - _state.DroguesOutAt, _state.Time - _state.MainsOutAt));
            // Straps that twist up stop it from turning round.
            return (force + pull, torque + Vec3d.Cross(knot, pull) - Vec3d.UnitY * (turn.Y * mass.Inertia.YY / TwistsFor));
        }

        /// <summary>Seconds in which its straps stop it from spinning.</summary>
        private const double TwistsFor = 2;

        /// <summary>Forces from the engines and the air, and what they turn the rocket with, in body axes.</summary>
        private protected virtual (Vec3d engines, Vec3d air, Vec3d torque) Push(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass, Steering steering)
        {
            double thrust = ThrustNow(r);
            Vec3d swing = steering.Swing;
            double along = Math.Sqrt(Math.Max(thrust * thrust - swing.LengthSquared, 0));
            double arm = Rocket.Stages[_state.Stage].GimbalHeight - mass.Center;
            Vec3d torque = new Vec3d(arm * swing.Z, 0, -arm * swing.X) + steering.Thrusters;

            var (airForce, airTorque) = AirPush(r, v, attitude, turn, mass);
            double finArm = Shape.GridFinHeight - mass.Center;
            return (new Vec3d(swing.X, along, swing.Z) + JetPush, airForce + steering.Fins,
                torque + airTorque + new Vec3d(finArm * steering.Fins.Z, 0, -finArm * steering.Fins.X));
        }

        private Rates Evaluate(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass, Steering steering, out Forces forces)
        {
            var (engines, air, torque) = Push(r, v, attitude, turn, mass, steering);
            forces.Thrust = attitude.Rotate(engines);
            forces.Air = attitude.Rotate(air);
            Vec3d acceleration = (forces.Thrust + forces.Air) / mass.Mass + Body.Gravity(r);
            // Euler's equations.
            Vec3d turnAcceleration = mass.Inertia.Solve(torque - Vec3d.Cross(turn, mass.Inertia.Times(turn)));
            Quatd spin = attitude * new Quatd(0, turn.X / 2, turn.Y / 2, turn.Z / 2);
            return new Rates(v, acceleration, spin, turnAcceleration);
        }

        private void Advance(double dt)
        {
            if (dt <= 0) return;
            if (_state.Phase == FlightPhase.Grounded)
            {
                if (TotalThrust <= Mass.Mass * Body.Gravity(_state.Position).Length)
                {
                    Steered = default;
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
            Steering steering = Steered = Steer(start);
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

        private protected virtual void BurnPropellant(double dt)
        {
            _state.Propellant[^1] = Math.Max(_state.Propellant[^1] - JetFlow * dt, 0);
            if (!_state.EngineOn) return;
            double left = _state.Propellant[_state.Stage] - Engine!.MassFlow * Lit(Engine) * RealThrottle(Engine) * dt;
            _state.Propellant[_state.Stage] = Math.Max(left, 0);
        }

        private bool StageHasShell()
        {
            foreach (Rocket.PlacedPart p in Rocket.Parts)
                if (p.Stage >= _state.Stage && p.Spec.Shell != null && p.Spec.Shell.Jaws == null) return true;
            return false;
        }

        /// <summary>Parts just left, so the center of mass is somewhere else on the rocket.</summary>
        private protected void MoveCenter(Vec3d before)
        {
            Vec3d shift = Mass.Balance - before;
            _state.Position += _state.Attitude.Rotate(shift);
            _state.Velocity += _state.Attitude.Rotate(Vec3d.Cross(_state.TurnRate, shift));
        }

        private protected void StandOnGround()
        {
            double floats = 0;
            Vec3d leans = _state.Lean;
            if (!double.IsInfinity(_state.AfloatSince)) (floats, leans) = Floating.At(_state.Time - _state.AfloatSince, _state.FellIn, leans, Mass.Mass, Rocket.Parts[^1].Spec.Diameter);
            if (_state.Ruin == Ruin.Topples) floats = Width / 2 * Math.Sin(leans.Length);
            Vec3d ground = Body.PointAbove(_state.Spot, floats, _state.Time);
            Quatd lean = leans.LengthSquared == 0 ? Quatd.Identity : Quatd.FromAxisAngle(leans.Normalized, leans.Length);
            _state.Attitude = (CelestialBody.Upright(ground) * lean * Quatd.FromAxisAngle(Vec3d.UnitY, _state.Heading)).Normalized;
            _state.Position = ground + _state.Attitude.Rotate(Mass.Balance - new Vec3d(0, StandsAt, 0));
            _state.Velocity = Body.GroundVelocity(_state.Position);
            _state.TurnRate = _state.Attitude.InverseRotate(Body.Spin);
        }

        /// <summary>How it last met the ground, in m/s and radians.</summary>
        public (double down, double drift, double tilt) Touch { get; private protected set; }

        private protected string HowItTouched => FormattableString.Invariant(
            $"{Touch.down:F1} m/s down, {Touch.drift:F1} m/s sideways, {Touch.tilt / Constants.Degree:F1} deg tilt");

        private void CheckGround()
        {
            Vec3d up = CelestialBody.Up(_state.Position);
            if (FootAltitude > 0) return;
            Vec3d speed = SurfaceVelocity;
            double down = -Vec3d.Dot(speed, up);
            if (down <= 0) return;

            double drift = speed.Without(up).Length;
            double tilt = Vec3d.Angle(Nose, up);
            LegSpec? legs = Legs;
            Touch = (down, drift, tilt);
            string how = (legs != null && !LegsDown ? "legs not down, " : "") + HowItTouched;
            _state.EngineOn = false;
            if (Parachutes is ChuteSpec chutes && !double.IsInfinity(_state.MainsOutAt) && down <= chutes.SafeSpeed && drift <= chutes.SafeSpeed && tilt < MostSplashTilt)
            {
                SplashDown(down, how);
                return;
            }
            bool safe = legs != null && LegsDown && down <= legs.MaxDescentSpeed && drift <= MaxLandingDrift && tilt <= MaxLandingTilt;
            if (!safe)
            {
                Crash(how);
                return;
            }
            Record(FlightEventKind.Landed, how);
            _state.Phase = FlightPhase.Grounded;
            GroundSite under = Body.SiteUnder(PointAt(StandsAt), _state.Time);
            _state.Spot = new GroundSite(under.Latitude, under.Longitude, LaunchPad.GroundUnder(Body, PointAt(StandsAt), _state.Time));
            Vec3d side = CelestialBody.Upright(_state.Position).InverseRotate(_state.Attitude.Rotate(Vec3d.UnitX));
            _state.Heading = Math.Atan2(-side.Z, side.X);
            StandOnGround();
        }

        private const double MostSplashTilt = 45 * Constants.Degree;

        /// <summary>It stays where it came down. In the sea it floats there.</summary>
        private void SplashDown(double down, string how)
        {
            Record(FlightEventKind.Landed, how);
            _state.Phase = FlightPhase.Grounded;
            GroundSite under = Body.SiteUnder(LowestPoint, _state.Time);
            _state.Spot = new GroundSite(under.Latitude, under.Longitude, LaunchPad.GroundUnder(Body, LowestPoint, _state.Time));
            Quatd stands = CelestialBody.Upright(Body.PointAbove(_state.Spot, 0, _state.Time)).Inverse * _state.Attitude;
            Vec3d nose = stands.Rotate(Vec3d.UnitY);
            if (under.InSea)
            {
                _state.Lean = Vec3d.Cross(Vec3d.UnitY, nose).Normalized * Vec3d.Angle(Vec3d.UnitY, nose);
                _state.AfloatSince = _state.Time;
                _state.FellIn = down;
            }
            Vec3d side = Quatd.Between(nose, Vec3d.UnitY).Rotate(stands.Rotate(Vec3d.UnitX));
            _state.Heading = Math.Atan2(-side.Z, side.X);
            StandOnGround();
        }

        private protected void Record(FlightEventKind kind, string detail = "") => _events.Add(new FlightEvent(_state.Time, kind, detail));
    }
}
