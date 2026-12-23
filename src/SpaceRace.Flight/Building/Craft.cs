using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>One part in the workshop. It never changes: moving a part puts a new one in its place.</summary>
    public sealed class CraftPart
    {
        public readonly int Id;
        public readonly PartSpec Spec;
        /// <summary>The part it's stuck to, or null when nothing holds it.</summary>
        public readonly int? On;
        public readonly Pose Pose;
        /// <summary>How the player turned it, before it was lined up with what it's stuck to.</summary>
        public readonly Quatd Twist;
        /// <summary>Parts placed together by symmetry share a number. 0 is on its own.</summary>
        public readonly int Set;
        /// <summary>The stage the player gave it. 0 lets the rocket decide.</summary>
        public readonly int Stage;

        public CraftPart(int id, PartSpec spec, int? on, Pose pose, Quatd twist, int set, int stage = 0)
        {
            Id = id; Spec = spec; On = on; Pose = pose; Twist = twist; Set = set; Stage = stage;
        }

        public CraftPart With(Pose pose) => new CraftPart(Id, Spec, On, pose, Twist, Set, Stage);
        public CraftPart With(Pose pose, Quatd twist) => new CraftPart(Id, Spec, On, pose, twist, Set, Stage);
        public CraftPart With(int id, int? on, int set) => new CraftPart(id, Spec, on, Pose, Twist, set, Stage);
        public CraftPart WithStage(int stage) => new CraftPart(Id, Spec, On, Pose, Twist, Set, stage);

        /// <summary>Goes on the side of something. Every other part also joins end to end.</summary>
        public bool OnSide => IsOnSide(Spec);
        public static bool IsOnSide(PartSpec spec) => spec.Kind == PartKind.Leg || spec.Kind == PartKind.Fin || spec.Kind == PartKind.Thrusters || spec.Sideways;
        public Vec3d Up => Pose.Turn.Rotate(Vec3d.UnitY);
        public Vec3d Middle => Pose.Point(new Vec3d(0, Spec.Length / 2, 0));

        /// <summary>Where a decoupler lets go, facing what it pushes away.</summary>
        public PartEnd Split
        {
            get
            {
                Vec3d front = Pose.Turn.Rotate(Fit.Front);
                return Spec.Sideways ? new PartEnd(Id, Middle + front * (Spec.Diameter / 2), front) : new PartEnd(Id, Pose.Point(new Vec3d(0, Spec.Length, 0)), Up);
            }
        }

        /// <summary>The ends another part can join.</summary>
        public IEnumerable<PartEnd> Ends
        {
            get
            {
                if (OnSide) yield break;
                yield return new PartEnd(Id, Pose.At, -Up);
                if (Spec.Kind != PartKind.Nose) yield return new PartEnd(Id, Pose.Point(new Vec3d(0, Spec.Length, 0)), Up);
            }
        }
    }

    /// <summary>An end of a part, facing out.</summary>
    public readonly struct PartEnd
    {
        public readonly int Part;
        public readonly Vec3d At, Way;

        public PartEnd(int part, Vec3d at, Vec3d way) { Part = part; At = at; Way = way; }

        public bool Meets(PartEnd other) => (At - other.At).LengthSquared < 1e-4 && Vec3d.Dot(Way, other.Way) < -0.999;
    }

    /// <summary>
    /// Everything standing in the workshop. Parts are stuck to each other as a tree, and the first part nothing holds is
    /// the start of the rocket. Other parts without a hold are loose, and aren't in the rocket.
    /// </summary>
    public sealed class Craft
    {
        private readonly List<CraftPart> _parts;

        public string Name;
        public IReadOnlyList<CraftPart> Parts => _parts;

        public Craft(string name, IEnumerable<CraftPart>? parts = null)
        {
            Name = name;
            _parts = parts == null ? new List<CraftPart>() : parts.ToList();
        }

        public Craft Copy() => new Craft(Name, _parts);

        public CraftPart Find(int id) => _parts.Single(part => part.Id == id);

        public IReadOnlyList<CraftPart> Rocket
        {
            get
            {
                CraftPart? start = _parts.FirstOrDefault(part => part.On == null);
                return start == null ? new List<CraftPart>() : Branch(start.Id);
            }
        }

        /// <summary>A part and everything it holds, the part itself first.</summary>
        public IReadOnlyList<CraftPart> Branch(int id)
        {
            var branch = new List<CraftPart> { Find(id) };
            for (int i = 0; i < branch.Count; i++) branch.AddRange(_parts.Where(part => part.On == branch[i].Id));
            return branch;
        }

        /// <summary>The part and the ones placed with it. How many share its own parent says what symmetry it was placed with.</summary>
        public IReadOnlyList<CraftPart> Together(CraftPart part) =>
            part.Set == 0 ? new List<CraftPart> { part } : _parts.Where(other => other.Set == part.Set).ToList();

        /// <summary>Ends with nothing joined to them.</summary>
        public IEnumerable<PartEnd> FreeEnds()
        {
            List<PartEnd> all = _parts.SelectMany(part => part.Ends).ToList();
            return all.Where(end => !all.Any(other => other.Part != end.Part && other.Meets(end)));
        }

        /// <summary>Takes a part off with everything it holds, and its symmetry copies too. Gives back the one that was picked.</summary>
        public IReadOnlyList<CraftPart> TakeOff(int id)
        {
            IReadOnlyList<CraftPart> picked = Branch(id);
            var gone = new HashSet<int>(Together(Find(id)).SelectMany(part => Branch(part.Id)).Select(part => part.Id));
            _parts.RemoveAll(part => gone.Contains(part.Id));
            return picked;
        }

        /// <summary>Moves a part and everything it holds. Its symmetry copies move to match.</summary>
        public void Move(int id, Pose to)
        {
            CraftPart moved = Find(id);
            Pose step = moved.Pose.Inverse * to;
            foreach (CraftPart part in Together(moved))
            {
                Pose shift = part.Pose * step * part.Pose.Inverse;
                foreach (CraftPart own in Branch(part.Id))
                    Replace(own.Id == part.Id ? own.With(shift * own.Pose, (own.Twist * step.Turn).Normalized) : own.With(shift * own.Pose));
            }
        }

        /// <summary>Fixes which stage each part goes in, the first one first. Empty stages are left out.</summary>
        public void Arrange(IEnumerable<IReadOnlyList<StageItem>> stages)
        {
            int number = 0;
            foreach (IReadOnlyList<StageItem> stage in stages.Where(stage => stage.Count > 0))
            {
                number++;
                foreach (CraftPart part in stage.SelectMany(item => item.Parts)) Replace(Find(part.Id).WithStage(number));
            }
        }

        /// <summary>Moves everything at once.</summary>
        public void Shift(Vec3d by)
        {
            for (int i = 0; i < _parts.Count; i++) _parts[i] = _parts[i].With(new Pose(_parts[i].Pose.At + by, _parts[i].Pose.Turn));
        }

        /// <summary>Adds a branch where a fit says, once for each copy. Gives back what was added.</summary>
        /// <param name="first">Puts it before every other part, so it starts the rocket.</param>
        public IReadOnlyList<CraftPart> Add(IReadOnlyList<CraftPart> branch, Fit fit, int copies, bool first = false)
        {
            int nextId = _parts.Select(part => part.Id).DefaultIfEmpty().Max() + 1, nextSet = _parts.Select(part => part.Set).DefaultIfEmpty().Max() + 1;
            IReadOnlyList<(int? on, Pose pose)> places = fit.Places(this, copies);
            var sets = new Dictionary<int, int>();
            var added = new List<CraftPart>();
            foreach ((int? on, Pose pose) in places)
            {
                var ids = new Dictionary<int, int>();
                Pose shift = pose * branch[0].Pose.Inverse;
                foreach (CraftPart part in branch)
                {
                    bool start = part.Id == branch[0].Id;
                    // A set that was split from its other half starts over, and a single part placed many times becomes one.
                    int key = start ? -1 : part.Set == 0 ? -2 - part.Id : part.Set;
                    bool many = places.Count > 1 || !start && part.Set != 0;
                    if (many && !sets.ContainsKey(key)) sets[key] = nextSet++;
                    ids[part.Id] = nextId;
                    CraftPart own = part.With(shift * part.Pose, start ? fit.Twist : part.Twist);
                    added.Add(own.With(nextId++, start ? on : ids[part.On!.Value], many ? sets[key] : 0));
                }
            }
            _parts.InsertRange(first ? 0 : _parts.Count, added);
            return added;
        }

        private void Replace(CraftPart part) => _parts[_parts.FindIndex(old => old.Id == part.Id)] = part;
    }
}
