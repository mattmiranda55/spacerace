using System;

namespace SpaceRace.Flight
{
    /// <summary>A way out of a station's room, through one of its ports. Its hatch opens by itself for someone who comes close, as long as there's air on the other side.</summary>
    public sealed class Doorway
    {
        /// <summary>Seconds that a hatch takes to open.</summary>
        public const double Takes = 1.6;
        /// <summary>From how close a hatch opens for someone, in meters. One that swings into the room opens sooner, so it's out of the way. It shuts again a little farther away.</summary>
        private const double SlidesFrom = 1.35, SwingsFrom = 2.4, ShutsAfter = 0.35;

        public readonly StationPart Part;
        public readonly int Port;
        /// <summary>Null if there's always a way through.</summary>
        public readonly HatchSpec? Hatch;
        /// <summary>The port in the station's axes. Y points into the room.</summary>
        internal readonly Pose Place;
        private readonly Vec3d _at;

        /// <summary>Another part is joined here for good.</summary>
        public bool Joined { get; internal set; }
        /// <summary>A capsule with people in it is docked here, and there's air between the two.</summary>
        public bool Visited { get; internal set; }
        /// <summary>The way into the room on the other side, or null if there's no room there.</summary>
        public Doorway? Other { get; internal set; }
        /// <summary>From 0 for shut to 1.</summary>
        public double Open { get; private set; }

        internal Doorway(StationPart part, int port)
        {
            (Part, Port, Place) = (part, port, part.Pose * part.Module.PortIn(port));
            Hatch = part.Module.Room!.Hatches.Find(hatch => hatch.Port == port);
            _at = Place.Point(new Vec3d(0, Hatch?.In ?? 0, 0));
        }

        private bool LeadsOn => Part.Livable && (Visited || Other != null && Other.Part.Livable);

        /// <param name="someone">Where someone is who floats around in the station, in its axes. Null for nobody.</param>
        internal void Step(double dt, Vec3d? someone)
        {
            double near = (Hatch?.Swings == true ? SwingsFrom : SlidesFrom) + (Open > 0 ? ShutsAfter : 0);
            bool opens = LeadsOn && (Hatch == null || someone is Vec3d at && (at - _at).Length < near);
            Open = Hatch == null ? opens ? 1 : 0 : Math.Clamp(Open + (opens ? dt : -dt) / Takes, 0, 1);
        }
    }
}
