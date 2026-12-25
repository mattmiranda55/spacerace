using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>A part that does something when its stage goes, with the copies symmetry placed.</summary>
    public sealed class StageItem
    {
        public readonly IReadOnlyList<CraftPart> Parts;
        public PartSpec Spec => Parts[0].Spec;
        /// <summary>The stage the player gave it, or 0.</summary>
        public int Fixed => Parts.Max(part => part.Stage);

        public StageItem(IReadOnlyList<CraftPart> parts) { Parts = parts; }
    }

    /// <summary>
    /// What lights, splits and opens, and in which order. It's worked out from the rocket until the player moves
    /// something. After that, new parts join the stage they'd share, or get one of their own.
    /// </summary>
    public sealed class Staging
    {
        public readonly Sections Sections;
        /// <summary>The first one goes first.</summary>
        public readonly IReadOnlyList<IReadOnlyList<StageItem>> Stages;

        public Staging(Craft craft)
        {
            IReadOnlyList<CraftPart> rocket = craft.Rocket;
            Sections = new Sections(rocket);
            List<List<StageItem>> own = rocket.Count == 0 ? new List<List<StageItem>>() : WorkedOut(rocket);
            Stages = own.Any(stage => stage.Any(item => item.Fixed > 0)) ? AsThePlayerSet(own) : own;
        }

        private List<List<StageItem>> WorkedOut(IReadOnlyList<CraftPart> rocket)
        {
            int[] away = Sections.CutsFromLast(rocket);
            var splits = Sections.Cuts.GroupBy(cut => cut.Decoupler.Id).ToDictionary(cuts => cuts.Key, cuts => cuts.Min(cut => Math.Min(away[cut.Below], away[cut.Above])));
            List<StageItem> items = rocket.Where(part => part.Spec.Engine != null || part.Spec.Shell != null && part.Spec.Shell.Jaws == null || splits.ContainsKey(part.Id))
                .GroupBy(part => (part.Set == 0 ? -part.Id : part.Set, part.Spec)).Select(same => new StageItem(same.ToList())).ToList();
            var stages = new List<List<StageItem>>();
            for (int left = away.Max(); left >= 0; left--)
            {
                stages.Add(items.Where(item => splits.TryGetValue(item.Parts[0].Id, out int split) && split == left)
                    .Concat(items.Where(item => item.Spec.Engine != null && away[Sections.Of(item.Parts[0])] == left)).ToList());
                stages.Add(items.Where(item => item.Spec.Shell != null && item.Spec.Shell.Jaws == null && away[Sections.Of(item.Parts[0])] == left).ToList());
            }
            stages.RemoveAll(stage => stage.Count == 0);
            return stages;
        }

        private static List<List<StageItem>> AsThePlayerSet(List<List<StageItem>> own)
        {
            var placed = new List<(int stage, int after, StageItem item)>();
            int last = 0;
            for (int i = 0; i < own.Count; i++)
            {
                int shared = own[i].Max(item => item.Fixed);
                foreach (StageItem item in own[i]) placed.Add(item.Fixed > 0 ? (item.Fixed, 0, item) : shared > 0 ? (shared, 0, item) : (last, i + 1, item));
                last = Math.Max(last, shared);
            }
            return placed.GroupBy(entry => (entry.stage, entry.after)).OrderBy(stage => stage.Key).Select(stage => stage.Select(entry => entry.item).ToList()).ToList();
        }

        private List<List<StageItem>> Copy() => Stages.Select(stage => stage.ToList()).ToList();

        /// <summary>The stages with one part, and its copies, moved into another stage.</summary>
        public List<List<StageItem>> WithItemIn(StageItem item, int stage)
        {
            List<List<StageItem>> stages = Copy();
            foreach (List<StageItem> old in stages) old.Remove(item);
            stages[stage].Add(item);
            return stages;
        }

        /// <summary>The stages with one part, and its copies, in a new stage.</summary>
        /// <param name="before">The stage it goes right before. The number of stages puts it last.</param>
        public List<List<StageItem>> WithItemAlone(StageItem item, int before)
        {
            List<List<StageItem>> stages = Copy();
            foreach (List<StageItem> old in stages) old.Remove(item);
            stages.Insert(before, new List<StageItem> { item });
            return stages;
        }

        public List<List<StageItem>> WithStageMoved(int stage, int before)
        {
            List<List<StageItem>> stages = Copy();
            List<StageItem> moved = stages[stage];
            stages.RemoveAt(stage);
            stages.Insert(before > stage ? before - 1 : before, moved);
            return stages;
        }

        public List<List<StageItem>> WithSwapped(int one, int other)
        {
            List<List<StageItem>> stages = Copy();
            (stages[one], stages[other]) = (stages[other], stages[one]);
            return stages;
        }
    }
}
