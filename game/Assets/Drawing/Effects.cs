using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>Smoke, the launch pad's deluge and camera shake for one view. Hand it to a <see cref="FlightView"/>, which runs it.</summary>
    public sealed class Effects
    {
        /// <summary>In degrees: engines at full power, the hardest wind a booster falls through, and kicks.</summary>
        private const double EngineShake = 0.16, WindShake = 0.1, IgnitionKick = 0.2, PartingKick = 0.3, LandingKick = 0.35, ChuteKick = 0.3, BlastKick = 2.4;
        private const double HardWind = 22_000;
        /// <summary>In widths of the fireball: lower than this it spreads over the ground, and from this far away it shakes half as hard.</summary>
        private const double OnTheGround = 0.4, FeltFrom = 1.5;
        /// <summary>The share of the propellant that's still in the pieces of something that broke up lower than this, in meters.</summary>
        private const double StillBurns = 0.06, LowBreak = 6_000;
        /// <summary>Shaking is half as strong this many meters away.</summary>
        private const double HalfAway = 60;

        private readonly CelestialBody _body;
        private readonly Smoke _smoke;
        private readonly SmokeModel _model;
        private readonly Wreckage _wreckage;
        /// <summary>The second is for what comes down after a blast in the air, or for another rocket.</summary>
        private readonly Blast[] _blasts;
        private int _nextBlast;
        private double _fuelInPieces;
        private readonly CameraShake _shake = new CameraShake();
        public readonly Deluge Deluge = new Deluge();

        public Effects(CelestialBody body, int rockets, Paints paints)
        {
            _body = body;
            _smoke = new Smoke(body, rockets);
            _model = new SmokeModel(_smoke, body, paints);
            _wreckage = new Wreckage(body, _smoke, paints);
            _blasts = new[] { new Blast(body, paints), new Blast(body, paints) };
        }

        public Quatd Shake => _shake.Turn;
        /// <summary>Makes the camera shake more or less. 1 is normal, 0 is not at all.</summary>
        public double ShakeStrength = 1;

        public void Clear()
        {
            _smoke.Clear();
            _wreckage.Clear();
            foreach (Blast blast in _blasts) blast.Clear();
            _shake.Clear();
            Deluge.Clear();
        }

        /// <summary>There's a fireball, which has to know how far away everything is.</summary>
        public bool Burning => _blasts[0].Going || _blasts[1].Going;

        /// <summary>1 beside the camera, half at 60 m, and next to nothing from a few hundred.</summary>
        public static double Near(FlightView view, int rocket) => Near(view, view.NowOf(rocket).Base);

        public static double Near(FlightView view, Vec3d place)
        {
            double away = (place - view.Chase.Position).Length / HalfAway;
            return 1 / (1 + away * away);
        }

        /// <param name="counting">In the last seconds before a launch, when the water is already on.</param>
        public void Advance(FlightView view, double seconds, bool counting)
        {
            _smoke.Advance(seconds);
            _wreckage.Advance(seconds);
            foreach (Blast blast in _blasts) if (blast.Going) blast.Advance(seconds, -RenderSettings.sun.transform.forward, Turned(blast.At, view.Now.Time));
            double rumble = 0;
            Vec3d pad = view.StartedFrom.Middle(_body, view.Now.Time);
            bool water = counting;
            for (int i = 0; i < view.Rockets.Count; i++)
            {
                if (!(view.FlightOf(i) is Flight.Flight flight)) continue;
                Exhaust exhaust = Exhaust.Of(flight, view.NowOf(i));
                water |= Deluge.Needs(exhaust, pad);
                _smoke.Burn(i, exhaust, view.NowOf(i).Time, seconds, Deluge.OverHole(exhaust, view.StartedFrom, pad) ? view.StartedFrom : null, Deluge.Falling);
                double wind = flight.State.Phase == FlightPhase.Flying ? Math.Min(flight.Read().DynamicPressure / HardWind, 1) : 0;
                rumble += Near(view, i) * (exhaust.Power * EngineShake * (0.3 + 0.7 * exhaust.Air) + wind * WindShake);
            }
            Deluge.Advance(water, seconds);
            if (Deluge.Landing) _smoke.Splash(view.StartedFrom, seconds);
            foreach (var (rocket, what) in view.News)
            {
                if (what.Kind == FlightEventKind.Exploded) Explode(view, rocket);
                if (what.Kind == FlightEventKind.WreckDown) ComeDown(view, rocket);
                if (what.Kind == FlightEventKind.Landed && view.FlightOf(rocket) is { } fell && fell.State.AfloatSince <= what.Time)
                    _smoke.Plunge(view.NowOf(rocket).PointAt(new Vec3d(0, fell.Rocket.Stages[fell.State.Stage].Bottom, 0)), view.Rockets[rocket].Widest(fell) / 2, view.NowOf(rocket).Time);
                _shake.Kick(Near(view, rocket) * Kick(what.Kind) * ShakeStrength);
            }
            _shake.Advance(rumble * ShakeStrength, seconds);
        }

        public void Draw(Vec3d camera, double time)
        {
            _model.Draw(camera, time);
            Quatd ground = _smoke.Ground(time);
            Vec3d eye = ground.InverseRotate(camera);
            _wreckage.Draw(eye, ToUnity.Rotation(ground));
            foreach (Blast blast in _blasts) blast.Draw(ToUnity.Position(ground.Rotate(blast.At), camera), Turned(blast.At, time));
        }

        private Quaternion Turned(Vec3d at, double time) => at.LengthSquared < 1 ? Quaternion.identity : ToUnity.Rotation(CelestialBody.Upright(_smoke.Ground(time).Rotate(at)));

        private void Explode(FlightView view, int rocket)
        {
            Flight.Flight flight = view.FlightOf(rocket)!;
            Placement now = view.NowOf(rocket);
            FlyingModel model = view.Rockets[rocket];
            Quatd ground = _smoke.Ground(now.Time);
            double middle = model.Middle(flight), wide = model.Widest(flight), tall = Math.Max(2 * (middle - flight.StandsAt), wide);
            Vec3d at = ground.InverseRotate(now.PointAt(new Vec3d(0, middle, 0))), nose = ground.InverseRotate(now.Attitude.Rotate(Vec3d.UnitY)), speed = ground.InverseRotate(flight.SurfaceVelocity);
            double height = _body.Altitude(at) - LaunchPad.GroundUnder(_body, at, 0), fuel = flight.PropellantLeft;
            var size = Fireball.Of(fuel, _body.Air.Density(_body.Altitude(at)));
            bool low = height < Math.Max(size.Width * OnTheGround, tall);
            // What hit the ground stops there.
            if (low) speed = speed.Without(CelestialBody.Up(at)) * 0.2;
            _fuelInPieces = _body.Altitude(at) < LowBreak ? fuel * StillBurns : 0;
            _wreckage.Throw(model.Root, ground.InverseRotate(now.Base), at, nose, tall, wide, speed, size.Width, ToUnity.Rotation(ground));
            Light(at - (low ? CelestialBody.Up(at) * height : Vec3d.Zero), size, nose * (tall / 2), speed, low);
            _shake.Kick(Felt(view, now.Base, size.Width) * BlastKick * ShakeStrength);
        }

        /// <summary>A piece of its heat shield flies off.</summary>
        internal void Shed(FlightView view, int rocket, HeatShield.Spot spot)
        {
            Placement now = view.NowOf(rocket);
            Quatd ground = _smoke.Ground(now.Time);
            Material? paint = null;
            foreach (MeshRenderer part in view.Rockets[rocket].Root.GetComponentsInChildren<MeshRenderer>(false))
                if (part.sharedMaterial != null && part.sharedMaterial.shader.name == "Space Race/Surface") { paint = part.sharedMaterial; break; }
            if (paint != null) _wreckage.Shed(paint, ground.InverseRotate(now.PointAt(spot.At)), ground.InverseRotate(now.Attitude.Rotate(spot.Out)), ground.InverseRotate(view.FlightOf(rocket)!.SurfaceVelocity), spot.Size);
        }

        /// <summary>The rest of something that broke up in the air hits the ground.</summary>
        private void ComeDown(FlightView view, int rocket)
        {
            Placement now = view.NowOf(rocket);
            // Its middle is what falls. The model's own zero can be far under that.
            Vec3d where = now.PointAt(new Vec3d(0, view.Rockets[rocket].Middle(view.FlightOf(rocket)!), 0)), at = _smoke.Ground(now.Time).InverseRotate(where);
            at -= CelestialBody.Up(at) * (_body.Altitude(at) - LaunchPad.GroundUnder(_body, at, 0));
            where = _smoke.Ground(now.Time).Rotate(at);
            bool sea = _body.SiteUnder(at, 0).InSea;
            if (sea) _smoke.Plunge(where, 6, now.Time);
            else _smoke.Burst(where, now.Time);
            if (_fuelInPieces > 0) Light(at, Fireball.Of(_fuelInPieces, _body.Air.Density(0)), Vec3d.Zero, Vec3d.Zero, true);
            _shake.Kick(Near(view, where) * LandingKick * ShakeStrength);
        }

        private void Light(Vec3d at, Fireball size, Vec3d along, Vec3d speed, bool low)
        {
            Vector3 lies = ToUnity.Vector(CelestialBody.Upright(at).InverseRotate(along));
            bool sea = low && _body.SiteUnder(at, 0).InSea;
            if (sea) _smoke.Plunge(at, size.Width * 0.2, 0);
            _blasts[_nextBlast].Start(at, size, _body.Air.Density(_body.Altitude(at)) / _body.Air.Density(0), lies, low ? Vec3d.Zero : speed, low, low && !sea && LaunchPad.GroundUnder(_body, at, 0) <= 0);
            _nextBlast = 1 - _nextBlast;
        }

        private static double Felt(FlightView view, Vec3d place, double wide)
        {
            double away = (place - view.Chase.Position).Length / (wide * FeltFrom);
            return 1 / (1 + away * away);
        }

        private static double Kick(FlightEventKind what) => what switch
        {
            FlightEventKind.Ignition => IgnitionKick,
            FlightEventKind.StageSeparation => PartingKick,
            FlightEventKind.Landed => LandingKick,
            FlightEventKind.DroguesOut or FlightEventKind.MainsOut => ChuteKick,
            FlightEventKind.Crashed => LandingKick,
            _ => 0,
        };
    }
}
