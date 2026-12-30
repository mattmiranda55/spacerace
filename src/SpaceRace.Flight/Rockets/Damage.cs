using System;

namespace SpaceRace.Flight
{
    /// <summary>How a rocket is lost: burned through on the way down, against something, or by falling over.</summary>
    public partial class Flight
    {
        /// <summary>What a tank's thin steel takes before it gives way, in J/m^2: 4 mm of it, warmed up by 1,000 degrees and shining some of that away.</summary>
        private const double SteelTakes = 20e6;
        /// <summary>A heat shield works fully up to this far from straight into the wind, and not at all past the second.</summary>
        private const double ShieldsUpTo = 55 * Constants.Degree, ShieldsNothing = 85 * Constants.Degree;
        /// <summary>A pointed nose is made for the air of a climb. Up to this far from straight into the wind the hull gets only this share of the heat, and its paint stays clean.</summary>
        private const double NoseTakes = 30 * Constants.Degree, PastTheNose = 0.3;
        /// <summary>One that comes down slower than this isn't smashed, in m/s. It falls over, if it's this many times as tall as it's wide.</summary>
        private const double SmashedFrom = 14, FallsOver = 1.6;
        /// <summary>Where it hits the ground on its way over.</summary>
        private const double Flat = 88 * Constants.Degree;
        /// <summary>Weight over drag area of what's left of one that broke up, in kg/m^2.</summary>
        private const double WreckWeight = 300;
        /// <summary>The share of its speed that's left after it flies into something.</summary>
        private const double StoppedTo = 0.25;
        /// <summary>The share of its propellant that's still in the pieces of something that broke up lower than this, in meters, and how much of its weight the biggest one is.</summary>
        private const double StillBurns = 0.06, LowBreak = 6_000, BiggestPiece = 0.12;

        /// <summary>How wide it is, without fins and legs.</summary>
        public virtual double Width
        {
            get
            {
                double widest = 0;
                foreach (Rocket.PlacedPart part in Rocket.Parts)
                    if (part.Stage >= _state.Stage && part.Offset == 0) widest = Math.Max(widest, part.Spec.Diameter);
                return widest;
            }
        }

        /// <summary>The height of its top, on the rocket.</summary>
        private protected virtual double Highest
        {
            get
            {
                double top = 0;
                foreach (Rocket.PlacedPart part in Rocket.Parts) top = Math.Max(top, part.Bottom + part.Spec.Length);
                return top;
            }
        }

        /// <summary>Everything in its tanks that can still blow up, in kilograms.</summary>
        public virtual double PropellantLeft
        {
            get
            {
                double left = 0;
                for (int i = _state.Stage; i < _state.Propellant.Length; i++) left += _state.Propellant[i];
                return left;
            }
        }

        /// <summary>What broke it in the air, or null.</summary>
        public string? Broke { get; private set; }

        /// <summary>Which way its heat shield faces, in its own axes. Null without one.</summary>
        private protected virtual Vec3d? Shield => HasShield ? -Vec3d.UnitY : (Vec3d?)null;
        /// <summary>What it has flown into, if anything.</summary>
        private protected virtual string? Hits => null;

        /// <summary>One of the places where a piece of its heat shield can fly off, or null without a shield or before it has burned.</summary>
        public HeatShield.Spot? WeakSpot(int which) =>
            Shield is Vec3d faces && _state.BurnMark != 0 ? HeatShield.Of(_state.BurnMark, which, faces, Width, StandsAt, Highest) : (HeatShield.Spot?)null;

        private void SoakUpHeat()
        {
            if (Altitude > Body.Air.Top || SurfaceVelocity.LengthSquared < Reentry.SafeSpeed * Reentry.SafeSpeed) return;
            Vec3d wind = _state.Attitude.InverseRotate(SurfaceVelocity).Normalized;
            double burns = Reentry.Of(this, Width).Burns, heat = burns * StepLength;
            if (heat <= 0) return;
            if (_state.BurnMark == 0) _state.BurnMark = Marks.Of(_state);
            if (Shield is Vec3d faces)
            {
                double low = StandsAt, high = Highest, width = Width;
                for (int i = 0; i < HeatShield.Weak; i++)
                    if (_state.Worn[i] < 1) _state.Worn[i] += HeatShield.Wear(HeatShield.Of(_state.BurnMark, i, faces, width, low, high), wind, burns) * StepLength;
            }
            if (Vec3d.Angle(Vec3d.UnitY, wind) < NoseTakes) heat *= PastTheNose;
            else
            {
                _state.Heated += heat;
                _state.HeatedFrom += wind * heat;
            }
            double off = Shield is Vec3d shield ? Vec3d.Angle(shield, wind) : Math.PI;
            _state.BurntThrough += heat / SteelTakes * Math.Clamp((off - ShieldsUpTo) / (ShieldsNothing - ShieldsUpTo), 0, 1);
            if (_state.BurntThrough >= 1) BreakUp("Burned up");
        }

        /// <summary>It comes apart in the air. The pieces fall on.</summary>
        private void BreakUp(string why, double keeps = 1)
        {
            _state.Velocity -= SurfaceVelocity * (1 - keeps);
            _state.EngineOn = false;
            Broke = why;
            _state.Phase = FlightPhase.Crashed;
            Record(FlightEventKind.Crashed, why);
            _state.Ruin = Ruin.Falls;
            _state.FuelInPieces = Altitude < LowBreak ? PropellantLeft * StillBurns : 0;
            Explode();
        }

        /// <summary>It ran into something in space.</summary>
        internal void Wreck(string how) => BreakUp(how);

        private void Explode()
        {
            _state.Exploded = true;
            _state.LostMark = Marks.Of(_state);
            Record(FlightEventKind.Exploded);
        }

        /// <summary>It came down too hard, or in a way it can't stand.</summary>
        private void Crash(string how)
        {
            _state.Phase = FlightPhase.Crashed;
            Record(FlightEventKind.Crashed, how);
            MassProperties mass = Mass;
            double high = mass.Balance.Y - StandsAt;
            if (Touch.down > SmashedFrom || Touch.drift > SmashedFrom || Touch.tilt > Math.PI / 4 || high * 2 < Width * FallsOver)
            {
                Dig(mass.Mass, PropellantLeft, Highest - StandsAt, PointAt(StandsAt));
                Explode();
                return;
            }
            GroundSite under = Body.SiteUnder(PointAt(StandsAt), _state.Time);
            _state.Spot = new GroundSite(under.Latitude, under.Longitude, LaunchPad.GroundUnder(Body, PointAt(StandsAt), _state.Time));
            Quatd level = CelestialBody.Upright(_state.Position).Inverse;
            Vec3d nose = level.Rotate(Nose), slides = level.Rotate(SurfaceVelocity).Without(Vec3d.UnitY);
            // Its feet stop and the rest goes on, so it starts to turn over them.
            Vec3d turns = Vec3d.Cross(Vec3d.UnitY, slides) * (mass.Mass * high / AboutItsFoot(mass, high)), leans = Vec3d.Cross(Vec3d.UnitY, nose);
            Vec3d over = leans + turns;
            over = over.LengthSquared > 1e-8 ? over.Normalized : Vec3d.UnitX;
            Vec3d side = Quatd.Between(nose, Vec3d.UnitY).Rotate(level.Rotate(_state.Attitude.Rotate(Vec3d.UnitX)));
            _state.Heading = Math.Atan2(-side.Z, side.X);
            _state.Lean = over * Math.Max(Vec3d.Dot(leans, over), 1 * Constants.Degree);
            _state.TopplesAt = Math.Max(Vec3d.Dot(turns, over), 0.03);
            _state.Ruin = Ruin.Topples;
        }

        /// <summary>Works out the hole it leaves. The sea closes again, and the raised pad is too thick.</summary>
        private void Dig(double mass, double propellant, double length, Vec3d where)
        {
            if (Body.SiteUnder(where, _state.Time).InSea) return;
            Quatd ground = Body.Turned(_state.Time);
            Vec3d at = ground.InverseRotate(where);
            at -= CelestialBody.Up(at) * Body.Altitude(at);
            if (LaunchPad.AtRaised(at)) return;
            _state.Crater = Crater.Of(new Crater.Hit(mass, propellant, Width, length, ground.InverseRotate(SurfaceVelocity), ground.InverseRotate(Nose)), at, Body.Gravity(_state.Position).Length, Marks.Of(_state));
        }

        private static double AboutItsFoot(MassProperties mass, double high) => mass.Inertia.XX + mass.Mass * high * high;

        /// <summary>One more step for one that's lost.</summary>
        private void GoOnBreaking()
        {
            if (_state.Ruin == Ruin.None) return;
            _state.Time += StepLength;
            if (_state.Ruin == Ruin.Topples) Topple();
            else Fall();
        }

        /// <summary>A tall thing tips the way a falling tree does: slowly, and then all at once.</summary>
        private void Topple()
        {
            MassProperties mass = Mass;
            double high = mass.Balance.Y - StandsAt, angle = _state.Lean.Length;
            _state.TopplesAt += mass.Mass * Body.Gravity(_state.Position).Length * high * Math.Sin(angle) / AboutItsFoot(mass, high) * StepLength;
            angle = Math.Min(angle + _state.TopplesAt * StepLength, Flat);
            _state.Lean = _state.Lean.Normalized * angle;
            StandOnGround();
            if (angle < Flat) return;
            _state.Ruin = Ruin.None;
            // The ground stops it, but it was still going round its foot.
            _state.Velocity += CelestialBody.Up(_state.Position) * (-_state.TopplesAt * high * 0.5);
            Dig(mass.Mass, PropellantLeft, Highest - StandsAt, _state.Position);
            Explode();
        }

        private void Fall()
        {
            Vec3d wind = SurfaceVelocity;
            double density = Body.Air.Density(Altitude);
            // The drag is taken from the speed it ends with, so thick air can't throw it back.
            Vec3d slowed = wind / (1 + wind.Length * density / (2 * WreckWeight) * StepLength);
            _state.Velocity += slowed - wind + Body.Gravity(_state.Position) * StepLength;
            _state.Position += _state.Velocity * StepLength;
            double low = Altitude - LaunchPad.GroundUnder(Body, _state.Position, _state.Time);
            if (low > 0) return;
            _state.Position -= CelestialBody.Up(_state.Position) * low;
            _state.Ruin = Ruin.None;
            Dig(Mass.Mass * BiggestPiece + _state.FuelInPieces, _state.FuelInPieces, Width, _state.Position);
            Record(FlightEventKind.WreckDown);
        }
    }
}
