using System;
using SpaceRace.Flight;

namespace SpaceRace.Drawing
{
    /// <summary>Smoke, the launch pad's deluge and camera shake for one view. Hand it to a <see cref="FlightView"/>, which runs it.</summary>
    public sealed class Effects
    {
        /// <summary>In degrees: engines at full power, the hardest wind a booster falls through, and kicks.</summary>
        private const double EngineShake = 0.16, WindShake = 0.1, IgnitionKick = 0.2, PartingKick = 0.3, LandingKick = 0.35, ChuteKick = 0.3, CrashKick = 1.5;
        private const double HardWind = 22_000;
        /// <summary>Shaking is half as strong this many meters away.</summary>
        private const double HalfAway = 60;

        private readonly CelestialBody _body;
        private readonly Smoke _smoke;
        private readonly SmokeModel _model;
        private readonly CameraShake _shake = new CameraShake();
        public readonly Deluge Deluge = new Deluge();

        public Effects(CelestialBody body, int rockets, Paints paints)
        {
            _body = body;
            _smoke = new Smoke(body, rockets);
            _model = new SmokeModel(_smoke, body, paints);
        }

        public Quatd Shake => _shake.Turn;
        /// <summary>Makes the camera shake more or less. 1 is normal, 0 is not at all.</summary>
        public double ShakeStrength = 1;

        public void Clear()
        {
            _smoke.Clear();
            _shake.Clear();
            Deluge.Clear();
        }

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
                if (what.Kind == FlightEventKind.Crashed)
                {
                    double middle = view.Rockets[rocket].Middle(view.FlightOf(rocket)!);
                    _smoke.Burst(view.NowOf(rocket).PointAt(new Vec3d(0, middle, 0)), view.NowOf(rocket).Time);
                }
                if (what.Kind == FlightEventKind.Landed && view.FlightOf(rocket) is { } fell && fell.State.AfloatSince <= what.Time)
                    _smoke.Plunge(view.NowOf(rocket).PointAt(new Vec3d(0, fell.Rocket.Stages[fell.State.Stage].Bottom, 0)), view.Rockets[rocket].Widest(fell) / 2, view.NowOf(rocket).Time);
                _shake.Kick(Near(view, rocket) * Kick(what.Kind) * ShakeStrength);
            }
            _shake.Advance(rumble * ShakeStrength, seconds);
        }

        public void Draw(Vec3d camera, double time) => _model.Draw(camera, time);

        private static double Kick(FlightEventKind what) => what switch
        {
            FlightEventKind.Ignition => IgnitionKick,
            FlightEventKind.StageSeparation => PartingKick,
            FlightEventKind.Landed => LandingKick,
            FlightEventKind.DroguesOut or FlightEventKind.MainsOut => ChuteKick,
            FlightEventKind.Crashed => CrashKick,
            _ => 0,
        };
    }
}
