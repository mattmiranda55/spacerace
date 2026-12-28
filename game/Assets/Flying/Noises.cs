using System;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>Every sound in the game, worked out from random numbers instead of loaded from files.</summary>
    public static class Noises
    {
        private const int Rate = 44_100;
        /// <summary>The end of a loop fades into its start over this many seconds.</summary>
        private const double Seam = 0.5;

        /// <summary>A deep rumble under a rough roar that surges. Sharp, high crackle sounds like loose metal, so there's none.</summary>
        public static AudioClip Engine() => Loop("Engine", 6, random =>
        {
            var deep = new Band(35, 130);
            var roar = new Band(80, 260);
            var breath = new Band(300, 900);
            var swell = new Band(1, 6);
            double surge = 0, heard = 0;
            return () =>
            {
                double white = Next(random);
                if (random.NextDouble() < 14.0 / Rate) surge = 0.3 + 0.5 * random.NextDouble();
                surge *= 0.9996;
                // Eased in, because a sudden start clicks.
                heard += (surge - heard) * 0.004;
                double rough = 1 + Math.Clamp(swell.Pass(Next(random)) * 25, -0.3, 0.3) + heard;
                return (deep.Pass(white) * 5 + roar.Pass(white) * 3 + breath.Pass(white) * 0.3) * rough;
            };
        });

        /// <summary>Air rushing past.</summary>
        public static AudioClip Wind() => Loop("Wind", 6, random =>
        {
            var low = new Band(200, 700);
            var high = new Band(800, 2_500);
            var gust = new Band(0.3, 1.5);
            return () =>
            {
                double white = Next(random), blow = 1 + Math.Clamp(gust.Pass(Next(random)) * 60, -0.5, 0.5);
                return (low.Pass(white) * 2 + high.Pass(white) * 0.6) * blow;
            };
        });

        /// <summary>The deluge hitting the pad.</summary>
        public static AudioClip Water() => Loop("Water", 6, random =>
        {
            var body = new Band(250, 900);
            var hiss = new Band(1_200, 4_500);
            return () =>
            {
                double white = Next(random);
                return body.Pass(white) * 1.6 + hiss.Pass(white) * 0.9;
            };
        });

        /// <summary>The turns per minute that <see cref="Motor"/> is recorded at.</summary>
        public const double MotorRevs = 3_000;

        /// <summary>A small three-cylinder engine. It fires three times every two turns, and no two cylinders are quite alike.</summary>
        public static AudioClip Motor() => Loop("Motor", 4, random =>
        {
            var breath = new Band(250, 1_400);
            var rattle = new Band(1_800, 4_500);
            return () =>
            {
                double white = Next(random);
                return breath.Pass(white) * 0.5 + rattle.Pass(white) * 0.12;
            };
        }, t =>
        {
            double fires = MotorRevs / 60 * 1.5, sum = 0;
            for (int i = 1; i <= 9; i++) sum += Math.Sin(2 * Math.PI * fires * i * t + i * i * 0.7) / Math.Pow(i, 0.85);
            return sum * 0.5 + 0.16 * Math.Sin(2 * Math.PI * fires / 3 * t) + 0.12 * Math.Sin(2 * Math.PI * fires * 2 / 3 * t + 1) + 0.1 * Math.Sin(2 * Math.PI * fires * 4 / 3 * t + 2);
        });

        /// <summary>Tyres rolling over the ground.</summary>
        public static AudioClip Tyres() => Loop("Tyres", 5, random =>
        {
            var hum = new Band(70, 320);
            var grit = new Band(600, 2_600);
            var uneven = new Band(2, 9);
            return () =>
            {
                double white = Next(random);
                return (hum.Pass(white) * 3 + grit.Pass(white) * 0.6) * (1 + Math.Clamp(uneven.Pass(Next(random)) * 20, -0.4, 0.4));
            };
        });

        /// <summary>A thin steel door falling shut.</summary>
        public static AudioClip Door() => Once("Door", 0.5, random =>
        {
            var tin = new Band(300, 1_600);
            return t => (Ring(t, 96, 0.05) * 1.2 + Ring(t, 241, 0.035) * 0.6 + tin.Pass(Next(random)) * 2 * Swell(t, 0.002, 0.03)) * Swell(t, 0.002, 1)
                + tin.Pass(Next(random)) * 0.8 * Swell(t - 0.035, 0.002, 0.02);
        });

        /// <summary>A lift's motor and the cables it pulls.</summary>
        public static AudioClip Hum() => Loop("Hum", 4, random =>
        {
            var rush = new Band(120, 700);
            return () => rush.Pass(Next(random)) * 0.8;
        }, t => 0.3 * Math.Sin(2 * Math.PI * 100 * t) + 0.2 * Math.Sin(2 * Math.PI * 150 * t + 1) + 0.09 * Math.Sin(2 * Math.PI * 300 * t + 2) + 0.05 * Math.Sin(2 * Math.PI * 450 * t));

        /// <summary>A lift's doors rolling on their rails until they meet.</summary>
        public static AudioClip Slide() => Once("Slide", 1.6, random =>
        {
            var roll = new Band(180, 900);
            var hiss = new Band(1_500, 4_000);
            return t =>
            {
                double white = Next(random), moves = Math.Min(t / 0.15, 1) * Math.Clamp((1.42 - t) / 0.2, 0, 1);
                return (roll.Pass(white) * 1.2 + hiss.Pass(white) * 0.25) * moves + (t > 1.36 ? 0.5 * Ring(t - 1.36, 140, 0.05) : 0);
            };
        });

        /// <summary>Two soft notes when the lift is there.</summary>
        public static AudioClip Chime() => Once("Chime", 1.8, random => t => Bell(t, 880) + (t > 0.32 ? Bell(t - 0.32, 698.5) : 0));

        private static double Bell(double t, double pitch) =>
            Math.Min(t / 0.004, 1) * (Ring(t, pitch, 0.4) + 0.3 * Ring(t, pitch * 2.76, 0.12) + 0.12 * Ring(t, pitch * 5.4, 0.05));

        /// <summary>Engines catching.</summary>
        public static AudioClip Whoosh() => Once("Whoosh", 1.2, random =>
        {
            var body = new Band(80, 1_200);
            return t => body.Pass(Next(random)) * Math.Min(t / 0.05, 1) * Math.Exp(-t / 0.3);
        });

        /// <summary>A stage letting go.</summary>
        public static AudioClip Clunk() => Once("Clunk", 0.7, random =>
        {
            var hiss = new Band(1_500, 6_000);
            return t => (Ring(t, 180, 0.06) + Ring(t, 431, 0.04) * 0.6 + Ring(t, 1_130, 0.02) * 0.4) + hiss.Pass(Next(random)) * 0.8 * Math.Exp(-t / 0.15);
        });

        /// <summary>Legs taking the weight.</summary>
        public static AudioClip Thump() => Once("Thump", 0.8, random =>
        {
            var gravel = new Band(200, 1_500);
            return t => Ring(t, 115, 0.1) + Ring(t, 230, 0.06) * 0.8 + gravel.Pass(Next(random)) * 2 * Math.Exp(-t / 0.08);
        });

        /// <summary>One footstep: sand hisses, concrete knocks and steel rings.</summary>
        public static AudioClip Step(Footing footing) => footing switch
        {
            Footing.Sand => Once("Step on sand", 0.3, random =>
            {
                var grains = new Band(500, 3_200);
                var press = new Band(90, 300);
                // The heel sinks in first, and then the sole pushes off.
                return t => grains.Pass(Next(random)) * (Swell(t, 0.02, 0.05) + 0.6 * Swell(t - 0.09, 0.03, 0.05)) + press.Pass(Next(random)) * 1.5 * Swell(t, 0.01, 0.05);
            }),
            Footing.Stone => Once("Step on concrete", 0.25, random =>
            {
                var grit = new Band(900, 4_000);
                var knock = new Band(120, 600);
                return t => knock.Pass(Next(random)) * 3 * Swell(t, 0.003, 0.022) + Ring(t, 95, 0.03) * 0.5 * Swell(t, 0.003, 0.05)
                    + grit.Pass(Next(random)) * (0.35 * Swell(t, 0.004, 0.02) + 0.3 * Swell(t - 0.07, 0.01, 0.025));
            }),
            _ => Once("Step on steel", 0.6, random =>
            {
                var knock = new Band(150, 900);
                return t => knock.Pass(Next(random)) * 2.5 * Swell(t, 0.002, 0.02)
                    + (Ring(t, 212, 0.09) * 0.35 + Ring(t, 387, 0.07) * 0.25 + Ring(t, 911, 0.04) * 0.12 + Ring(t, 1_640, 0.03) * 0.06) * Swell(t, 0.002, 1);
            }),
        };

        /// <summary>Comes up and dies away again. Nothing before 0.</summary>
        private static double Swell(double t, double rises, double lasts) => t <= 0 ? 0 : Math.Min(t / rises, 1) * Math.Exp(-t / lasts);

        public static AudioClip Boom() => Once("Boom", 3.5, random =>
        {
            var deep = new Band(30, 200);
            var debris = new Band(200, 2_500);
            return t => Math.Tanh((deep.Pass(Next(random)) * 9 * Math.Exp(-t / 0.7) + debris.Pass(Next(random)) * 3 * Math.Exp(-t / 0.35) + Ring(t, 48, 0.3)) * 1.5);
        });

        private static double Next(System.Random random) => random.NextDouble() * 2 - 1;
        private static double Ring(double t, double pitch, double lasts) => Math.Sin(2 * Math.PI * pitch * t) * Math.Exp(-t / lasts);

        /// <param name="tone">Something steady on top, which has to come round again after that many seconds.</param>
        private static AudioClip Loop(string name, double seconds, Func<System.Random, Func<double>> start, Func<double, double>? tone = null)
        {
            Func<double> next = start(new System.Random(1));
            int length = (int)(seconds * Rate), seam = (int)(Seam * Rate);
            for (int i = 0; i < Rate; i++) next();
            var samples = new double[length + seam];
            for (int i = 0; i < samples.Length; i++) samples[i] = next();
            // Square roots keep it as loud in the middle of the fade, since the two ends have nothing in common.
            for (int i = 0; i < seam; i++)
            {
                double part = i / (double)seam;
                samples[i] = samples[i] * Math.Sqrt(part) + samples[length + i] * Math.Sqrt(1 - part);
            }
            for (int i = 0; tone != null && i < length; i++) samples[i] += tone(i / (double)Rate);
            return Clip(name, samples, length);
        }

        private static AudioClip Once(string name, double seconds, Func<System.Random, Func<double, double>> start)
        {
            Func<double, double> at = start(new System.Random(1));
            var samples = new double[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++) samples[i] = at(i / (double)Rate) * Math.Min((samples.Length - i) / (0.05 * Rate), 1);
            return Clip(name, samples, samples.Length);
        }

        /// <summary>As loud as it goes without clipping.</summary>
        private static AudioClip Clip(string name, double[] samples, int length)
        {
            double loudest = 0;
            for (int i = 0; i < length; i++) loudest = Math.Max(loudest, Math.Abs(samples[i]));
            var data = new float[length];
            for (int i = 0; i < length; i++) data[i] = (float)(samples[i] / loudest * 0.95);
            var clip = AudioClip.Create(name, length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Lets through what's between two pitches, in hertz.</summary>
        private sealed class Band
        {
            private readonly double _low, _high;
            private double _smooth1, _smooth2, _slow1, _slow2;

            public Band(double from, double to)
            {
                _low = 1 - Math.Exp(-2 * Math.PI * from / Rate);
                _high = 1 - Math.Exp(-2 * Math.PI * to / Rate);
            }

            public double Pass(double sample)
            {
                _smooth1 += (sample - _smooth1) * _high;
                _smooth2 += (_smooth1 - _smooth2) * _high;
                _slow1 += (_smooth2 - _slow1) * _low;
                double above = _smooth2 - _slow1;
                _slow2 += (above - _slow2) * _low;
                return above - _slow2;
            }
        }
    }
}
