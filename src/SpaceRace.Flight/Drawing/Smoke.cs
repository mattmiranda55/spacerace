using System;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Smoke from engines and crashes, and dust off the ground. Puffs hang in the air, which turns with the planet, so
    /// they're kept in the planet's own frame. Only for looks: nothing here changes a flight.
    /// </summary>
    public sealed class Smoke
    {
        public const int Most = 1200;
        /// <summary>Thinner air than this holds no smoke.</summary>
        public const double ThinnestAir = 0.01;
        private const double TrailEvery = 1 / 90.0, DustEvery = 1 / 150.0;
        /// <summary>How far down a full-power exhaust still lifts dust, and how long its flame is.</summary>
        private const double DustReach = 40, FlameLength = 12;
        private const double WindSpeed = 2, Rise = 1;

        public struct Puff
        {
            /// <summary>Where it is, turning with the planet.</summary>
            public Vec3d At;
            /// <summary>Speed it was thrown with, which the air soon stops, and the wind, which goes on.</summary>
            internal Vec3d Thrown, Wind;
            internal double Slowing, Age, Life, FirstSize, Growth, Thickness, FirstHeat, Cooling;
            public bool Dust;
            /// <summary>From 0 to 1, so no two look the same.</summary>
            public double Seed;

            /// <summary>Meters across.</summary>
            public double Size => FirstSize + Growth * Math.Pow(Age, 0.6);
            public double Opacity => Thickness * Math.Min(Age / 0.04, 1) * (1 - Age / Life);
            /// <summary>1 glows like the flame, 0 is only smoke.</summary>
            public double Heat => FirstHeat * Math.Exp(-Age / Cooling);
        }

        /// <summary>What's left over from the last frame of each rocket's trail.</summary>
        private struct Trail
        {
            public bool Going;
            public Vec3d Last;
            public double TrailDue, DustDue;
        }

        private readonly CelestialBody _body;
        private readonly Trail[] _trails;
        private readonly Random _random = new Random(1);

        /// <summary>The first <see cref="Count"/> are in the air, oldest first.</summary>
        public readonly Puff[] Puffs = new Puff[Most];
        public int Count { get; private set; }

        public Smoke(CelestialBody body, int rockets)
        {
            _body = body;
            _trails = new Trail[rockets];
        }

        /// <summary>Turns the planet's own frame into the world's.</summary>
        public Quatd Ground(double time) => Quatd.FromAxisAngle(Vec3d.UnitZ, _body.SpinRate * time);

        public void Clear()
        {
            Count = 0;
            Array.Clear(_trails, 0, _trails.Length);
        }

        public void Advance(double seconds)
        {
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                Puff puff = Puffs[i];
                puff.Age += seconds;
                if (puff.Age >= puff.Life) continue;
                puff.At += puff.Thrown * (puff.Slowing * (1 - Math.Exp(-seconds / puff.Slowing))) + puff.Wind * seconds;
                puff.Thrown *= Math.Exp(-seconds / puff.Slowing);
                double low = puff.Size * 0.25 - _body.Altitude(puff.At);
                if (low > 0) HitGround(ref puff, low);
                Puffs[kept++] = puff;
            }
            Count = kept;
        }

        /// <summary>What was going down goes sideways instead.</summary>
        private static void HitGround(ref Puff puff, double low)
        {
            Vec3d up = CelestialBody.Up(puff.At);
            puff.At += up * low;
            double falling = -Vec3d.Dot(puff.Thrown, up);
            if (falling > 0) puff.Thrown += up * falling + Away(puff.At, puff.Seed * 2 * Math.PI) * falling;
        }

        private static Vec3d Away(Vec3d from, double turn) =>
            CelestialBody.East(from) * Math.Cos(turn) + CelestialBody.North(from) * Math.Sin(turn);

        /// <summary>Adds what a rocket's engines made since the last frame, spread along the way it came.</summary>
        public void Burn(int rocket, Exhaust exhaust, double time, double seconds)
        {
            ref Trail trail = ref _trails[rocket];
            Quatd ground = Ground(time);
            Vec3d nozzle = ground.InverseRotate(exhaust.Nozzle);
            Vec3d from = trail.Going ? trail.Last : nozzle;
            trail.Last = nozzle;
            trail.Going = exhaust.Lit > 0 && exhaust.Air > ThinnestAir;
            if (!trail.Going || seconds <= 0) return;

            Vec3d down = ground.InverseRotate(exhaust.Down);
            double apart = (nozzle - from).Length / seconds * TrailEvery;
            for (trail.TrailDue += seconds; trail.TrailDue >= TrailEvery; trail.TrailDue -= TrailEvery)
            {
                Vec3d at = nozzle + (from - nozzle) * Math.Min(trail.TrailDue / seconds, 1);
                double reach = Math.Min(FlameLength * exhaust.Power, Math.Max(exhaust.Height, 0));
                Add(new Puff
                {
                    At = at + down * reach + Scatter(0.4), Thrown = down * 25 + Scatter(3), Slowing = 0.6, Life = Between(2.5, 5),
                    // Wide enough to close the gaps when the rocket is fast.
                    FirstSize = Math.Max(3.5 * exhaust.Power, apart * 2.5), Growth = 4 * (3 - 2 * exhaust.Air) * exhaust.Power,
                    Age = Math.Min(trail.TrailDue, seconds), Thickness = 0.4 * Math.Min(exhaust.Air * 4, 1), FirstHeat = 0.8, Cooling = 0.15,
                });
            }

            double push = exhaust.Throttle * (1 - exhaust.Height / (DustReach * exhaust.Power));
            if (push <= 0) return;
            for (trail.DustDue += seconds * push; trail.DustDue >= DustEvery; trail.DustDue -= DustEvery)
            {
                Vec3d up = CelestialBody.Up(nozzle);
                Vec3d away = Away(nozzle, Between(0, 2 * Math.PI));
                Add(new Puff
                {
                    At = nozzle - up * exhaust.Height + away * Between(1, 3), Thrown = away * (Between(15, 45) * exhaust.Power) + up * Between(1, 4),
                    Slowing = 0.9, Life = Between(3, 6), FirstSize = 3, Growth = Between(5, 9) * exhaust.Power, Thickness = 0.32 * Math.Sqrt(push),
                    Dust = true, Cooling = 1,
                });
            }
        }

        /// <summary>The cloud from a crash.</summary>
        public void Burst(Vec3d where, double time)
        {
            Vec3d at = Ground(time).InverseRotate(where), up = CelestialBody.Up(at);
            for (int i = 0; i < 70; i++)
            {
                bool fire = i % 2 == 0;
                Add(new Puff
                {
                    At = at + Scatter(4), Thrown = Scatter(fire ? 12 : 20) + up * Between(4, 16), Slowing = 0.7, Life = Between(3, 8), FirstSize = 3,
                    Growth = Between(3, 5), Thickness = 0.6, FirstHeat = fire ? 1 : 0, Cooling = Between(0.3, 0.8), Dust = !fire,
                });
            }
        }

        private void Add(Puff puff)
        {
            if (Count == Most) return;
            puff.Seed = _random.NextDouble();
            puff.Wind = CelestialBody.East(puff.At) * WindSpeed + CelestialBody.Up(puff.At) * Rise;
            Puffs[Count++] = puff;
        }

        private double Between(double least, double most) => least + (most - least) * _random.NextDouble();
        private Vec3d Scatter(double most) => new Vec3d(Between(-most, most), Between(-most, most), Between(-most, most));
    }
}
