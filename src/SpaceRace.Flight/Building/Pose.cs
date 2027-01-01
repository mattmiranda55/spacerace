namespace SpaceRace.Flight
{
    /// <summary>Where something is and which way it's turned.</summary>
    public readonly struct Pose
    {
        public readonly Vec3d At;
        public readonly Quatd Turn;

        public Pose(Vec3d at, Quatd turn) { At = at; Turn = turn; }

        public static readonly Pose Origin = new Pose(Vec3d.Zero, Quatd.Identity);

        /// <summary>Turned so its Y and its X point these ways, which are square to each other.</summary>
        public static Quatd Facing(Vec3d y, Vec3d x)
        {
            Quatd turned = Quatd.Between(Vec3d.UnitY, y);
            Vec3d side = turned.InverseRotate(x);
            return (turned * Quatd.FromAxisAngle(Vec3d.UnitY, System.Math.Atan2(-side.Z, side.X))).Normalized;
        }

        public Pose Inverse => new Pose(Turn.Inverse.Rotate(-At), Turn.Inverse);

        public Vec3d Point(Vec3d own) => At + Turn.Rotate(own);
        public Vec3d Own(Vec3d point) => Turn.Inverse.Rotate(point - At);

        /// <summary>The second pose, given in the first one's own directions.</summary>
        public static Pose operator *(Pose a, Pose b) => new Pose(a.Point(b.At), (a.Turn * b.Turn).Normalized);
    }
}
