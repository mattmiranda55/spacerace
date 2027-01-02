using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// Looks for a way to move a robot arm from some angles to others without touching anything. Two trees of angles that are clear grow toward each other until they meet,
    /// one from where the arm is and one from where it can end up (RRT-Connect, Kuffner and LaValle, 2000). The places to try come from Halton's series, so the same question always has the same answer.
    /// It works a little at a time, so the game doesn't wait for it.
    /// </summary>
    public sealed class ArmPlan
    {
        private sealed class Node
        {
            public readonly double[] Angles;
            public readonly Node? From;
            public Node(double[] angles, Node? from) { Angles = angles; From = from; }
        }

        /// <summary>How far a tree grows at a time, and how far apart the angles are that it checks, as the most any joint turns in radians.</summary>
        private const double Grows = 0.3, Checks = 0.06;
        private const int MostTries = 6_000, Shortcuts = 150;
        private static readonly int[] Primes = { 2, 3, 5, 7, 11, 13, 17 };

        private readonly Func<double[], bool> _clear;
        private List<Node> _here, _there;
        private bool _swapped;
        private int _tries, _shortcuts;
        private List<double[]>? _way;

        public ArmPlan(double[] from, IEnumerable<double[]> to, Func<double[], bool> clear)
        {
            _clear = clear;
            _here = new List<Node> { new Node(from, null) };
            _there = to.Select(angles => new Node(angles, null)).ToList();
            if (_there.Count == 0) Done = true;
            foreach (Node end in _there.OrderBy(end => Apart(from, end.Angles)))
                if (Straight(from, end.Angles)) { (_way, Done) = (new List<double[]> { from, end.Angles }, true); break; }
        }

        public bool Done { get; private set; }
        /// <summary>Angles to go through one after another, in straight lines. Null if it found no way.</summary>
        public IReadOnlyList<double[]>? Way => Done ? _way : null;

        /// <summary>The most any joint turns between two.</summary>
        public static double Apart(double[] a, double[] b)
        {
            double most = 0;
            for (int i = 0; i < a.Length; i++) most = Math.Max(most, Math.Abs(a[i] - b[i]));
            return most;
        }

        public static double[] Between(double[] a, double[] b, double part)
        {
            var c = new double[a.Length];
            for (int i = 0; i < a.Length; i++) c[i] = a[i] + (b[i] - a[i]) * part;
            return c;
        }

        /// <summary>A number from 0 to 1 that fills the gaps between the ones before it.</summary>
        private static double Halton(int index, int joint)
        {
            double part = 1, sum = 0;
            for (int i = index; i > 0; i /= Primes[joint]) sum += (part /= Primes[joint]) * (i % Primes[joint]);
            return sum;
        }

        public static double[] Try(int index)
        {
            var angles = new double[ArmJoints.Count];
            for (int i = 0; i < angles.Length; i++) angles[i] = (2 * Halton(index, i) - 1) * Math.PI;
            return angles;
        }

        private bool Straight(double[] a, double[] b)
        {
            int steps = (int)Math.Ceiling(Apart(a, b) / Checks);
            for (int i = 1; i <= steps; i++)
                if (!_clear(Between(a, b, (double)i / steps))) return false;
            return true;
        }

        /// <summary>Looks a bit longer.</summary>
        public void Look(int tries)
        {
            for (; tries > 0 && !Done; tries--)
            {
                if (_way != null) Shorten();
                else if (++_tries > MostTries) Done = true;
                else Grow();
            }
        }

        private void Grow()
        {
            Node? met = Toward(_here, Try(_tries), false);
            if (met != null && Toward(_there, met.Angles, true) is Node other && Apart(other.Angles, met.Angles) < 1e-9)
            {
                List<double[]> a = Back(met), b = Back(other);
                a.Reverse();
                a.AddRange(b.Skip(1));
                if (_swapped) a.Reverse();
                _way = a;
                return;
            }
            (_here, _there, _swapped) = (_there, _here, !_swapped);

            static List<double[]> Back(Node? node)
            {
                var way = new List<double[]>();
                for (; node != null; node = node.From) way.Add(node.Angles);
                return way;
            }
        }

        /// <summary>Grows the nearest branch of a tree toward some angles, once or as far as it goes. Null if it can't at all.</summary>
        private Node? Toward(List<Node> tree, double[] to, bool allTheWay)
        {
            Node from = tree[0];
            double nearest = double.PositiveInfinity;
            foreach (Node node in tree)
            {
                double apart = Apart(node.Angles, to);
                if (apart < nearest) (from, nearest) = (node, apart);
            }
            Node? last = null;
            do
            {
                double left = Apart(from.Angles, to);
                if (left < 1e-9) return from;
                double[] next = left <= Grows ? to : Between(from.Angles, to, Grows / left);
                if (!Straight(from.Angles, next)) break;
                tree.Add(from = last = new Node(next, from));
            }
            while (allTheWay);
            return last;
        }

        /// <summary>Cuts a corner, if what's in between is clear.</summary>
        private void Shorten()
        {
            if (_way!.Count < 3 || ++_shortcuts > Shortcuts) { Done = true; return; }
            double a = Halton(_shortcuts, 0) * (_way.Count - 1), b = Halton(_shortcuts, 1) * (_way.Count - 1);
            if (a > b) (a, b) = (b, a);
            int i = (int)a, k = (int)b;
            if (i == k) return;
            double[] from = Between(_way[i], _way[i + 1], a - i), to = Between(_way[k], _way[k + 1], b - k);
            if (!Straight(from, to)) return;
            _way = _way.Take(i + 1).Append(from).Append(to).Concat(_way.Skip(k + 1)).ToList();
        }
    }
}
