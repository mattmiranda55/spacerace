using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>The pieces a rocket comes apart into. A decoupler stays with what's below it, or with what it's stuck to if it goes on a side.</summary>
    public sealed class Sections
    {
        public sealed class Cut
        {
            public readonly CraftPart Decoupler;
            public readonly int Below, Above;

            public Cut(CraftPart decoupler, int below, int above) { Decoupler = decoupler; Below = below; Above = above; }
        }

        private readonly Dictionary<int, int> _of = new Dictionary<int, int>();

        /// <summary>From the start of the rocket outward, so one side of each cut has already come up.</summary>
        public readonly List<Cut> Cuts = new List<Cut>();
        public int Count { get; private set; }

        public int Of(CraftPart part) => _of[part.Id];

        public Sections(IReadOnlyList<CraftPart> rocket)
        {
            var parts = rocket.ToDictionary(part => part.Id);
            foreach (CraftPart part in rocket)
            {
                if (part.Id == rocket[0].Id)
                {
                    _of[part.Id] = Count++;
                    continue;
                }
                CraftPart holder = parts[part.On!.Value];
                int held = _of[holder.Id];
                if (StandsOn(part, holder)) Cuts.Add(new Cut(holder, held, _of[part.Id] = Count++));
                else if (StandsOn(holder, part)) Cuts.Add(new Cut(part, _of[part.Id] = Count++, held));
                else _of[part.Id] = held;
            }
        }

        private static bool StandsOn(CraftPart part, CraftPart decoupler)
        {
            if (decoupler.Spec.Kind != PartKind.Decoupler || part.OnSide) return false;
            PartEnd split = decoupler.Split;
            Vec3d away = part.Middle - split.At;
            return Vec3d.Dot(away, split.Way) > 0 && (decoupler.Spec.Sideways || away.Without(split.Way).Length < decoupler.Spec.Diameter / 2);
        }

        /// <summary>The last piece flying: the one with the highest part.</summary>
        public int Last(IReadOnlyList<CraftPart> rocket) =>
            Of(rocket.OrderByDescending(part => Math.Max(part.Pose.At.Y, part.Pose.Point(new Vec3d(0, part.Spec.Length, 0)).Y)).First());

        /// <summary>How many cuts each piece is from the last one flying.</summary>
        public int[] CutsFromLast(IReadOnlyList<CraftPart> rocket)
        {
            var away = Enumerable.Repeat(-1, Count).ToArray();
            var next = new Queue<int>();
            next.Enqueue(Last(rocket));
            away[next.Peek()] = 0;
            while (next.Count > 0)
            {
                int here = next.Dequeue();
                foreach (Cut cut in Cuts.Where(cut => cut.Below == here || cut.Above == here))
                {
                    int there = cut.Below == here ? cut.Above : cut.Below;
                    if (away[there] >= 0) continue;
                    away[there] = away[here] + 1;
                    next.Enqueue(there);
                }
            }
            return away;
        }
    }
}
