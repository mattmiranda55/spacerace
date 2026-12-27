using System;
using System.Collections.Generic;

namespace SpaceRace.Flight
{
    /// <summary>One engine seen from below, in meters across the rocket.</summary>
    public readonly struct Bell
    {
        public readonly double X, Z, Radius;
        /// <summary>Ready means it burns with the others when they're lit. Only some are for landing.</summary>
        public readonly bool Lit, Ready;

        private Bell(double x, double z, double radius, bool lit, bool ready)
        {
            X = x; Z = z; Radius = radius; Lit = lit; Ready = ready;
        }

        /// <summary>Puts in every engine of one part: one in the middle and the rest in a ring round it.</summary>
        internal static void Add(List<Bell> bells, EngineSpec spec, double diameter, double x, double z, bool lit, bool landing)
        {
            int ready = landing ? spec.LandingEngines : spec.Engines, ring = spec.Engines - 1;
            if (spec.Rings != null)
            {
                int i = 0;
                foreach (var (east, north) in Places(spec))
                {
                    bells.Add(new Bell(x + east, z + north, spec.Mouth, lit && i < ready, i < ready));
                    i++;
                }
                return;
            }
            double radius = ring == 0 ? diameter * 0.3 : diameter * 0.115;
            for (int i = 0; i < spec.Engines; i++)
            {
                double turn = i == 0 ? 0 : 2 * Math.PI * (i - 1) / ring, away = i == 0 ? 0 : diameter * 0.35;
                bells.Add(new Bell(x + away * Math.Sin(turn), z + away * Math.Cos(turn), radius, lit && i < ready, i < ready));
            }
        }

        /// <summary>Where each engine sits, for a part that says so itself.</summary>
        public static IEnumerable<(double x, double z)> Places(EngineSpec spec)
        {
            foreach (RingSpec ring in spec.Rings!)
                for (int i = 0; i < ring.Count; i++)
                {
                    double turn = ring.Turn * Constants.Degree + 2 * Math.PI * i / ring.Count;
                    yield return (ring.Out * Math.Cos(turn), ring.Out * Math.Sin(turn));
                }
        }
    }
}
