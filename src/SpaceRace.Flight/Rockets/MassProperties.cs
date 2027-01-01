namespace SpaceRace.Flight
{
    /// <summary>Mass, balance and resistance to turning of something rigid, in its own axes.</summary>
    public readonly struct MassProperties
    {
        public readonly double Mass;
        /// <summary>The center of mass.</summary>
        public readonly Vec3d Balance;
        /// <summary>About the center of mass.</summary>
        public readonly Inertia Inertia;

        /// <summary>Height of the center of mass.</summary>
        public double Center => Balance.Y;
        /// <summary>Resistance to rolling about the long axis, kg m^2.</summary>
        public double RollInertia => Inertia.YY;
        /// <summary>Resistance to pitching about the center of mass, kg m^2. The same as yawing for a rocket that's round.</summary>
        public double PitchInertia => Inertia.XX;

        public MassProperties(double mass, Vec3d balance, Inertia inertia)
        {
            Mass = mass; Balance = balance; Inertia = inertia;
        }

        /// <summary>Something round about its long axis, on the center line.</summary>
        public MassProperties(double mass, double center, double roll, double pitch)
            : this(mass, new Vec3d(0, center, 0), new Inertia(pitch, roll, pitch)) { }

        public static MassProperties Cylinder(double mass, double radius, double length, double center) =>
            new MassProperties(mass, center, mass * radius * radius / 2, mass * (3 * radius * radius + length * length) / 12);

        /// <summary>A cylinder anywhere, lying along a unit vector.</summary>
        public static MassProperties Cylinder(double mass, double radius, double length, Vec3d middle, Vec3d along) =>
            new MassProperties(mass, middle, Inertia.Round(along, mass * radius * radius / 2, mass * (3 * radius * radius + length * length) / 12));

        public static MassProperties Tube(double mass, double radius, double length, double center) =>
            new MassProperties(mass, center, mass * radius * radius, mass * (6 * radius * radius + length * length) / 12);

        public static MassProperties Tube(double mass, double radius, double length, Vec3d middle, Vec3d along) =>
            new MassProperties(mass, middle, Inertia.Round(along, mass * radius * radius, mass * (6 * radius * radius + length * length) / 12));

        public static MassProperties Ring(double mass, double radius, double center) =>
            new MassProperties(mass, center, mass * radius * radius, mass * radius * radius / 2);

        /// <summary>Both together (parallel axis theorem).</summary>
        public MassProperties Plus(MassProperties o)
        {
            double mass = Mass + o.Mass;
            if (mass <= 0) return this;
            Vec3d balance = (Balance * Mass + o.Balance * o.Mass) / mass;
            return new MassProperties(mass, balance, Inertia.Away(Mass, Balance - balance).Plus(o.Inertia.Away(o.Mass, o.Balance - balance)));
        }

        /// <summary>The same thing in the axes of something it's a part of.</summary>
        public MassProperties Placed(Pose pose) => new MassProperties(Mass, pose.Point(Balance), Inertia.Turned(pose.Turn));
    }

    /// <summary>Resistance to turning about each axis, as a symmetric 3 by 3 matrix.</summary>
    public readonly struct Inertia
    {
        public readonly double XX, YY, ZZ, XY, XZ, YZ;

        public Inertia(double xx, double yy, double zz, double xy = 0, double xz = 0, double yz = 0)
        {
            XX = xx; YY = yy; ZZ = zz; XY = xy; XZ = xz; YZ = yz;
        }

        /// <summary>Something round about a unit vector.</summary>
        public static Inertia Round(Vec3d u, double along, double across)
        {
            double d = along - across;
            return new Inertia(across + d * u.X * u.X, across + d * u.Y * u.Y, across + d * u.Z * u.Z, d * u.X * u.Y, d * u.X * u.Z, d * u.Y * u.Z);
        }

        public Inertia Plus(Inertia o) => new Inertia(XX + o.XX, YY + o.YY, ZZ + o.ZZ, XY + o.XY, XZ + o.XZ, YZ + o.YZ);

        /// <summary>About a point some way from the center of mass.</summary>
        public Inertia Away(double mass, Vec3d d) => new Inertia(
            XX + mass * (d.Y * d.Y + d.Z * d.Z), YY + mass * (d.X * d.X + d.Z * d.Z), ZZ + mass * (d.X * d.X + d.Y * d.Y),
            XY - mass * d.X * d.Y, XZ - mass * d.X * d.Z, YZ - mass * d.Y * d.Z);

        /// <summary>About the axes that a turn takes its own ones from.</summary>
        public Inertia Turned(Quatd turn)
        {
            Inertia own = this;
            Vec3d Column(Vec3d axis) => turn.Rotate(own.Times(turn.InverseRotate(axis)));
            Vec3d x = Column(Vec3d.UnitX), y = Column(Vec3d.UnitY), z = Column(Vec3d.UnitZ);
            return new Inertia(x.X, y.Y, z.Z, x.Y, x.Z, y.Z);
        }

        /// <summary>Spin (angular momentum) at a turn rate, or the turning force for a turn acceleration.</summary>
        public Vec3d Times(Vec3d v) => new Vec3d(XX * v.X + XY * v.Y + XZ * v.Z, XY * v.X + YY * v.Y + YZ * v.Z, XZ * v.X + YZ * v.Y + ZZ * v.Z);

        /// <summary>The other way: the turn acceleration from a turning force.</summary>
        public Vec3d Solve(Vec3d v)
        {
            if (XY == 0 && XZ == 0 && YZ == 0) return new Vec3d(v.X / XX, v.Y / YY, v.Z / ZZ);
            double a = YY * ZZ - YZ * YZ, b = XZ * YZ - XY * ZZ, c = XY * YZ - XZ * YY;
            double all = XX * a + XY * b + XZ * c;
            return new Vec3d(
                a * v.X + b * v.Y + c * v.Z,
                b * v.X + (XX * ZZ - XZ * XZ) * v.Y + (XY * XZ - XX * YZ) * v.Z,
                c * v.X + (XY * XZ - XX * YZ) * v.Y + (XX * YY - XY * XY) * v.Z) / all;
        }
    }
}
