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
        /// <summary>Seconds an engine burns inside a hot staging ring before the ring lets go.</summary>
        public const double HotFor = 1;
        /// <summary>How fast exhaust spreads: meters out for each meter back.</summary>
        private const double ExhaustSpread = 0.35;
        /// <summary>Exhaust that has spread this many times as wide as a ring doesn't push it anymore.</summary>
        private const double TooWide = 20;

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
        /// <summary>From its lowest point to its highest.</summary>
        public double Tall => _now.High - _now.Low;
        internal double Low => _now.Low;
        internal double High => _now.High;
        /// <summary>Half as wide as its widest part, without fins and other things on its sides.</summary>
        internal double HullRadius => _now.Width / 2;
        public override double Width => _now.Width;
        public override double PropellantLeft => State.Propellant.Where((left, i) => State.Attached[Built.SectionOf(i)]).Sum();
        /// <summary>The belly of a ship with wings is its heat shield.</summary>
        private protected override Vec3d? Shield => _now.HasWings ? Belly : _now.Shielded ? -Vec3d.UnitY : (Vec3d?)null;
        private protected override string? Hits => CatchTower.Near(this) && CatchTower.Room(this) < 0 ? "Hit the tower" : null;
        public bool HasGridFins => Built.Parts.Where((part, i) => part.Spec.GridFin != null && Has(i)).Any();
        public bool Has(int part) => State.Attached[Built.Sections.Of(Built.Parts[part])];

        public override MassProperties Mass => _now.Mass(State.Propellant);
        public override LegSpec? Legs => _now.Legs;
        private protected override double Highest => _now.High;
        public override double StandsAt => LegsDown && Legs!.UnfoldTime > 0 ? _now.Lowest(Vec3d.UnitY, true).Y : _now.Low;
        private protected override Vec3d LowestPoint => State.Position
            + State.Attitude.Rotate(_now.Lowest(State.Attitude.InverseRotate(CelestialBody.Up(State.Position)), LegsDown) - Mass.Balance);
        private protected override int CurrentStage => Math.Max(State.NextStage, 1);

        // --- Being caught ---

        /// <summary>How high its catch pins are above its bottom, if it has any.</summary>
        public double? Pins => _now.Pins - _now.Low;
        /// <summary>The middle between them, in the world.</summary>
        internal Vec3d PinsAt => PointAt(_now.Low + (Pins ?? 0));
        /// <summary>A tower is going to catch it, so it flies its pins to the arms instead of its feet to the ground.</summary>
        public bool ForTower { get; set; }
        /// <summary>It could stand on the raised pad again, or there's something in the way and it has to stay on the arms.</summary>
        internal bool FitsPad => Has(0) && ReferenceEquals(LaunchPad.For(Built), LaunchPad.Raised);

        public override double HeightLeft => ForTower && Pins is double pins && State.Phase == FlightPhase.Flying
            ? Body.Altitude(PinsAt) - CatchTower.RailFor(pins) : FootAltitude;

        /// <summary>The speed of a point on its center line over the ground.</summary>
        internal Vec3d SpeedAt(double height) => SurfaceVelocity + State.Attitude.Rotate(Vec3d.Cross(State.TurnRate, new Vec3d(0, _now.Low + height, 0) - Mass.Balance));

        /// <summary>The arms have it.</summary>
        internal void Catch(double down, double drift, double tilt)
        {
            CutOff();
            Touch = (down, drift, tilt);
            State.Phase = FlightPhase.Grounded;
            State.Caught = true;
            State.NoseTarget = State.SideTarget = Vec3d.Zero;
            Record(FlightEventKind.Landed, $"caught, {HowItTouched}");
        }

        /// <summary>Hangs it by its pins from a point in the world.</summary>
        internal void Hang(Vec3d pins, double heading, Vec3d lean)
        {
            State.Heading = heading;
            State.Lean = lean;
            Quatd turn = lean.LengthSquared == 0 ? Quatd.Identity : Quatd.FromAxisAngle(lean.Normalized, lean.Length);
            Vec3d low = pins - (CelestialBody.Upright(pins) * turn).Rotate(new Vec3d(0, _now.Low + Pins!.Value - StandsAt, 0));
            GroundSite under = Body.SiteUnder(low, State.Time);
            State.Spot = new GroundSite(under.Latitude, under.Longitude, Body.Altitude(low));
            StandOnGround();
        }

        /// <summary>It's been taken somewhere else while nobody looked, and stands there.</summary>
        internal void MoveTo(GroundSite spot)
        {
            State.Spot = spot;
            State.Caught = false;
            State.Lean = Vec3d.Zero;
            StandOnGround();
        }

        // --- Engines ---

        private bool CanBurn(in BuiltPiece.Motor motor) => (motor.Free || motor.InRing) && State.Asked[motor.Part] && State.Propellant[motor.Tank] > 0;
        private bool Burns(in BuiltPiece.Motor motor) => (State.EngineOn || motor.Spec.Solid && State.Phase != FlightPhase.Crashed) && CanBurn(motor);

        /// <summary>An engine is burning in a hot staging ring that's about to let go. What's below the ring only pushes enough to keep its propellant settled.</summary>
        public bool HotStaging => LettingGo && _now.Motors.Any(motor => motor.InRing && State.Asked[motor.Part]);
        /// <summary>A stage has been set off, but it hasn't let go yet.</summary>
        private bool LettingGo => !double.IsInfinity(State.LetsGoAt);
        /// <summary>The nose is opening, or a stage that has just let go isn't clear yet, so nothing may light.</summary>
        /// <summary>It floats along above the air with nothing pushing it, so whoever is inside floats too.</summary>
        public bool Coasts => State.Phase == FlightPhase.Flying && !Burning && !Parting && !State.BellyFirst && Altitude > Body.Air.Top;

        public override bool Parting => LettingGo && !HotStaging || !double.IsInfinity(State.LightsAt);

        private bool HoldsBack(in BuiltPiece.Motor motor) => HotStaging && !motor.InRing && !motor.Spec.Solid;

        /// <summary>How much of an engine part's full thrust it's asked for.</summary>
        private double Share(in BuiltPiece.Motor motor) =>
            HoldsBack(motor) ? motor.Spec.MinThrottle * motor.Spec.LandingEngines / motor.Spec.Engines : Lit(motor.Spec) * RealThrottle(motor.Spec);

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

        /// <summary>How many of an engine part's own engines are lit, and at what throttle.</summary>
        public (int lit, double throttle) Running(int part)
        {
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                if (motor.Part != part || !Burns(motor)) continue;
                return HoldsBack(motor) ? (motor.Spec.LandingEngines, motor.Spec.MinThrottle) : (State.LandingEngines ? motor.Spec.LandingEngines : motor.Spec.Engines, RealThrottle(motor.Spec));
            }
            return (0, 0);
        }

        /// <summary>Whether an engine has nothing joined below it.</summary>
        public bool IsFree(int part)
        {
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Part == part) return motor.Free;
            return false;
        }

        /// <summary>Whether an engine burns inside a hot staging ring, so its exhaust leaves sideways.</summary>
        public bool BurnsInRing(int part)
        {
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Part == part) return motor.InRing && Burns(motor);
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
                    if (!Burns(motor) || motor.InRing) continue;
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
                    if (Burns(motor)) lit += State.LandingEngines || HoldsBack(motor) ? motor.Spec.LandingEngines : motor.Spec.Engines;
                return lit;
            }
        }

        public override IReadOnlyList<Bell> Bells
        {
            get
            {
                var bells = new List<Bell>();
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (motor.Free) Bell.Add(bells, motor.Spec, Built.Parts[motor.Part].Spec.Diameter, motor.Bottom.X, motor.Bottom.Z, Burns(motor), State.LandingEngines || HoldsBack(motor));
                return bells;
            }
        }

        public override double RatedPush
        {
            get
            {
                double push = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (Burns(motor)) push += motor.Spec.Thrust * Share(motor);
                return push;
            }
        }

        public override double FullThrust
        {
            get
            {
                double pressure = Body.Air.Pressure(Altitude), thrust = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                    if (CanBurn(motor) && !motor.InRing) thrust += motor.Spec.FullThrust(pressure) * Lit(motor.Spec);
                return thrust;
            }
        }

        internal override double ThrustIn(double pressure, bool landing = false)
        {
            double thrust = 0;
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (CanBurn(motor) && !motor.InRing) thrust += landing ? motor.Spec.FullThrust(pressure) * motor.Spec.LandingEngines / motor.Spec.Engines : motor.Spec.FullThrust(pressure);
            return thrust;
        }

        internal override double EnginePivot
        {
            get
            {
                double heights = 0, all = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                {
                    if (!CanBurn(motor) || motor.InRing) continue;
                    heights += motor.Pivot.Y * motor.Spec.Thrust;
                    all += motor.Spec.Thrust;
                }
                return all > 0 ? heights / all : _now.Low;
            }
        }

        internal override Vec3d AirForce(Vec3d wind) =>
            _now.Air(wind, Vec3d.Zero, Body.Air.Density(Altitude), Atmosphere.SpeedOfSound(Altitude), Mass.Balance, State.GridFinsOut, State.Folds).force;

        internal override double FallingDragArea(bool gridFins) => _now.FallingDragArea(gridFins);

        /// <summary>It can fly itself home and stand up there: something to steer with, propellant for its engine, and legs.</summary>
        public bool CanLand => Guided && Legs != null && AnyCanBurn;
        /// <summary>The same with catch pins instead of legs, for a tower.</summary>
        public bool CanBeCaught => Guided && Legs == null && Pins != null && AnyCanBurn;

        /// <summary>What it adds to the rocket. One in a ring adds nothing, because its exhaust pushes the shield down as hard as it pushes the engine up.</summary>
        private double Thrust(in BuiltPiece.Motor motor, double pressure) =>
            Burns(motor) && !motor.InRing ? motor.Spec.FullThrust(pressure) * Share(motor) : 0;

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
                if (motor.Tank == tank && (motor.Free || motor.InRing) && State.Asked[motor.Part]) return true;
            return false;
        }

        /// <summary>Kilograms a second out of a section's tanks or a solid booster.</summary>
        private double Flow(int tank)
        {
            double flow = 0;
            foreach (BuiltPiece.Motor motor in _now.Motors)
                if (motor.Tank == tank && Burns(motor)) flow += motor.Spec.MassFlow * Share(motor);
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

        /// <summary>The jets are in a guidance unit, and use what's in the tanks it came with.</summary>
        public override JetSpec? Jets => JetsIn is int part ? Built.Parts[part].Spec.Jets : null;
        private int? JetsIn
        {
            get
            {
                for (int i = Built.Parts.Count - 1; i >= 0; i--)
                    if (Built.Parts[i].Spec.Jets != null && Has(i)) return i;
                return null;
            }
        }
        private bool FeedsJets(int tank) => JetsIn is int part && Built.SectionOf(tank) == Built.Sections.Of(Built.Parts[part]);
        public override double JetPropellant
        {
            get
            {
                double left = 0;
                for (int i = 0; i < State.Propellant.Length; i++)
                    if (FeedsJets(i)) left += State.Propellant[i];
                return left;
            }
        }

        public override double JetTank => Enumerable.Range(0, State.Propellant.Length).Where(FeedsJets).Sum(Built.FullTank);

        private protected override void BurnPropellant(double dt)
        {
            double jets = JetFlow * dt;
            for (int i = 0; i < State.Propellant.Length && jets > 0; i++)
            {
                if (!FeedsJets(i)) continue;
                double used = Math.Min(jets, State.Propellant[i]);
                State.Propellant[i] -= used;
                jets -= used;
            }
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

        /// <summary>Share of all it can steer with that the assist lets the air use up. The rest stops a swing and covers thicker air ahead.</summary>
        private const double SteeringSpent = 0.5;
        /// <summary>Radians off the airflow that a rocket has to be able to hold for its engine to stop.</summary>
        private const double HeldLean = 0.5 * Constants.Degree;
        private const double LinedUp = 1.5 * Constants.Degree;
        /// <summary>Degrees off the airflow to try, up to all the way round.</summary>
        private static readonly double[] Leans = { 0.5, 1, 2, 3, 4.5, 6, 8, 11, 15, 20, 27, 36, 48, 65, 90, 120, 150, 180 };

        /// <summary>The nearest direction to one that the rocket can point its nose in without the air turning it over.</summary>
        /// <param name="engines">False if they're about to stop.</param>
        public Vec3d WithinReach(Vec3d way, bool engines = true)
        {
            Vec3d wind = SurfaceVelocity;
            if (Body.Air.Density(Altitude) <= 0 || wind.Length < 1) return way;
            // Gravity keeps bending the path, so this is where the airflow will be by the time the nose gets there.
            Vec3d flow = Straight(AttitudeControl.Lag);
            Vec3d axis = Vec3d.Cross(flow, way).Normalized;
            if (axis.LengthSquared == 0) return way;
            double lean = Vec3d.Angle(flow, way), most = MostLean(axis, lean, engines);
            return lean <= most ? way : Quatd.FromAxisAngle(axis, most).Rotate(flow);
        }

        /// <summary>It would stay pointed into the airflow with nothing but thrusters, fins and its shape.</summary>
        public bool HoldsWithoutEngines
        {
            get
            {
                Vec3d wind = SurfaceVelocity;
                if (Body.Air.Density(Altitude) <= 0 || wind.Length < 1) return true;
                // Lined up now, and turning along with the path.
                Vec3d noseSoon = Nose + Vec3d.Cross(State.Attitude.Rotate(State.TurnRate), Nose);
                return Vec3d.Angle(Nose, Straight(0)) < LinedUp && Vec3d.Angle(noseSoon, Straight(1)) < LinedUp && !AirCanTurnIt;
            }
        }

        /// <summary>The air is thick enough to turn it over once the engines are off, however well it's lined up.</summary>
        private bool AirCanTurnIt
        {
            get
            {
                if (Body.Air.Density(Altitude) <= 0 || SurfaceVelocity.Length < 1) return false;
                Vec3d flow = Straight(0), side = Vec3d.Cross(flow, State.Attitude.Rotate(Vec3d.UnitX)).Normalized;
                return MostLean(side, HeldLean, false) < HeldLean || MostLean(Vec3d.Cross(flow, side), HeldLean, false) < HeldLean;
            }
        }

        /// <summary>The way the nose points when it's straight in the airflow, some seconds from now. Coming down engines first, the air comes from the other end.</summary>
        private Vec3d Straight(double seconds)
        {
            Readings now = Read();
            Vec3d wind = SurfaceVelocity + (now.Gravity + now.ThrustAcceleration + now.AirAcceleration) * seconds;
            return Vec3d.Dot(Nose, SurfaceVelocity) < 0 ? -wind.Normalized : wind.Normalized;
        }

        /// <summary>How far the nose can lean from the airflow, up to a limit, before the air pushes it over harder than it can steer back.</summary>
        /// <param name="round">What it turns round to lean that way, in world axes.</param>
        private double MostLean(Vec3d round, double limit, bool engines)
        {
            Vec3d flow = Straight(0), axis = round.Without(flow).Normalized;
            MassProperties mass = Mass;
            double pressure = Body.Air.Pressure(Altitude), strength = _now.Thrusters(mass.Balance).pitch;
            if (engines)
                foreach (BuiltPiece.Motor motor in _now.Motors) strength += Thrust(motor, pressure) * motor.Swing * Math.Abs((motor.Pivot - mass.Balance).Y);
            if (State.GridFinsOut)
            {
                var (push, arm) = _now.GridFins(Body.Air.Density(Altitude) * SurfaceVelocity.LengthSquared / 2, mass.Balance);
                strength += push * Math.Abs(arm);
            }
            strength *= SteeringSpent;
            double before = 0, turnedBefore = 0;
            foreach (double degrees in Leans)
            {
                double lean = Math.Min(degrees * Constants.Degree, limit);
                Vec3d nose = Quatd.FromAxisAngle(axis, lean).Rotate(flow);
                Quatd attitude = Quatd.Between(Nose, nose) * State.Attitude;
                double turned = Vec3d.Dot(attitude.Rotate(AirPush(State.Position, State.Velocity, attitude, Vec3d.Zero, mass).torque), axis);
                if (turned > strength) return turnedBefore >= strength ? before : before + (lean - before) * (strength - turnedBefore) / (turned - turnedBefore);
                if (lean >= limit) break;
                (before, turnedBefore) = (lean, turned);
            }
            return limit;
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
            return new Steering(AttitudeControl.Solve(State, mass, others, swing > 0 ? arms / swing : 0, swing, finArm, fins, _now.Thrusters(mass.Balance), roll, State.BellyFirst ? WingForce(mass) : default));
        }

        /// <summary>Which way a ship's belly faces, in its own axes.</summary>
        public static Vec3d Belly => BuiltPiece.Belly;
        public override bool HasShield => false;
        public override ChuteSpec? Parachutes => null;
        /// <summary>It can fall belly first and steer with its wings.</summary>
        public bool HasWings => Guided && _now.HasWings;

        /// <summary>Drag when falling belly first with its wings halfway, as coefficient times area.</summary>
        internal double BellyDragArea => Flat().all;
        /// <summary>How much of that push is on the wings, which is what turns when it rolls.</summary>
        internal double WingShare => Flat().wings / Flat().all;
        private (double all, double wings) Flat() => _now.Flat(Mass.Balance);

        /// <summary>How far a part is turned about its own long axis at its root, in radians, because it's a wing that's folded.</summary>
        public double FoldOf(int part) => State.Folds[part] == 0 ? 0 : State.Folds[part] * _now.FoldWay(part);

        private Vec3d Wind => State.Attitude.InverseRotate(SurfaceVelocity);
        private (double pitch, double roll) WingForce(MassProperties mass) => _now.WingForce(Wind, Body.Air.Density(Altitude), mass.Balance);

        private protected override void MoveWings()
        {
            if (!_now.HasWings) return;
            if (!State.BellyFirst || State.Phase != FlightPhase.Flying)
            {
                _now.Fold(State.Folds, State.WingsIn && State.Phase == FlightPhase.Flying, StepLength);
                return;
            }
            double density = Guided ? Body.Air.Density(Altitude) : 0;
            MassProperties mass = Mass;
            Vec3d wind = Wind;
            if (density <= 0)
            {
                _now.Fold(State.Folds, Vec3d.Zero, Vec3d.Zero, wind, State.TurnRate, 0, mass.Balance, StepLength);
                return;
            }
            Vec3d air = AirPush(State.Position, State.Velocity, State.Attitude, State.TurnRate, mass).torque;
            var (pitch, roll) = _now.Thrusters(mass.Balance);
            var wings = WingForce(mass);
            _now.Fold(State.Folds, AttitudeControl.Wanted(State, mass, (pitch + wings.pitch, roll + wings.roll)), air, wind, State.TurnRate, density, mass.Balance, StepLength);
        }

        private (Vec3d force, Vec3d torque) AirPush(Vec3d r, Vec3d v, Quatd attitude, Vec3d turn, MassProperties mass)
        {
            double altitude = Body.Altitude(r), density = Body.Air.Density(altitude);
            return density <= 0 ? (Vec3d.Zero, Vec3d.Zero)
                : _now.Air(attitude.InverseRotate(Body.SurfaceVelocity(r, v)), turn, density, Atmosphere.SpeedOfSound(altitude), mass.Balance, State.GridFinsOut, State.Folds);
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
                double thrust = Thrust(motor, pressure);
                if (thrust == 0) continue;
                Vec3d arm = motor.Pivot - mass.Balance, side = Sideways(motor, arm, thrust * motor.Swing, swing, roll, steering);
                Vec3d push = side + motor.Up * Math.Sqrt(thrust * thrust - side.LengthSquared);
                engines += push;
                torque += Vec3d.Cross(arm, push);
            }
            if (State.GridFinsOut && steering.Fins.LengthSquared > 0)
            {
                air += steering.Fins;
                torque += Vec3d.Cross(new Vec3d(0, _now.GridFins(1, mass.Balance).arm, 0), steering.Fins);
            }
            return (engines + JetPush, air, torque + steering.Thrusters);
        }

        /// <summary>One engine part's share of the steering.</summary>
        /// <param name="most">What it can push sideways, and what all of them can, straight and to roll.</param>
        private static Vec3d Sideways(in BuiltPiece.Motor motor, Vec3d arm, double most, double swing, double roll, in Steering steering)
        {
            Vec3d side = most > 0 ? steering.Swing * (most / swing) : Vec3d.Zero;
            if (RollArm(arm) > 0) side += new Vec3d(arm.Z, 0, -arm.X).Normalized * (steering.EngineRoll * most / roll);
            return side.Without(motor.Up).ClampedTo(most);
        }

        public override Vec3d SwingOf(int part)
        {
            double pressure = Body.Air.Pressure(Altitude), swing = 0, roll = 0;
            Vec3d balance = Mass.Balance, own = Vec3d.Zero;
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                double most = Thrust(motor, pressure) * motor.Swing;
                swing += most;
                roll += most * RollArm(motor.Pivot - balance);
            }
            foreach (BuiltPiece.Motor motor in _now.Motors)
            {
                double thrust = motor.Part == part ? Thrust(motor, pressure) : 0;
                if (thrust > 0) own = Sideways(motor, motor.Pivot - balance, thrust * motor.Swing, swing, roll, Steered) / thrust;
            }
            return own;
        }

        public override Vec3d Swing
        {
            get
            {
                Vec3d swing = Vec3d.Zero;
                double all = 0;
                foreach (BuiltPiece.Motor motor in _now.Motors)
                {
                    if (!Burns(motor) || motor.InRing) continue;
                    all += motor.Spec.Thrust;
                    if (motor.Spec.Joint > 0) swing += SwingOf(motor.Part) * motor.Spec.Thrust;
                }
                return all > 0 ? swing / all : Vec3d.Zero;
            }
        }

        // --- Stages ---

        /// <summary>Lights the engines, or the first stage from the pad.</summary>
        public override void Ignite()
        {
            if (State.EngineOn || State.Phase == FlightPhase.Crashed || Parting) return;
            for (int stage = 0; stage < State.NextStage; stage++)
                foreach (int part in Built.Stages[stage])
                    if (Has(part) && Built.Parts[part].Spec.Engine != null) State.Asked[part] = true;
            if (State.NextStage == 0)
            {
                NextStage();
                return;
            }
            if (!AnyCanBurn) return;
            State.EngineOn = true;
            Record(FlightEventKind.Ignition, $"stage {CurrentStage}");
        }

        /// <summary>Does everything in the player's next stage: lets go, opens, then lights. A hot staging ring lets go a moment after the engine above it lights. A nose that opens like jaws does it the other way round: it opens, throws the stage out, and that lights once it's clear.</summary>
        public void NextStage()
        {
            if (State.Phase == FlightPhase.Crashed || Parting || State.NextStage >= Built.StageCount && !HotStaging) return;
            if (HotStaging)
            {
                // Pressed again while the ring still holds, so it lets go now.
                LetGoNow();
                return;
            }
            IReadOnlyList<int> stage = Built.Stages[State.NextStage++];
            _firedAt.Add(State.Time);
            HashSet<int> before = CanBurnNow(), covered = Covered();
            // Standing on what it lets go of, it can't wait.
            bool wasOn = State.EngineOn, flying = State.Phase == FlightPhase.Flying;
            List<int> splits = stage.Where(part => Has(part) && Built.Parts[part].Spec.Kind == PartKind.Decoupler).ToList(), hot = splits.Where(part => LightsIn(part, stage)).ToList();
            List<int> jaws = splits.Where(part => JawsOf(part) != null && Holds(part)).ToList();
            List<int> plain = splits.Except(hot).Except(jaws).ToList();
            bool waits = flying && Uncovers(plain, stage);
            if (waits) CutOff();
            Part(plain);
            foreach (int part in stage)
                if (Has(part) && State.Shells[part] && Built.Parts[part].Spec.Shell!.Jaws == null) Open(part);
            // An engine with something still joined below it waits, and lights when that goes.
            foreach (int part in stage)
                if (Has(part) && Built.Parts[part].Spec.Engine != null) State.Asked[part] = true;

            if (jaws.Count > 0)
            {
                CutOff();
                State.JawsOpenedAt = State.Time;
                State.LetsGoAt = State.Time + JawsSpec.Opens;
            }
            else if (waits && CanBurnNow().Except(before).Any(covered.Contains)) LightLater(AirCanTurnIt ? 0 : LightsAfter, covered);
            else if (CanBurnNow().Except(before).Any())
            {
                if (hot.Count > 0) State.LetsGoAt = State.Time + HotFor;
                if (!wasOn || hot.Count > 0) State.Throttle = 1;
                State.EngineOn = true;
                Record(FlightEventKind.Ignition, $"stage {State.NextStage}");
            }
            else if (State.EngineOn && !AnyCanBurn) CutOff();
        }

        /// <summary>The engine joined on top of a hot staging ring, by its place in the list, or -1.</summary>
        private int EngineIn(int ring)
        {
            if (!Built.Parts[ring].Spec.HotStaging) return -1;
            Vec3d top = Built.Parts[ring].Split.At;
            return Array.FindIndex(_now.Motors, motor => motor.InRing && (motor.Bottom - top).Length < 0.01);
        }

        /// <summary>Whether a stage lights an engine inside a ring, so the ring has to wait. One that burns already has done that.</summary>
        private bool LightsIn(int ring, IReadOnlyList<int> stage)
        {
            int engine = EngineIn(ring);
            return engine >= 0 && stage.Contains(_now.Motors[engine].Part) && State.Propellant[_now.Motors[engine].Tank] > 0 && !Burns(_now.Motors[engine]);
        }

        private protected override void LetGoNow()
        {
            State.LetsGoAt = double.PositiveInfinity;
            List<int> waited = Built.Stages[State.NextStage - 1].Where(part => Holds(part) && (Built.Parts[part].Spec.HotStaging || JawsOf(part) != null)).ToList();
            Part(waited);
            double clear = waited.Select(part => JawsOf(part)?.ClearAfter ?? 0).DefaultIfEmpty(0).Max();
            if (clear > 0 && AnyCanBurn) LightLater(clear, Built.Stages[State.NextStage - 1]);
        }

        /// <summary>Lights the engines of a stage that has just let go, once it's clear.</summary>
        /// <param name="parts">The engines among them were still covered.</param>
        private void LightLater(double seconds, IEnumerable<int> parts)
        {
            State.LightsAt = State.Time + seconds;
            // Solid ones don't wait for the others, so these aren't told to light until then.
            foreach (int part in parts)
                if (Built.Parts[part].Spec.Engine?.Solid == true) State.Asked[part] = false;
        }

        /// <summary>Whether what's left after some decouplers go has an engine to light that was covered, and none that's still burning.</summary>
        private bool Uncovers(IReadOnlyList<int> decouplers, IReadOnlyList<int> stage)
        {
            List<Sections.Cut> cuts = decouplers.SelectMany(CutsAt).ToList();
            if (cuts.Count == 0) return false;
            HashSet<int> kept = Joined(State.Attached[Built.Last] ? Built.Last : cuts[0].Above, cuts), covered = Covered();
            bool Stays(in BuiltPiece.Motor motor) => kept.Contains(Built.Sections.Of(Built.Parts[motor.Part]));
            return !_now.Motors.Any(motor => Stays(motor) && Burns(motor) && !motor.Spec.Solid)
                && _now.Motors.Any(motor => Stays(motor) && covered.Contains(motor.Part) && State.Propellant[motor.Tank] > 0 && (State.Asked[motor.Part] || stage.Contains(motor.Part)));
        }

        /// <summary>Engines with something still joined below them, except in a hot staging ring.</summary>
        private HashSet<int> Covered() => new HashSet<int>(_now.Motors.Where(motor => !motor.Free && !motor.InRing).Select(motor => motor.Part));

        private JawsSpec? JawsOf(int part) => Built.Parts[part].Spec.Shell?.Jaws;

        private IEnumerable<Sections.Cut> CutsAt(int decoupler) => Built.Sections.Cuts.Where(cut => cut.Decoupler.Id == Built.Parts[decoupler].Id && State.Attached[cut.Below] && State.Attached[cut.Above]);

        /// <summary>Whether a decoupler still has something to let go of.</summary>
        private bool Holds(int decoupler) => CutsAt(decoupler).Any();

        /// <summary>Lets go at some decouplers, all at once, so boosters on opposite sides don't push the rocket over.</summary>
        private void Part(IEnumerable<int> decouplers)
        {
            var parted = new List<(BuiltFlight piece, Vec3d joint, Vec3d way)>();
            var speeds = new List<double>();
            foreach (int part in decouplers)
            {
                HashSet<int> covered = Covered();
                // Exhaust pushes the two apart, so a ring with an engine burning in it has no need of springs.
                int engine = EngineIn(part);
                bool pushed = engine >= 0 && Burns(_now.Motors[engine]);
                int before = parted.Count;
                LetGo(part, parted);
                if (JawsOf(part) != null)
                    foreach (var (piece, joint, way) in parted.Skip(before))
                    {
                        Vec3d push = way * (JawsSpec.ThrowSpeed * piece.Mass.Mass * Mass.Mass / (piece.Mass.Mass + Mass.Mass));
                        piece.Throw(joint, push);
                        Throw(joint, -push);
                    }
                if (pushed || JawsOf(part) != null) parted.RemoveRange(before, parted.Count - before);
                double speed = _now.Motors.Any(motor => motor.Free && covered.Contains(motor.Part)) ? StagingSpeed : PartingSpeed;
                while (speeds.Count < parted.Count) speeds.Add(speed);
            }
            double left = Mass.Mass;
            for (int i = 0; i < parted.Count; i++)
            {
                var (piece, joint, way) = parted[i];
                Vec3d push = way * (speeds[i] * piece.Mass.Mass * left / (piece.Mass.Mass + left));
                piece.Knock(joint, push);
                Knock(joint, -push);
            }
        }

        /// <summary>The push on this from the exhaust of an engine that has just left its hot staging ring, for one step. It fades as they move apart.</summary>
        public void FeelExhaust(BuiltFlight from)
        {
            if (State.Phase != FlightPhase.Flying || !from.Burning) return;
            double pressure = Body.Air.Pressure(Altitude);
            foreach (int part in Built.Rings)
            {
                if (!Has(part) || from.Has(part)) continue;
                PartEnd top = Built.Parts[part].Split;
                foreach (BuiltPiece.Motor motor in from._now.Motors)
                {
                    double thrust = from.Thrust(motor, pressure);
                    if (thrust == 0 || (motor.Bottom - top.At).Length > 0.01) continue;
                    Vec3d bell = from.State.Position + from.State.Attitude.Rotate(motor.Bottom - from.Mass.Balance), way = -from.State.Attitude.Rotate(motor.Up);
                    Vec3d gap = State.Position + State.Attitude.Rotate(top.At - Mass.Balance) - bell;
                    double back = Math.Max(Vec3d.Dot(gap, way), 0), radius = Built.Parts[part].Spec.Diameter / 2, wide = radius + back * ExhaustSpread;
                    if (gap.Without(way).Length > wide || wide > radius * TooWide) continue;
                    Knock(top.At, State.Attitude.InverseRotate(way) * (thrust * radius * radius / (wide * wide) * StepLength));
                }
            }
        }

        // --- What the autopilot looks at before it sets a stage off ---

        /// <summary>The sections that stay when the next stage goes, and each piece that leaves.</summary>
        internal (HashSet<int> kept, List<HashSet<int>> gone) NextLetsGo()
        {
            List<Sections.Cut> cuts = Built.Stages[State.NextStage].Where(part => Has(part) && Built.Parts[part].Spec.Kind == PartKind.Decoupler).SelectMany(CutsAt).ToList();
            HashSet<int> kept = Joined(State.Attached[Built.Last] || cuts.Count == 0 ? Built.Last : cuts[0].Above, cuts);
            var gone = new List<HashSet<int>>();
            foreach (int start in cuts.SelectMany(cut => new[] { cut.Below, cut.Above }))
                if (!kept.Contains(start) && !gone.Any(piece => piece.Contains(start))) gone.Add(Joined(start, cuts));
            return (kept, gone);
        }

        /// <summary>The next stage only opens fairings.</summary>
        internal bool NextOnlyOpens => Built.Stages[State.NextStage].All(part => Built.Parts[part].Spec.Engine == null && Built.Parts[part].Spec.Kind != PartKind.Decoupler);
        /// <summary>The next stage lights an engine inside a hot staging ring.</summary>
        internal bool NextIsHot => Built.Stages[State.NextStage].Any(part => Has(part) && Built.Parts[part].Spec.Kind == PartKind.Decoupler && LightsIn(part, Built.Stages[State.NextStage]));
        /// <summary>It's a booster with everything it takes to come home, except maybe the propellant.</summary>
        internal bool MadeToLand => Guided && HasEngines && (Legs != null || Pins != null);
        internal bool HasEngines => _now.Motors.Length > 0;
        /// <summary>An engine that's been told to light has something to burn.</summary>
        internal bool CanPush() => AnyCanBurn;
        /// <summary>There's an engine in some sections with something to burn, now or once it's its turn.</summary>
        internal bool CanPush(HashSet<int> sections) => _now.Motors.Any(motor => sections.Contains(Built.Sections.Of(Built.Parts[motor.Part])) && State.Propellant[motor.Tank] > 0);

        /// <summary>How full the tanks of some sections are.</summary>
        internal double ShareLeft(HashSet<int> sections)
        {
            double left = 0, full = 0;
            for (int i = 0; i < State.Propellant.Length; i++)
            {
                if (!sections.Contains(Built.SectionOf(i))) continue;
                left += State.Propellant[i];
                full += Built.FullTank(i);
            }
            return full > 0 ? left / full : 0;
        }

        /// <summary>Whether some sections could land by themselves if they were let go now.</summary>
        internal bool CouldComeHome(HashSet<int> sections)
        {
            FlightState its = State.Copy();
            for (int i = 0; i < its.Attached.Length; i++) its.Attached[i] = sections.Contains(i);
            var piece = new BuiltFlight(Built, Body, its);
            return piece.CanLand || piece.CanBeCaught;
        }

        private HashSet<int> CanBurnNow() => new HashSet<int>(_now.Motors.Where(motor => CanBurn(motor)).Select(motor => motor.Part));

        /// <summary>Pushes something out of the cargo bay, and gets pushed back.</summary>
        /// <param name="at">Its center of mass, on the rocket.</param>
        /// <param name="away">How fast it leaves, seen from the rocket and in its axes.</param>
        /// <returns>Where it is then, how fast it goes and how it turns, in world axes.</returns>
        internal (Vec3d position, Vec3d velocity, Vec3d spin) Unload(int item, Vec3d at, Vec3d away)
        {
            double its = SatelliteSpec.Of(CargoHold.Load[item].Kind).Mass;
            Vec3d before = Mass.Balance, arm = at - before;
            Vec3d position = State.Position + State.Attitude.Rotate(arm), velocity = State.Velocity + State.Attitude.Rotate(Vec3d.Cross(State.TurnRate, arm)), spin = State.Attitude.Rotate(State.TurnRate);
            State.Unloaded[item] = true;
            _now = new BuiltPiece(Built, State);
            MoveCenter(before);
            Vec3d push = away * (its * Mass.Mass / (its + Mass.Mass));
            Knock(at, -push);
            return (position, velocity + State.Attitude.Rotate(push / its), spin);
        }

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
            List<Sections.Cut> cuts = CutsAt(decoupler).ToList();
            if (cuts.Count == 0) return;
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
                its.LetsGoAt = its.LightsAt = double.PositiveInfinity;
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
    }
}
