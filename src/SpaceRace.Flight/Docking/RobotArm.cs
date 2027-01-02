using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>
    /// A station's robot arm. One hand holds on to a post of the station and the other one works: it catches a new part by its post and brings it to a port, where the dock takes over.
    /// Or it takes hold of another post of the station, and then the first hand lets go. That's how it walks.
    /// </summary>
    public sealed class RobotArm
    {
        /// <summary>What a joint can turn with, in newton meters, as on the space station's Canadarm2.</summary>
        private const double Torque = 1_044;
        /// <summary>It never goes so fast that it would need more than this to stop, in meters at the hand.</summary>
        private const double StopsIn = 0.6;
        /// <summary>What's left of the part without its foot, in kg. Stretched out it's as hard to turn as a rod of that weight.</summary>
        private const double Weight = 1_200;
        /// <summary>A hand can close round a post from this near, in meters and radians.</summary>
        public const double Grabs = 0.1, GrabsTilted = 10 * Constants.Degree;
        /// <summary>It lines up this far away from a post or a port before it goes straight in, in meters, and goes in this fast, in m/s.</summary>
        private const double LinesUp = 0.8, GoesIn = 0.05;
        /// <summary>How long a hand takes to close or open, in seconds.</summary>
        private const double Closes = 4;
        /// <summary>How many angles it tries to get to a place, and how many that work it's happy with.</summary>
        private const int Tries = 200, Enough = 4;
        /// <summary>How much more room than it needs it wants to have on the last straight bit, in meters.</summary>
        private const double SpareIn = 0.03;
        private const int LooksAtOnce = 40;

        private readonly Station _station;
        private IEnumerator<bool>? _job;
        /// <summary>How fast each joint turns, in radians a second.</summary>
        private double[] _rates = new double[ArmJoints.Count];
        private Vec3d _asked;
        /// <summary>What it's bringing its load to.</summary>
        private Dock? _dock;
        private Pose _held;

        /// <summary>The part it came with.</summary>
        public readonly StationPart Home;
        /// <summary>The foot of the post it holds on to, in the station's axes, turned the way the arm is.</summary>
        public Pose Foot { get; private set; }
        public double[] Angles { get; private set; }
        public ArmJoints.Shape Shape { get; private set; }
        /// <summary>What it carries.</summary>
        public Visitor? Load { get; private set; }
        /// <summary>How far the free hand has closed, from 0 to 1.</summary>
        public double Closed { get; private set; }
        /// <summary>It's doing something by itself.</summary>
        public bool Busy => _job != null;
        /// <summary>The last thing it was asked to do by itself can't be done.</summary>
        public bool Stuck { get; private set; }
        /// <summary>Its part has room, so it can move.</summary>
        public bool Ready => Home.Open == 1;
        /// <summary>How fast the free hand moves, in m/s.</summary>
        public double Speed { get; private set; }

        internal RobotArm(Station station, StationPart home, Pose? foot = null, double[]? angles = null)
        {
            (_station, Home) = (station, home);
            Foot = foot ?? home.Pose * home.Module.Post(0);
            Angles = angles ?? ArmJoints.Folded;
            Shape = ArmJoints.At(Foot, Angles);
        }

        // --- What it can hold ---

        /// <summary>The posts of whatever wants to dock, in the station's axes.</summary>
        private IEnumerable<Pose> PostsOf(Visitor visitor)
        {
            Pose at = Seen(visitor);
            return visitor.Posts.Select(post => at * post);
        }

        /// <summary>A craft's own axes in the station's.</summary>
        private Pose Seen(Visitor visitor)
        {
            FlightState s = visitor.Ship.State;
            Quatd turn = (_station.Attitude.Inverse * s.Attitude).Normalized;
            return new Pose(_station.PlaceOf(s.Position) - turn.Rotate(visitor.Ship.Mass.Balance), turn);
        }

        /// <summary>The hand is round a post, near enough to close.</summary>
        private bool Round(Pose post)
        {
            var (move, turn) = ArmJoints.Off(Shape.Hand, ArmJoints.Holding(post), true);
            return move.Length < Grabs && turn.Length < GrabsTilted;
        }

        private bool OwnFoot(Pose post) => (post.At - Foot.At).Length < 0.1;

        /// <summary>Something's post is where the hand can close round it.</summary>
        public bool CanGrab(Visitor? visitor) => Load == null && (visitor != null && PostsOf(visitor).Any(Round) || _station.Posts.Any(post => !OwnFoot(post) && Round(post)));

        /// <summary>The middle of the nearest thing it could take hold of is this near, stretched out.</summary>
        public bool InReach(Visitor visitor) => _station.Posts.Any(foot => PostsOf(visitor).Any(post => (post.At - foot.At).Length < ArmJoints.Longest));

        /// <summary>Closes the hand round whatever post it's at, or opens it. Round one of the station's, the other hand lets go and the arm stands there.</summary>
        public void Grab(Visitor? visitor)
        {
            if (Busy) return;
            if (Load != null) { LetGo(); return; }
            if (visitor != null && PostsOf(visitor).Any(Round)) _job = Take(visitor).GetEnumerator();
            else if (_station.Posts.Any(post => !OwnFoot(post) && Round(post))) _job = Step().GetEnumerator();
        }

        private IEnumerable<bool> Take(Visitor visitor)
        {
            foreach (bool _ in Close(1)) yield return true;
            // What it's round may have moved on by then.
            if (PostsOf(visitor).Any(Round))
            {
                _held = Shape.Hand.Inverse * Seen(visitor);
                Load = visitor;
                _station.Takes(visitor.Ship, Shape.Hand * _held);
                visitor.Ship.State.NoseTarget = visitor.Ship.State.SideTarget = Vec3d.Zero;
            }
            else foreach (bool _ in Close(0)) yield return true;
        }

        /// <summary>Lets go of what it carries.</summary>
        internal void LetGo()
        {
            if (Load == null) return;
            Load = null;
            _station.Drops();
            _job = Close(0).GetEnumerator();
        }

        private IEnumerable<bool> Step()
        {
            foreach (bool _ in Close(1)) yield return true;
            (Foot, Angles) = ArmJoints.Swapped(Foot, Angles);
            Shape = ArmJoints.At(Foot, Angles);
            foreach (bool _ in Close(0)) yield return true;
        }

        private IEnumerable<bool> Close(double to)
        {
            while (Closed != to)
            {
                double step = Flight.StepLength / Closes;
                Closed = to > Closed ? Math.Min(Closed + step, to) : Math.Max(Closed - step, to);
                yield return true;
            }
        }

        // --- Moving ---

        /// <summary>The most a joint can speed up or slow down and the fastest it goes, with what the arm carries now.</summary>
        private (double speedsUp, double fastest) Limits
        {
            get
            {
                double heavy = Weight * ArmJoints.Longest * ArmJoints.Longest / 3, far = ArmJoints.Longest;
                if (Load != null)
                {
                    MassProperties mass = Load.Ship.Mass;
                    far = Math.Max(((Shape.Hand * _held).Point(mass.Balance) - Foot.At).Length, 3);
                    heavy += mass.Mass * far * far + Math.Max(mass.PitchInertia, mass.RollInertia);
                }
                double speedsUp = Torque / heavy;
                return (speedsUp, Math.Sqrt(2 * speedsUp * StopsIn / far));
            }
        }

        private ArmRoom Room(Visitor? beside) => new ArmRoom(_station, this, Foot, Load == null ? null : Load.Hull.Select(_held.Point), Load?.Solids.Select(one => (_held * one.at, one.solid)),
            beside == null || beside == Load ? null : Around(beside));

        private IEnumerable<(Pose at, SolidSpec solid)> Around(Visitor visitor)
        {
            Pose at = Seen(visitor);
            return visitor.Solids.Select(one => (at * one.at, one.solid));
        }

        private void Turn(double[] angles)
        {
            for (int i = 0; i < angles.Length; i++) _rates[i] = (angles[i] - Angles[i]) / Flight.StepLength;
            Vec3d from = Shape.Hand.At;
            Angles = angles;
            Shape = ArmJoints.At(Foot, angles);
            Speed = (Shape.Hand.At - from).Length / Flight.StepLength;
        }

        /// <summary>Moves the free hand at some speed, along the station's axes, and turns it to fit what it's for. It stops before anything it could hit.</summary>
        /// <param name="wanted">In m/s. More than it can do is as fast as it can.</param>
        /// <param name="facing">How the hand should be turned.</param>
        /// <returns>False if it has to stay where it is.</returns>
        private bool Steer(Vec3d wanted, Pose facing, bool anyRoll, ArmRoom room)
        {
            var (speedsUp, fastest) = Limits;
            double far = Load == null ? ArmJoints.Longest : Math.Max((Shape.Hand.At - Foot.At).Length, 3);
            Vec3d turn = ArmJoints.Off(Shape.Hand, new Pose(Shape.Hand.At, facing.Turn), anyRoll).turn;
            double[] rates = ArmJoints.Rates(Shape, wanted.ClampedTo(fastest * far), (turn * 0.5).ClampedTo(fastest * 2), anyRoll);
            double most = rates.Max(Math.Abs);
            var next = new double[rates.Length];
            for (int i = 0; i < rates.Length; i++)
            {
                double rate = rates[i] * (most > fastest ? fastest / most : 1), step = speedsUp * Flight.StepLength;
                next[i] = Angles[i] + Math.Clamp(rate, _rates[i] - step, _rates[i] + step) * Flight.StepLength;
            }
            // It looks as far ahead as it takes to stop.
            double stops = fastest / speedsUp / 2;
            var ahead = new double[rates.Length];
            for (int i = 0; i < rates.Length; i++) ahead[i] = next[i] + (next[i] - Angles[i]) / Flight.StepLength * stops * 0.5;
            double left = room.Left(ahead);
            if (left < 0 && left < room.Left(Angles) || !ArmJoints.Allowed(next))
            {
                Turn(Slowed(speedsUp));
                return Speed > 1e-4;
            }
            Turn(next);
            return true;
        }

        private double[] Slowed(double speedsUp) => Angles.Select((angle, i) => angle + Math.Sign(_rates[i]) * Math.Max(Math.Abs(_rates[i]) - 2 * speedsUp * Flight.StepLength, 0) * Flight.StepLength).ToArray();

        // --- By hand ---

        /// <summary>The player moves it, this much along the station's axes, from -1 to 1. The hand turns itself to fit what it's closest to, or its load to fit the port it's for.</summary>
        public void Move(Vec3d keys) => _asked = keys.ClampedTo(1);

        private void ByHand(Dock? dock)
        {
            Visitor? visitor = dock?.Visitor;
            Pose facing = Shape.Hand;
            bool anyRoll = Load == null;
            double near = 2;
            if (Load != null && dock != null) facing = dock.Sitting * _held.Inverse;
            else
                foreach (Pose post in (visitor == null ? Enumerable.Empty<Pose>() : PostsOf(visitor)).Concat(_station.Posts.Where(post => !OwnFoot(post))))
                    if ((post.At - Shape.Hand.At).Length < near) (facing, near) = (ArmJoints.Holding(post), (post.At - Shape.Hand.At).Length);
            var (_, fastest) = Limits;
            // Close to what it's for, it goes slower.
            double left = Load != null && dock != null ? Math.Max(dock.Distance - Dock.SticksOut, 0) : near < 2 ? near : 10;
            Vec3d wanted = _asked * Math.Min(fastest * ArmJoints.Longest, GoesIn + left / 10);
            if (_asked.LengthSquared == 0 && (Load != null || near >= 2))
            {
                if (_rates.All(rate => Math.Abs(rate) < 1e-6)) { Speed = 0; return; }
                facing = Shape.Hand;
            }
            Steer(wanted, facing, anyRoll, Room(visitor));
        }

        // --- By itself ---

        /// <summary>Catches what wants to dock, puts it on the port it's for, and folds up again. Called off, it stays where it is.</summary>
        public void Place(Dock? dock)
        {
            Stuck = false;
            _job = dock == null ? null : PlaceIt(dock).GetEnumerator();
        }

        /// <summary>Goes and stands on another post.</summary>
        public void WalkTo(Pose post)
        {
            Stuck = false;
            _job = Walk(post).GetEnumerator();
        }

        /// <summary>Folds up, if there's room for that where it stands.</summary>
        public void Fold()
        {
            Stuck = false;
            _job = FoldUp().GetEnumerator();
        }

        private IEnumerable<bool> FoldUp()
        {
            ArmRoom room = Room(null);
            double[] folded = ArmJoints.Folded;
            // Round its post it can point any way.
            for (int i = 0; i < 12; i++)
            {
                folded[0] = Angles[0] + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30 * Constants.Degree;
                if (!ArmJoints.Allowed(folded) || room.Left(folded) < 0) continue;
                foreach (bool _ in Go(new List<double[]> { folded }, room)) yield return true;
                yield break;
            }
        }

        private IEnumerable<bool> PlaceIt(Dock dock)
        {
            Visitor visitor = dock.Visitor;
            if (Load == null)
            {
                // From where can it reach both the part and the port? The fewest steps away comes first.
                (List<int> route, Pose grip)? best = null;
                foreach (List<int> route in Routes())
                {
                    Pose foot = route.Count == 0 ? Foot : _station.Posts[route[^1]];
                    foreach (Pose own in visitor.Posts)
                    {
                        yield return true;
                        if (Fits(foot, dock, own)) { best = (route, own); break; }
                    }
                    if (best != null) break;
                }
                if (best == null) { Stuck = true; yield break; }
                foreach (int post in best.Value.route)
                {
                    foreach (bool _ in StepTo(_station.Posts[post], null)) yield return true;
                    if (Stuck) yield break;
                }
                Pose Post() => Seen(visitor) * best.Value.grip;
                foreach (bool _ in GoNear(() => ArmJoints.Holding(Post()), true, visitor, angles => Places(Foot, angles, dock, Post()).Any())) yield return true;
                if (Stuck) yield break;
                foreach (bool _ in GoIn(() => ArmJoints.Holding(Post()), visitor)) yield return true;
                if (Stuck) yield break;
                foreach (bool _ in Take(visitor)) yield return true;
                if (Load == null) { Stuck = true; yield break; }
            }
            foreach (bool _ in GoNear(() => dock.Sitting * _held.Inverse, false, visitor)) yield return true;
            if (Stuck) yield break;
            // The dock takes it out of the hand as soon as its ring has hold of it.
            foreach (bool _ in GoIn(() => dock.Sitting * _held.Inverse, visitor)) yield return true;
            if (Load != null) { Stuck = true; yield break; }
            foreach (bool _ in Close(0)) yield return true;
            // First straight back from the post.
            Pose away = Shape.Hand;
            foreach (bool _ in Back(away, visitor)) yield return true;
            while (!dock.IsDocked && !dock.Free) yield return true;
            foreach (bool _ in FoldUp()) yield return true;
            Stuck = false;
        }

        private IEnumerable<bool> Back(Pose from, Visitor? visitor)
        {
            ArmRoom room = Room(visitor);
            while ((Shape.Hand.At - from.At).Length < LinesUp && Steer(from.Turn.Rotate(-Vec3d.UnitY) * GoesIn * 3, from, true, room)) yield return true;
        }

        private IEnumerable<bool> Walk(Pose to)
        {
            List<int>? route = Routes().FirstOrDefault(way => way.Count > 0 && (_station.Posts[way[^1]].At - to.At).Length < 0.1);
            if (route == null) { Stuck = true; yield break; }
            foreach (int post in route)
            {
                foreach (bool _ in StepTo(_station.Posts[post], null)) yield return true;
                if (Stuck) yield break;
            }
            foreach (bool _ in FoldUp()) yield return true;
            Stuck = false;
        }

        private IEnumerable<bool> StepTo(Pose post, Visitor? beside)
        {
            foreach (bool _ in GoNear(() => ArmJoints.Holding(post), true, beside)) yield return true;
            if (Stuck) yield break;
            foreach (bool _ in GoIn(() => ArmJoints.Holding(post), beside)) yield return true;
            if (Stuck) yield break;
            foreach (bool _ in Step()) yield return true;
            foreach (bool _ in Back(Shape.Hand, beside)) yield return true;
        }

        /// <summary>Every post it can get to, as the posts to step on, nearest first. The first one is to stay where it is.</summary>
        private IEnumerable<List<int>> Routes()
        {
            var been = new HashSet<int>(Enumerable.Range(0, _station.Posts.Count).Where(i => OwnFoot(_station.Posts[i])));
            var next = new Queue<List<int>>();
            next.Enqueue(new List<int>());
            while (next.Count > 0)
            {
                List<int> route = next.Dequeue();
                yield return route;
                Pose foot = route.Count == 0 ? Foot : _station.Posts[route[^1]];
                var room = new ArmRoom(_station, this, foot);
                for (int i = 0; i < _station.Posts.Count; i++)
                {
                    if (been.Contains(i) || !CanStepTo(_station.Posts[i])) continue;
                    been.Add(i);
                    next.Enqueue(route.Append(i).ToList());
                }

                bool CanStepTo(Pose post) { Pose hand = ArmJoints.Holding(post); return Ways(foot, hand, BackFrom(hand), true, room, 1).Any(); }
            }
        }

        /// <summary>Angles that bring the hand to just in front of a place, from where it can go straight in, without touching anything.</summary>
        /// <param name="back">From the place to where it lines up.</param>
        private IEnumerable<double[]> Ways(Pose foot, Pose place, Vec3d back, bool anyRoll, ArmRoom room, int enough)
        {
            var goal = new Pose(place.At + back, place.Turn);
            if ((goal.At - foot.At).Length > ArmJoints.Longest) yield break;
            for (int i = 0; i <= Tries && enough > 0; i++)
            {
                if (!(ArmJoints.Reach(foot, i == 0 ? Angles : ArmPlan.Try(i), goal, anyRoll) is double[] angles) || room.Left(angles) < 0 || !StraightIn(angles)) continue;
                enough--;
                yield return angles;
            }

            bool StraightIn(double[] angles)
            {
                // With a load the dock takes over before it's all the way in.
                double end = anyRoll ? 0 : Dock.SticksOut / back.Length;
                const int steps = 6;
                for (int i = steps - 1; i >= 0; i--)
                {
                    double[]? next = ArmJoints.Reach(foot, angles, new Pose(place.At + back * (end + (1 - end) * i / steps), place.Turn), anyRoll);
                    if (next == null || ArmPlan.Apart(next, angles) > 0.5 || room.Left(next) < SpareIn) return false;
                    angles = next;
                }
                return true;
            }
        }

        /// <summary>From where it lines up with a post, straight in the way the hand points.</summary>
        private static Vec3d BackFrom(Pose hand) => hand.Turn.Rotate(-Vec3d.UnitY) * LinesUp;
        /// <summary>The same for a load and the port it's for.</summary>
        private static Vec3d BackFrom(Dock dock) => dock.Port.Turn.Rotate(-Vec3d.UnitY) * (LinesUp + Dock.SticksOut);

        /// <summary>Standing on a post it can catch the visitor by one of its own and bring it to its port.</summary>
        private bool Fits(Pose foot, Dock dock, Pose own)
        {
            Pose post = Seen(dock.Visitor) * own;
            var room = new ArmRoom(_station, this, foot, inTheWay: Around(dock.Visitor));
            Pose hand = ArmJoints.Holding(post);
            return Ways(foot, hand, BackFrom(hand), true, room, 3).Any(angles => Places(foot, angles, dock, post).Any());
        }

        /// <summary>Angles for having it in front of its port, if it's caught with the hand turned as it is at some others.</summary>
        private IEnumerable<double[]> Places(Pose foot, double[] catches, Dock dock, Pose post)
        {
            Pose hand = ArmJoints.At(foot, catches).Hand, held = new Pose(post.At, hand.Turn).Inverse * Seen(dock.Visitor), goal = dock.Sitting * held.Inverse;
            var room = new ArmRoom(_station, this, foot, dock.Visitor.Hull.Select(held.Point), dock.Visitor.Solids.Select(one => (held * one.at, one.solid)));
            return Ways(foot, goal, BackFrom(dock), false, room, 1);
        }

        /// <summary>Finds a way to just in front of a place and goes there.</summary>
        private IEnumerable<bool> GoNear(Func<Pose> goal, bool anyRoll, Visitor? beside, Func<double[], bool>? good = null)
        {
            ArmRoom room = Room(beside);
            Pose place = goal();
            var ends = new List<double[]>();
            foreach (double[] angles in Ways(Foot, place, Load == null ? BackFrom(place) : BackFrom(_dock!), anyRoll, room, Enough))
            {
                if (good?.Invoke(angles) != false) ends.Add(angles);
                yield return true;
            }
            foreach (bool _ in Go(ends, room)) yield return true;
        }

        private IEnumerable<bool> Go(List<double[]> ends, ArmRoom room)
        {
            // Left too near something, it can always move away from that.
            double least = Math.Min(room.Left(Angles), 0) - 1e-6;
            var plan = new ArmPlan(Angles, ends, angles => room.Left(angles) >= least);
            while (!plan.Done)
            {
                plan.Look(LooksAtOnce);
                yield return true;
            }
            if (plan.Way == null) { Stuck = true; yield break; }
            double speed = 0;
            for (int i = 1; i < plan.Way.Count; i++)
            {
                double[] from = plan.Way[i - 1], to = plan.Way[i];
                double long_ = ArmPlan.Apart(from, to), gone = 0;
                if (long_ < 1e-9) continue;
                double turns = i + 1 < plan.Way.Count ? Math.Max(Straightness(from, to, plan.Way[i + 1]), 0) : 0;
                while (gone < long_)
                {
                    var (speedsUp, fastest) = Limits;
                    double end = fastest * turns, most = Math.Min(fastest, Math.Sqrt(end * end + 2 * speedsUp * 0.9 * (long_ - gone)));
                    speed = Math.Max(Math.Min(speed + speedsUp * Flight.StepLength, most), speedsUp * Flight.StepLength);
                    gone = Math.Min(gone + speed * Flight.StepLength, long_);
                    Turn(ArmPlan.Between(from, to, gone / long_));
                    yield return true;
                }
            }
        }

        /// <summary>1 for three sets of angles in a line, 0 for a square corner.</summary>
        private static double Straightness(double[] a, double[] b, double[] c)
        {
            double dot = 0, one = 0, two = 0;
            for (int i = 0; i < a.Length; i++) (dot, one, two) = (dot + (b[i] - a[i]) * (c[i] - b[i]), one + (b[i] - a[i]) * (b[i] - a[i]), two + (c[i] - b[i]) * (c[i] - b[i]));
            return one * two < 1e-18 ? 0 : Math.Pow(Math.Max(dot, 0) / Math.Sqrt(one * two), 4);
        }

        /// <summary>Goes the last bit, in a straight line, until the hand is round its post or the dock has the load.</summary>
        private IEnumerable<bool> GoIn(Func<Pose> goal, Visitor? beside)
        {
            bool carries = Load != null;
            ArmRoom room = Room(beside);
            for (double waited = 0; waited < 240; waited += Flight.StepLength)
            {
                if (carries && Load == null) yield break;
                Pose to = goal();
                Vec3d in_ = carries ? _dock!.Port.Turn.Rotate(Vec3d.UnitY) : to.Turn.Rotate(Vec3d.UnitY), off = to.At - Shape.Hand.At, side = off.Without(in_);
                double left = Vec3d.Dot(off, in_), tilt = ArmJoints.Off(Shape.Hand, to, !carries).turn.Length;
                if (!carries && off.Length < Grabs * 0.25 && tilt < GrabsTilted * 0.25) yield break;
                // The straighter it's in front, the faster it goes in.
                double lined = Math.Clamp(1.5 - Math.Max(side.Length / 0.05, tilt / (2 * Constants.Degree)), 0, 1);
                double ahead = (carries ? GoesIn : Math.Clamp(left / 3, -GoesIn * 2, GoesIn * 2)) * lined;
                Steer(side / 4 + in_ * ahead, to, !carries, room);
                yield return true;
            }
            Stuck = true;
        }

        // --- Every step ---

        /// <summary>One step, after the station's own.</summary>
        internal void Step(double dt, Dock? dock)
        {
            _dock = dock;
            if (!Ready) return;
            if (Load != null && dock?.Free != true)
            {
                // The ring has hold of it, so the hand lets go.
                Load = null;
                _station.Drops();
                _job ??= Close(0).GetEnumerator();
            }
            if (_job != null)
            {
                if (!_job.MoveNext()) _job = null;
            }
            else ByHand(dock);
            if (Load != null) _station.Brings(Load.Ship, Shape.Hand * _held, dt);
        }

        /// <summary>How far a place is from it, below 0 inside, and which way is out. The hands don't count, because they're there to touch things.</summary>
        internal (double distance, Vec3d way) Nearest(Vec3d place)
        {
            var (a, wayA) = Line(Shape.LowerFrom, Shape.LowerTo);
            var (b, wayB) = Line(Shape.UpperFrom, Shape.UpperTo);
            return a < b ? (a, wayA) : (b, wayB);

            (double, Vec3d) Line(Vec3d from, Vec3d to)
            {
                Vec3d along = to - from, out_ = place - from - along * Math.Clamp(Vec3d.Dot(place - from, along) / along.LengthSquared, 0, 1);
                double far = out_.Length;
                return (far - ArmJoints.Thick, far > 1e-9 ? out_ / far : Vec3d.UnitY);
            }
        }
    }
}
