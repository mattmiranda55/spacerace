using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceRace.Flight
{
    /// <summary>What's still on a rocket from the VAB, worked out once each time something leaves it.</summary>
    internal sealed class BuiltPiece
    {
        public readonly struct Motor
        {
            /// <summary>The number of the part, and of what it burns in <see cref="FlightState.Propellant"/>.</summary>
            public readonly int Part, Tank;
            public readonly EngineSpec Spec;
            /// <summary>The bell's opening, and where it swings from.</summary>
            public readonly Vec3d Bottom, Pivot;
            public readonly Vec3d Up;
            /// <summary>Nothing is joined below it.</summary>
            public readonly bool Free;
            /// <summary>It's joined to a hot staging ring, so it can burn, but its exhaust hits the shield under the ring and leaves sideways.</summary>
            public readonly bool InRing;

            public Motor(int part, int tank, CraftPart own, bool free, bool inRing)
            {
                Part = part; Tank = tank; Spec = own.Spec.Engine!; Free = free; InRing = inRing;
                Bottom = own.Pose.At;
                Up = own.Up;
                Pivot = own.Pose.Point(new Vec3d(0, own.Spec.Length, 0));
            }

            /// <summary>Sideways push for each newton of thrust, with the bell swung all the way.</summary>
            public double Swing => Math.Sin(Spec.Gimbal * Constants.Degree);
        }

        private readonly struct Tank
        {
            public readonly Vec3d Bottom, Up;
            public readonly PartSpec Spec;
            public readonly bool Solid;
            /// <summary>Where the propellant starts, above the bottom.</summary>
            public readonly double Foot;

            public Tank(CraftPart part)
            {
                // A solid booster's propellant burns from the middle outward, so it stays as tall as it was.
                Solid = part.Spec.Engine?.Solid == true;
                // In a tank it runs to the low end, whichever way up that is.
                bool upright = Solid || part.Up.Y >= 0;
                Foot = part.Spec.Skirt == null ? 0 : part.Spec.Skirt.Top;
                Bottom = upright ? part.Pose.At : part.Pose.Point(new Vec3d(0, part.Spec.Length, 0));
                Up = upright ? part.Up : -part.Up;
                Spec = part.Spec;
            }
        }

        /// <summary>Tanks that share propellant and are level with each other. They drain together, so side tanks stay balanced.</summary>
        private readonly struct Level
        {
            public readonly int Number;
            public readonly Tank[] Tanks;
            public readonly double Propellant, Kept;

            public Level(int number, Tank[] tanks) { Number = number; Tanks = tanks; Propellant = tanks.Sum(tank => tank.Spec.Propellant); Kept = tanks.Sum(tank => tank.Spec.Kept); }
        }

        /// <summary>Parts in a straight line, end to end, with what's stuck on their sides. The air sees each one as a rocket of its own.</summary>
        private readonly struct Column
        {
            public readonly Vec3d Bottom, Up;
            /// <summary>Turns the column's own axes into the rocket's.</summary>
            public readonly Quatd Turn;
            public readonly AeroShape Shape;

            public Column(Vec3d bottom, Vec3d up, AeroShape shape) { Bottom = bottom; Up = up; Turn = Quatd.Between(Vec3d.UnitY, up); Shape = shape; }
        }

        /// <summary>A flat fin. The air pushes on each by itself, so any number of them work, at any angle.</summary>
        private readonly struct Fin
        {
            /// <summary>Drag of a plate square to the wind.</summary>
            private const double Broadside = 1.2;

            /// <summary>The number of the part.</summary>
            public readonly int Part;
            /// <summary>How far it can fold, in radians.</summary>
            public readonly double Folds;
            private readonly Vec3d _root, _up, _across, _out;
            private readonly double _slope, _area;
            /// <summary>Which way round its own up it folds.</summary>
            public readonly double Way;

            public Fin(int number, CraftPart part, double bodyRadius)
            {
                FinSpec fin = part.Spec.Fin!;
                Part = number;
                _root = part.Pose.Point(new Vec3d(0, part.Spec.Length - fin.PushBehindFront, 0) - Fit.Front * (part.Spec.Diameter / 2));
                _out = part.Pose.Turn.Rotate(Fit.Front) * fin.PushOut;
                _up = part.Up;
                _across = part.Pose.Turn.Rotate(Vec3d.UnitX);
                // One on the belly or the back has nowhere to fold.
                double back = Vec3d.Dot(Vec3d.Cross(_up, _out.Normalized), -Belly);
                Way = Math.Sign(back);
                Folds = Math.Abs(back) > 0.5 ? fin.Folds * Constants.Degree : 0;
                _slope = fin.Slope(bodyRadius);
                _area = fin.Area;
            }

            /// <param name="folded">How far it's folded back, in radians.</param>
            public (Vec3d force, Vec3d torque) Push(Vec3d wind, Vec3d turn, double density, Vec3d balance, double folded)
            {
                Vec3d face = _across, out_ = _out;
                if (folded != 0)
                {
                    Quatd fold = Quatd.FromAxisAngle(_up, folded * Way);
                    (face, out_) = (fold.Rotate(face), fold.Rotate(out_));
                }
                Vec3d arm = _root + out_ - balance, own = wind + Vec3d.Cross(turn, arm);
                double across = Vec3d.Dot(own, face), along = Vec3d.Dot(own, _up);
                Vec3d force = face * (-density / 2 * across * (_slope * Math.Abs(along) + Broadside * _area * Math.Abs(across)));
                return (force, Vec3d.Cross(arm, force));
            }
        }

        private const double SameHeight = 0.001;
        /// <summary>The side a ship with wings falls on. Its windows and doors are on the other one, which is the front in the VAB.</summary>
        public static readonly Vec3d Belly = -Fit.Front;

        private readonly BuiltRocket _rocket;
        private readonly bool[] _on;
        private readonly MassProperties _dry;
        /// <summary>By what they share, and in each the lowest first, which is also the last to run dry.</summary>
        private readonly Level[] _levels;
        private readonly Column[] _columns;
        private readonly Fin[] _fins, _wings;
        /// <summary>How fast a wing folds, in radians a second, and how much it's drawn back to halfway, where it can go both ways.</summary>
        private const double FoldRate = 40 * Constants.Degree, RestsHalfway = 0.002;
        private readonly Rim[] _rims;
        private readonly double _builtInTorque;
        private readonly List<(Vec3d at, double push)> _jets = new List<(Vec3d, double)>();

        public readonly Motor[] Motors;
        /// <summary>Without a guidance unit, a probe core or a satellite's own controls, nothing steers it.</summary>
        public readonly bool Guided;
        public readonly double Low, High;
        /// <summary>How wide its widest part is, without fins and other things on its sides.</summary>
        public readonly double Width;
        /// <summary>It has a heat shield at the bottom, with nothing under it.</summary>
        public readonly bool Shielded;
        public readonly LegSpec? Legs;
        /// <summary>How high on the rocket the undersides of its catch pins are.</summary>
        public readonly double? Pins;

        public BuiltPiece(BuiltRocket rocket, FlightState state)
        {
            _rocket = rocket;
            _on = rocket.Parts.Select(part => state.Attached[rocket.Sections.Of(part)]).ToArray();
            var ends = Enumerable.Range(0, _on.Length).Where(i => _on[i]).SelectMany(i => rocket.Parts[i].Ends).ToList();
            var tanks = new List<(int number, Tank tank)>();
            var motors = new List<Motor>();
            for (int i = 0; i < _on.Length; i++)
            {
                if (!_on[i]) continue;
                CraftPart part = rocket.Parts[i];
                PartSpec spec = part.Spec;
                _dry = _dry.Plus(MassProperties.Cylinder(spec.Mass, spec.MeanWidth / 2, spec.Length, part.Middle, part.Up));
                if (state.Shells[i])
                    _dry = _dry.Plus(MassProperties.Tube(spec.Shell!.Mass, (spec.Shell.Jaws?.Diameter ?? spec.Diameter) / 2, spec.Shell.Length, part.Pose.Point(new Vec3d(0, spec.Length + spec.Shell.Length / 2, 0)), part.Up));
                // What the bay weighs counts everything that was in it.
                for (int item = 0; i == rocket.CargoPart && item < state.Unloaded.Length; item++)
                {
                    if (!state.Unloaded[item]) continue;
                    CargoHold.Item gone = CargoHold.Load[item];
                    SatelliteSpec its = SatelliteSpec.Of(gone.Kind);
                    _dry = _dry.Plus(MassProperties.Cylinder(-its.Mass, its.Radius, its.Tall, part.Pose.Point(gone.Place + Vec3d.UnitY * its.Center), part.Up));
                }
                if (spec.Propellant > 0) tanks.Add((rocket.TankOf(i), new Tank(part)));
                if (spec.Engine != null)
                {
                    PartEnd bell = part.Ends.First();
                    List<PartEnd> below = ends.Where(end => end.Part != part.Id && end.Meets(bell)).ToList();
                    motors.Add(new Motor(i, rocket.TankOf(i), part, below.Count == 0, below.Count > 0 && below.All(end => rocket.Parts.Any(other => other.Id == end.Part && other.Spec.HotStaging))));
                }
                _builtInTorque = Math.Max(_builtInTorque, spec.ThrusterTorque);
                if (spec.ThrusterForce > 0) _jets.Add((part.Middle, spec.ThrusterForce));
                Guided |= spec.Kind == PartKind.Guidance || spec.ThrusterTorque > 0;
            }
            Motors = motors.ToArray();
            _levels = tanks.GroupBy(tank => tank.number).OrderBy(shared => shared.Key).SelectMany(shared => Levels(shared.Key, shared.Select(tank => tank.tank))).ToArray();
            _columns = Columns(state.Shells).ToArray();
            _fins = Enumerable.Range(0, _on.Length).Where(i => _on[i] && rocket.Parts[i].Spec.Fin != null)
                .Select(i => new Fin(i, rocket.Parts[i], rocket.Parts.Where(holder => holder.Id == rocket.Parts[i].On && !holder.OnSide).Select(holder => holder.Spec.Diameter / 2).FirstOrDefault())).ToArray();
            _wings = _fins.Where(fin => fin.Folds > 0).ToArray();
            Legs = rocket.Parts.Where((part, i) => _on[i] && part.Spec.Leg != null).GroupBy(part => part.Spec).Where(same => same.Count() >= 3).Select(same => same.Key.Leg).FirstOrDefault();
            Pins = rocket.Parts.Where((part, i) => _on[i] && part.Spec.CatchPins != null && !part.OnSide && part.Up.Y > 0.99).Select(part => (double?)(part.Pose.At.Y + part.Spec.CatchPins!.Value)).LastOrDefault();
            _rims = rocket.Parts.SelectMany((part, i) => _on[i] ? Rim.Of(part, state.Shells[i]) : Enumerable.Empty<Rim>()).ToArray();
            (Low, High) = Reach(_rims);
            var hull = rocket.Parts.Where((part, i) => _on[i] && !part.OnSide && part.Spec.Fin == null).ToList();
            Width = hull.Count == 0 ? 0 : hull.Max(part => part.Spec.Diameter);
            Shielded = hull.Count > 0 && hull.OrderBy(part => part.Pose.At.Y).First().Spec.Shield != null;
            HasWings = _wings.Select(wing => rocket.Parts[wing.Part].Middle.Y > (Low + High) / 2).GroupBy(high => high).Count(end => end.Count() >= 2) == 2;
        }

        private static IEnumerable<Level> Levels(int number, IEnumerable<Tank> tanks)
        {
            var level = new List<Tank>();
            foreach (Tank tank in tanks.OrderBy(tank => tank.Bottom.Y))
            {
                if (level.Count > 0 && tank.Bottom.Y - level[0].Bottom.Y > SameHeight)
                {
                    yield return new Level(number, level.ToArray());
                    level.Clear();
                }
                level.Add(tank);
            }
            yield return new Level(number, level.ToArray());
        }

        public MassProperties Mass(double[] propellant)
        {
            MassProperties total = _dry;
            int number = -1;
            double left = 0, kept = 0;
            foreach (Level level in _levels)
            {
                if (level.Number != number)
                {
                    left = propellant[number = level.Number];
                    double all = 0;
                    foreach (Level other in _levels) if (other.Number == number) all += other.Kept;
                    kept = all > 0 ? Math.Min(left / all, 1) : 0;
                    left -= kept * all;
                }
                if (left <= 0 && kept == 0) continue;
                double rest = level.Propellant - level.Kept, more = rest > 0 ? Math.Min(left / rest, 1) : 0;
                left -= more * rest;
                foreach (Tank tank in level.Tanks)
                {
                    double full = tank.Spec.Kept == 0 ? more : (tank.Spec.Kept * kept + (tank.Spec.Propellant - tank.Spec.Kept) * more) / tank.Spec.Propellant;
                    if (full <= 0) continue;
                    // The column of propellant gets shorter as a tank drains.
                    double depth = (tank.Spec.Length - tank.Foot) * (tank.Solid ? 1 : full);
                    total = total.Plus(MassProperties.Cylinder(tank.Spec.Propellant * full, tank.Spec.MeanWidth / 2, depth, tank.Bottom + tank.Up * (tank.Foot + depth / 2), tank.Up));
                }
            }
            return total;
        }

        private IEnumerable<Column> Columns(bool[] shells)
        {
            IReadOnlyList<CraftPart> parts = _rocket.Parts;
            var numbers = Enumerable.Range(0, parts.Count).ToDictionary(i => parts[i].Id);
            var columnOf = new int[parts.Count];
            var columns = new List<List<int>>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (!_on[i]) continue;
                // A part's holder always comes before it.
                int? holder = parts[i].On is int on && _on[numbers[on]] ? numbers[on] : (int?)null;
                bool joins = holder != null && (parts[i].OnSide || parts[i].Ends.Any(end => parts[holder.Value].Ends.Any(other => other.Meets(end))));
                if (joins) columnOf[i] = columnOf[holder!.Value];
                else
                {
                    columnOf[i] = columns.Count;
                    columns.Add(new List<int>());
                }
                columns[columnOf[i]].Add(i);
            }
            foreach (List<int> own in columns)
            {
                CraftPart first = parts[own[0]];
                Vec3d up = first.Up.Y < 0 ? -first.Up : first.Up;
                var placed = new List<Rocket.PlacedPart>();
                bool shell = false;
                foreach (int i in own)
                {
                    CraftPart part = parts[i];
                    double a = Vec3d.Dot(part.Pose.At - first.Pose.At, up), b = Vec3d.Dot(part.Pose.Point(new Vec3d(0, part.Spec.Length, 0)) - first.Pose.At, up);
                    double away = part.OnSide && i != own[0] ? Math.Max((part.Middle - first.Pose.At).Without(up).Length, SameHeight) : 0;
                    placed.Add(new Rocket.PlacedPart(part.Spec, 0, Math.Min(a, b), 1, away, b < a));
                    shell |= shells[i] && b > a;
                }
                yield return new Column(first.Pose.At, up, AeroShape.Of(placed, placed.Min(part => part.Bottom), shell, flatFins: false));
            }
        }

        /// <summary>What the air does to it, in its own axes. The wind and the turn are its own motion, in its own axes too.</summary>
        public (Vec3d force, Vec3d torque) Air(Vec3d wind, Vec3d turn, double density, double speedOfSound, Vec3d balance, bool gridFins, double[] folds)
        {
            Vec3d force = Vec3d.Zero, torque = Vec3d.Zero;
            foreach (Column column in _columns)
            {
                double height = Vec3d.Dot(balance - column.Bottom, column.Up);
                Vec3d arm = column.Bottom + column.Up * height - balance;
                var (push, twist) = column.Shape.Push(column.Turn.InverseRotate(wind + Vec3d.Cross(turn, arm)), column.Turn.InverseRotate(turn), density, speedOfSound, height, gridFins);
                push = column.Turn.Rotate(push);
                force += push;
                torque += column.Turn.Rotate(twist) + Vec3d.Cross(arm, push);
            }
            foreach (Fin fin in _fins)
            {
                var (push, twist) = fin.Push(wind, turn, density, balance, folds[fin.Part]);
                force += push;
                torque += twist;
            }
            return (force, torque);
        }

        /// <summary>It has enough wings that fold to be held belly first: two pairs, one ahead of its middle and one behind.</summary>
        public bool HasWings { get; private set; }

        public double FoldWay(int part)
        {
            foreach (Fin wing in _wings) if (wing.Part == part) return wing.Way;
            return 0;
        }

        /// <summary>Folded further than this, a wing is in the way of legs that swing out.</summary>
        private const double ClearsLegs = 45 * Constants.Degree;

        /// <summary>Folds the wings in, or puts them back out.</summary>
        public void Fold(double[] folds, bool wingsIn, double seconds)
        {
            double most = FoldRate * seconds;
            foreach (Fin wing in _wings) folds[wing.Part] += Math.Clamp((!wingsIn ? 0 : Legs?.UnfoldTime > 0 ? Math.Min(wing.Folds, ClearsLegs) : wing.Folds) - folds[wing.Part], -most, most);
        }

        /// <summary>Folds the wings toward where the air turns it the way it's wanted, as far as they can move in some seconds.</summary>
        /// <param name="wanted">The turning force the air should give in all.</param>
        /// <param name="air">What it gives now.</param>
        public void Fold(double[] folds, Vec3d wanted, Vec3d air, Vec3d wind, Vec3d turn, double density, Vec3d balance, double seconds)
        {
            const double small = 0.01;
            double most = FoldRate * seconds;
            int count = _wings.Length;
            // How much each one adds for each radian, and then the smallest moves that together give what's missing.
            Span<double> sums = stackalloc double[count * count], right = stackalloc double[count];
            Span<Vec3d> adds = stackalloc Vec3d[count];
            double strongest = 0;
            for (int i = 0; i < count; i++)
            {
                double at = folds[_wings[i].Part];
                adds[i] = (_wings[i].Push(wind, turn, density, balance, at + small).torque - _wings[i].Push(wind, turn, density, balance, at - small).torque) / (2 * small);
                strongest = Math.Max(strongest, adds[i].LengthSquared);
            }
            if (strongest <= 0)
            {
                foreach (Fin wing in _wings) folds[wing.Part] += Math.Clamp(wing.Folds / 2 - folds[wing.Part], -most, most);
                return;
            }
            Vec3d missing = wanted - air;
            double calm = strongest * RestsHalfway;
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++) sums[i * count + j] = Vec3d.Dot(adds[i], adds[j]) + (i == j ? calm : 0);
                right[i] = Vec3d.Dot(adds[i], missing) + calm * (_wings[i].Folds / 2 - folds[_wings[i].Part]);
            }
            Solve(sums, right, count);
            for (int i = 0; i < count; i++)
            {
                ref double fold = ref folds[_wings[i].Part];
                fold = Math.Clamp(fold + Math.Clamp(right[i], -most, most), 0, _wings[i].Folds);
            }
        }

        /// <summary>What pushes back on it with its belly to the wind, as coefficient times area: in all, and only the wings halfway folded.</summary>
        public (double all, double wings) Flat(Vec3d balance)
        {
            if (_flat.all > 0) return _flat;
            // One meter a second through air of 2 kg/m^3 is a pressure of 1.
            double wings = 0;
            foreach (Fin wing in _wings) wings -= Vec3d.Dot(wing.Push(Belly, Vec3d.Zero, 2, balance, wing.Folds / 2).force, Belly);
            var folds = new double[_on.Length];
            foreach (Fin wing in _wings) folds[wing.Part] = wing.Folds / 2;
            return _flat = (-Vec3d.Dot(Air(Belly, Vec3d.Zero, 2, 340, balance, false, folds).force, Belly), wings);
        }
        private (double all, double wings) _flat;

        /// <summary>The most the wings can pitch and roll it, folding from halfway.</summary>
        public (double pitch, double roll) WingForce(Vec3d wind, double density, Vec3d balance)
        {
            double pitch = 0, roll = 0;
            foreach (Fin wing in _wings)
            {
                Vec3d change = wing.Push(wind, Vec3d.Zero, density, balance, 0).torque - wing.Push(wind, Vec3d.Zero, density, balance, wing.Folds).torque;
                pitch += Math.Abs(change.X) / 4;
                roll += Math.Abs(change.Y) / 4;
            }
            return (pitch, roll);
        }

        /// <summary>Solves some equations in place, by elimination. The answer ends up in the right hand side.</summary>
        private static void Solve(Span<double> sums, Span<double> right, int count)
        {
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    double times = sums[j * count + i] / sums[i * count + i];
                    for (int k = i; k < count; k++) sums[j * count + k] -= times * sums[i * count + k];
                    right[j] -= times * right[i];
                }
            for (int i = count - 1; i >= 0; i--)
            {
                for (int k = i + 1; k < count; k++) right[i] -= sums[i * count + k] * right[k];
                right[i] /= sums[i * count + i];
            }
        }

        /// <summary>Drag when falling engines first, as coefficient times area.</summary>
        public double FallingDragArea(bool gridFins)
        {
            double all = 0;
            foreach (Column column in _columns) all += column.Shape.FallingDragArea(gridFins);
            return all;
        }

        /// <summary>How high up the air's sideways push acts when it leans a little, going up. Below the balance point it flies straight on its own.</summary>
        public double SidePushHeight()
        {
            const double speed = 100, across = 0.01;
            double force = 0, torque = 0;
            foreach (Vec3d side in new[] { Vec3d.UnitX, Vec3d.UnitZ })
            {
                // From both sides, so what a lopsided rocket feels going straight cancels out.
                var (one, turnOne) = Lean(side * across);
                var (other, turnOther) = Lean(side * -across);
                Vec3d push = one - other, turn = turnOne - turnOther;
                force += Vec3d.Dot(push, side);
                torque += Vec3d.Dot(turn, Vec3d.Cross(Vec3d.UnitY, side));
            }
            return torque / force;

            (Vec3d, Vec3d) Lean(Vec3d wind) => Air(wind + Vec3d.UnitY * speed, Vec3d.Zero, 1, 340, Vec3d.Zero, false, new double[_on.Length]);
        }

        /// <summary>The most grid fins can push sideways, and how high they do it from the center of mass.</summary>
        public (double push, double arm) GridFins(double dynamicPressure, Vec3d balance)
        {
            double all = 0, arms = 0;
            foreach (Column column in _columns)
            {
                double push = column.Shape.GridFinPush(dynamicPressure);
                all += push;
                arms += push * (column.Bottom + column.Up * column.Shape.GridFinHeight - balance).Y;
            }
            return all > 0 ? (all, arms / all) : (0, 0);
        }

        /// <summary>The most the thrusters can pitch and roll it.</summary>
        public (double pitch, double roll) Thrusters(Vec3d balance)
        {
            double pitch = _builtInTorque, roll = _builtInTorque;
            foreach (var (at, push) in _jets)
            {
                Vec3d arm = at - balance;
                // Blocks sit all round, so half of them can push any one way.
                pitch += push / 2 * Math.Abs(arm.Y);
                roll += push * arm.Without(Vec3d.UnitY).Length;
            }
            return (pitch, roll);
        }

        /// <summary>The lowest point, for any way up.</summary>
        public Vec3d Lowest(Vec3d up, bool legsDown)
        {
            Vec3d lowest = Vec3d.Zero;
            double least = double.PositiveInfinity;
            foreach (Rim rim in _rims)
            {
                if (rim.Foot && !legsDown) continue;
                Vec3d point = rim.Lowest(up);
                double height = Vec3d.Dot(point, up);
                if (height >= least) continue;
                least = height;
                lowest = point;
            }
            return lowest;
        }

        /// <summary>How low and how high some parts go, with folding legs still up.</summary>
        public static (double low, double high) Reach(IEnumerable<Rim> rims)
        {
            List<Rim> all = rims.Where(rim => !rim.Foot).ToList();
            return (all.Min(rim => rim.Lowest(Vec3d.UnitY).Y), all.Max(rim => rim.Lowest(-Vec3d.UnitY).Y));
        }

        /// <summary>A round edge of a part, or a point when it has no radius.</summary>
        public readonly struct Rim
        {
            private readonly Vec3d _middle, _axis;
            private readonly double _radius;
            /// <summary>The foot of a leg that folds. It's only there once the legs are down.</summary>
            public readonly bool Foot;

            private Rim(CraftPart part, double height, double radius, bool foot = false)
            {
                _middle = part.Pose.Point(new Vec3d(0, height, 0)); _axis = part.Up; _radius = radius; Foot = foot;
            }

            public Vec3d Lowest(Vec3d up)
            {
                Vec3d across = up.Without(_axis);
                double lean = across.Length;
                return lean > 1e-9 ? _middle - across * (_radius / lean) : _middle;
            }

            public static IEnumerable<Rim> Of(CraftPart part, bool shell)
            {
                PartSpec spec = part.Spec;
                yield return new Rim(part, 0, spec.Diameter / 2);
                yield return new Rim(part, spec.Length, spec.Kind == PartKind.Nose ? 0 : spec.WidthAt(spec.Length) / 2);
                if (spec.Leg != null) yield return new Rim(part, -spec.Leg.Reach, 0, spec.Leg.UnfoldTime > 0);
                if (shell) yield return new Rim(part, spec.Length + spec.Shell!.Length, 0);
            }
        }
    }
}
