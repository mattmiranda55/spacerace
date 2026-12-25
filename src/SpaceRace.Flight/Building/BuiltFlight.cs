using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A rocket from the VAB in flight, or a piece it let go of. Weight, thrust and air all act where the parts are, so a
    /// lopsided rocket leans and one that's heavy at the bottom flips.
    /// </summary>
    public sealed class BuiltFlight : Flight
    {
        /// <summary>Two pieces part this fast, in m/s.</summary>
        private const double PartingSpeed = 1;

        public readonly BuiltRocket Built;
        private readonly List<BuiltFlight> _pieces = new List<BuiltFlight>();
        private readonly List<double> _firedAt = new List<double>();
        private BuiltPiece _now;

        public BuiltFlight(BuiltRocket rocket, CelestialBody body, GroundSite site, double time = 0) : base(body, rocket.OnPad(site, time))
        {
            Built = rocket;
            _now = new BuiltPiece(rocket, State);
            StandOnGround();
        }

        /// <summary>Carries on from a saved state.</summary>
        public BuiltFlight(BuiltRocket rocket, CelestialBody body, FlightState state) : base(body, state.Copy())
        {
            Built = rocket;
            _now = new BuiltPiece(rocket, State);
        }

        /// <summary>Everything it has let go of, in order.</summary>
        public IReadOnlyList<BuiltFlight> Pieces => _pieces;

        /// <summary>When each stage was fired, from the first.</summary>
        public IReadOnlyList<double> StagesFiredAt => _firedAt;

        public bool Guided => _now.Guided;
        /// <summary>Halfway up what's left of it.</summary>
        public double Middle => (_now.Low + _now.High) / 2;
        public bool Has(int part) => State.Attached[Built.Sections.Of(Built.Parts[part])];

        public override MassProperties Mass => _now.Mass(State.Propellant);
        public override LegSpec? Legs => _now.Legs;
        private protected override double StandsAt => LegsDown && Legs!.UnfoldTime > 0 ? _now.Lowest(Vec3d.UnitY, true).Y : _now.Low;
        private protected override Vec3d LowestPoint => State.Position
            + State.Attitude.Rotate(_now.Lowest(State.Attitude.InverseRotate(CelestialBody.Up(State.Position)), LegsDown) - Mass.Balance);
        private protected override int CurrentStage => Math.Max(State.NextStage, 1);

        // --- Engines ---

        private bool CanBurn(in BuiltPiece.Motor motor) => motor.Free && State.Asked[motor.Part] && State.Propellant[motor.Tank] > 0;
        private bool Burns(in BuiltPiece.Motor motor) => (State.EngineOn || motor.Spec.Solid && State.Phase != FlightPhase.Crashed) && CanBurn(motor);

        public override bool Burning
        {
            get
            {
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (Burns(motor)) return true;
                return false;
            }
        }

        /// <summary>Whether an engine is burning, by its number in the rocket's parts.</summary>
        public bool Burns(int part)
        {
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Part == part) return Burns(motor);
            return false;
        }

        private bool AnyCanBurn
        {
            get
            {
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (CanBurn(motor)) return true;
                return false;
            }
        }

        /// <summary>One that's burning or could be, or on the pad one from the first stage. The throttle goes as low as the best of them can, and a solid booster only counts by itself.</summary>
        public override EngineSpec? Engine
        {
            get
            {
                EngineSpec? best = null;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if ((CanBurn(motor) || State.NextStage == 0 && Built.StageCount > 0 && Built.Stages[0].Contains(motor.Part)) && (best == null || motor.Spec.MinThrottle < best.MinThrottle)) best = motor.Spec;
                return best;
            }
        }

        public override Vec3d Nozzle
        {
            get
            {
                Vec3d middle = Vec3d.Zero;
                double all = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                {
                    if (!Burns(motor)) continue;
                    middle += motor.Bottom * motor.Spec.Thrust;
                    all += motor.Spec.Thrust;
                }
                return all > 0 ? middle / all : new Vec3d(0, _now.Low, 0);
            }
        }

        public override int EnginesLit
        {
            get
            {
                int lit = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (Burns(motor)) lit += State.LandingEngines ? motor.Spec.LandingEngines : motor.Spec.Engines;
                return lit;
            }
        }

        public override IReadOnlyList<Bell> Bells
        {
            get
            {
                var bells = new List<Bell>();
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (motor.Free) Bell.Add(bells, motor.Spec, Built.Parts[motor.Part].Spec.Diameter, motor.Bottom.X, motor.Bottom.Z, Burns(motor), State.LandingEngines);
                return bells;
            }
        }

        public override double RatedPush
        {
            get
            {
                double push = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (Burns(motor)) push += motor.Spec.Thrust * Lit(motor.Spec) * RealThrottle(motor.Spec);
                return push;
            }
        }

        public override double FullThrust
        {
            get
            {
                double pressure = Body.Air.Pressure(Altitude), thrust = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (CanBurn(motor)) thrust += motor.Spec.FullThrust(pressure) * Lit(motor.Spec);
                return thrust;
            }
        }

        private double Thrust(in BuiltPiece.Motor motor, double pressure) =>
            Burns(motor) ? motor.Spec.FullThrust(pressure) * Lit(motor.Spec) * RealThrottle(motor.Spec) : 0;

        private protected override double TotalThrust
        {
            get
            {
                double pressure = Body.Air.Pressure(Altitude), thrust = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors) thrust += Thrust(motor, pressure) * motor.Up.Y;
                return thrust;
            }
        }

        /// <summary>Kilograms of propellant for the engines that have been told to light, or everything aboard before that. And how much there was at the start.</summary>
        public (double left, double full) Supply
        {
            get
            {
                double left = 0, full = 0, all = 0, most = 0;
                for (int i = 0; i < State.Propellant.Length; i++)
                {
                    if (!State.Attached[Built.SectionOf(i)]) continue;
                    all += State.Propellant[i];
                    most += Built.FullTank(i);
                    if (!Feeds(i)) continue;
                    left += State.Propellant[i];
                    full += Built.FullTank(i);
                }
                return full > 0 ? (left, full) : (all, most);
            }
        }

        private bool Feeds(int tank)
        {
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Tank == tank && motor.Free && State.Asked[motor.Part]) return true;
            return false;
        }

        /// <summary>Kilograms a second out of a section's tanks or a solid booster.</summary>
        private double Flow(int tank)
        {
            double flow = 0;
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Tank == tank && Burns(motor)) flow += motor.Spec.MassFlow * Lit(motor.Spec) * RealThrottle(motor.Spec);
            return flow;
        }

        private protected override double TimeToDry()
        {
            double soonest = double.PositiveInfinity;
            for (int i = 0; i < State.Propellant.Length; i++)
            {
                double flow = Flow(i);
                if (flow > 0) soonest = Math.Min(soonest, State.Propellant[i] / flow);
            }
            return soonest;
        }

        private protected override void RunDry()
        {
            const double lastDrop = 1e-6;
            bool ran = false;
            for (int i = 0; i < State.Propellant.Length; i++)
            {
                if (State.Propellant[i] > lastDrop || Flow(i) == 0) continue;
                State.Propellant[i] = 0;
                ran = true;
            }
            if (ran) Record(FlightEventKind.OutOfPropellant, $"stage {CurrentStage}");
            if (!AnyCanBurn) State.EngineOn = false;
        }

        private protected override void BurnPropellant(double dt)
        {
            if (!Burning) return;
            Span<double> burned = stackalloc double[State.Propellant.Length];
            for (int i = 0; i < burned.Length; i++) burned[i] = Flow(i) * dt;
            // Never quite 0 here, because an engine without propellant isn't burning and RunDry couldn't tell it from one that never was.
            for (int i = 0; i < burned.Length; i++)
                if (burned[i] > 0) State.Propellant[i] = Math.Max(State.Propellant[i] - burned[i], double.Epsilon);
        }

        // --- Forces ---

        /// <summary>How far an engine is from the center, if it's far enough to roll the rocket.</summary>
        private static double RollArm(Vec3d arm)
        {
            double away = arm.Without(Vec3d.UnitY).Length;
            return away > 0.2 ? away : 0;
        }

        private protected override Steering Steer(MassProperties mass)
        {
            if (!Guided || State.NoseTarget.LengthSquared == 0) return default;
            double pressure = Body.Air.Pressure(Altitude), swing = 0, arms = 0, roll = 0;
            Vec3d others = AirPush(State.Position, State.Velocity, State.Attitude, State.TurnRate, mass).torque;
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                double thrust = Thrust(motor, pressure);
                if (thrust == 0) continue;
                Vec3d arm = motor.Pivot - mass.Balance;
                others += Vec3d.Cross(arm, motor.Up * thrust);
                double most = thrust * motor.Swing;
                swing += most;
                arms += most * arm.Y;
                roll += most * RollArm(arm);
            }
            Vec3d wind = SurfaceVelocity;
            var (fins, finArm) = State.GridFinsOut ? _now.GridFins(Body.Air.Density(Altitude) * Math.Abs(Vec3d.Dot(Nose, wind)) * wind.Length / 2, mass.Balance) : (0, 0);
            return new Steering(AttitudeControl.Solve(State, mass, others, swing > 0 ? arms / swing : 0, swing, finArm, fins, _now.Thrusters(mass.Balance), roll));
        }

        private (Vec3d force, Vec3d torque) AirPush(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass)
        {
            double altitude = Body.Altitude(r), density = Body.Air.Density(altitude);
            return density <= 0 ? (Vec3d.Zero, Vec3d.Zero)
                : _now.Air(attitude.InverseRotate(Body.SurfaceVelocity(r, v)), turn, density, Atmosphere.SpeedOfSound(altitude), mass.Balance, State.GridFinsOut);
        }

        private protected override (Vec3d engines, Vec3d air, Vec3d torque) Push(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass, Steering steering)
        {
            double pressure = Body.Air.Pressure(Body.Altitude(r)), swing = 0, roll = 0;
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                double most = Thrust(motor, pressure) * motor.Swing;
                swing += most;
                roll += most * RollArm(motor.Pivot - mass.Balance);
            }
            var (air, torque) = AirPush(r, v, attitude, turn, mass);
            Vec3d engines = Vec3d.Zero;
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                double thrust = Thrust(motor, pressure), most = thrust * motor.Swing;
                if (thrust == 0) continue;
                Vec3d arm = motor.Pivot - mass.Balance;
                Vec3d side = most > 0 ? steering.Swing * (most / swing) : Vec3d.Zero;
                if (RollArm(arm) > 0) side += new Vec3d(arm.Z, 0, -arm.X).Normalized * (steering.EngineRoll * most / roll);
                side = side.Without(motor.Up).ClampedTo(most);
                Vec3d push = side + motor.Up * Math.Sqrt(thrust * thrust - side.LengthSquared);
                engines += push;
                torque += Vec3d.Cross(arm, push);
            }
            if (State.GridFinsOut && steering.Fins.LengthSquared > 0)
            {
                air += steering.Fins;
                torque += Vec3d.Cross(new Vec3d(0, _now.GridFins(1, mass.Balance).arm, 0), steering.Fins);
            }
            return (engines, air, torque + steering.Thrusters);
        }

        // --- Stages ---

        /// <summary>Lights the engines, or the first stage from the pad.</summary>
        public override void Ignite()
        {
            if (State.EngineOn || State.Phase == FlightPhase.Crashed) return;
            if (State.NextStage == 0)
            {
                NextStage();
                return;
            }
            if (!AnyCanBurn) return;
            State.EngineOn = true;
            Record(FlightEventKind.Ignition, $"stage {CurrentStage}");
        }

        /// <summary>Does everything in the player's next stage: lets go, opens, then lights.</summary>
        public void NextStage()
        {
            if (State.Phase == FlightPhase.Crashed || State.NextStage >= Built.StageCount) return;
            IReadOnlyList<int> stage = Built.Stages[State.NextStage++];
            _firedAt.Add(State.Time);
            HashSet<int> before = CanBurnNow();
            bool wasOn = State.EngineOn;
            var parted = new List<(BuiltFlight piece, Vec3d joint, Vec3d way)>();
            foreach (int part in stage)
                if (Has(part) && Built.Parts[part].Spec.Kind == PartKind.Decoupler) LetGo(part, parted);
            // All at once, so boosters on opposite sides don't push the rocket over.
            double left = Mass.Mass;
            foreach (var (piece, joint, way) in parted)
            {
                Vec3d push = way * (PartingSpeed * piece.Mass.Mass * left / (piece.Mass.Mass + left));
                piece.Knock(joint, push);
                Knock(joint, -push);
            }
            foreach (int part in stage)
                if (Has(part) && State.Shells[part] && Built.Parts[part].Spec.Shell!.Jaws == null) Open(part);
            // An engine with something still joined below it waits, and lights when that goes.
            foreach (int part in stage)
                if (Has(part) && Built.Parts[part].Spec.Engine != null) State.Asked[part] = true;

            if (CanBurnNow().Except(before).Any())
            {
                if (!wasOn) State.Throttle = 1;
                State.EngineOn = true;
                Record(FlightEventKind.Ignition, $"stage {State.NextStage}");
            }
            else if (State.EngineOn && !AnyCanBurn) CutOff();
        }

        private HashSet<int> CanBurnNow() => new HashSet<int>(_now.Motors.Where(motor => CanBurn(motor)).Select(motor => motor.Part));

        private void Open(int part)
        {
            Vec3d before = Mass.Balance;
            State.Shells[part] = false;
            _now = new BuiltPiece(Built, State);
            MoveCenter(before);
            if (State.Phase == FlightPhase.Grounded) StandOnGround();
            Record(FlightEventKind.FairingDropped);
        }

        /// <param name="parted">Gets each piece that goes, where it was joined, and the way it's pushed.</param>
        private void LetGo(int decoupler, List<(BuiltFlight piece, Vec3d joint, Vec3d way)> parted)
        {
            CraftPart part = Built.Parts[decoupler];
            List<Sections.Cut> cuts = Built.Sections.Cuts.Where(cut => cut.Decoupler.Id == part.Id && State.Attached[cut.Below] && State.Attached[cut.Above]).ToList();
            if (cuts.Count == 0) return;
            if (part.Spec.Shell?.Jaws != null) State.JawsOpenedAt = State.Time;
            HashSet<int> kept = Joined(State.Attached[Built.Last] ? Built.Last : cuts[0].Above, cuts);
            FlightState whole = State.Copy();
            Vec3d balance = Mass.Balance;
            PartEnd split = part.Split;
            double ground = _now.Low;
            foreach (int start in cuts.SelectMany(cut => new[] { cut.Below, cut.Above }))
            {
                if (kept.Contains(start) || !State.Attached[start]) continue;
                HashSet<int> gone = Joined(start, cuts);
                foreach (int section in gone) State.Attached[section] = false;
                FlightState its = whole.Copy();
                for (int i = 0; i < its.Attached.Length; i++) its.Attached[i] = gone.Contains(i);
                its.EngineOn = false;
                its.NoseTarget = Vec3d.Zero;
                var piece = new BuiltFlight(Built, Body, its);
                piece.Leave(balance, ground);
                _pieces.Add(piece);
                parted.Add((piece, split.At, cuts.Any(cut => gone.Contains(cut.Above)) ? split.Way : -split.Way));
            }
            _now = new BuiltPiece(Built, State);
            Leave(balance, ground);
            Record(FlightEventKind.StageSeparation, $"stage {State.NextStage}");
        }

        /// <summary>The sections still joined to one, once some cuts are made.</summary>
        private HashSet<int> Joined(int start, List<Sections.Cut> cuts)
        {
            var joined = new HashSet<int> { start };
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (Sections.Cut cut in Built.Sections.Cuts)
                {
                    if (cuts.Contains(cut) || !State.Attached[cut.Below] || !State.Attached[cut.Above]) continue;
                    if (joined.Contains(cut.Below) != joined.Contains(cut.Above)) grew |= joined.Add(cut.Below) | joined.Add(cut.Above);
                }
            }
            return joined;
        }

        /// <summary>The rest has just gone, so this has a center of mass of its own.</summary>
        /// <param name="ground">What stood on the ground, if anything did. A piece that doesn't reach that low falls.</param>
        private void Leave(Vec3d balance, double ground)
        {
            MoveCenter(balance);
            if (State.Phase != FlightPhase.Grounded) return;
            if (_now.Low < ground + 0.01) StandOnGround();
            else State.Phase = FlightPhase.Flying;
        }

        /// <summary>A short push at a point of the rocket, in its own axes and newton seconds.</summary>
        private void Knock(Vec3d at, Vec3d push)
        {
            if (State.Phase != FlightPhase.Flying) return;
            MassProperties mass = Mass;
            State.Velocity += State.Attitude.Rotate(push) / mass.Mass;
            State.TurnRate += mass.Inertia.Solve(Vec3d.Cross(at - mass.Balance, push));
        }
    }
}
