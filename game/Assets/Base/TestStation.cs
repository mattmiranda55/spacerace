using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Flight;
using SpaceRace.Flying;

namespace SpaceRace.Base
{
    /// <summary>Stations that are already up there when a run starts.</summary>
    internal static class TestStation
    {
        /// <summary>One with every kind of room, 110 km up. The port at the bottom of the node is free. An arm goes where the window can see it.</summary>
        public static Station EveryRoom(bool withArm, out Dictionary<string, Pose> at)
        {
            var joins = new List<(string, string, int)> { ("lab_short", "node", 1), ("living_room", "lab_short", 1), ("side_room", "node", withArm ? 5 : 2), ("lab_long", "node", 4), ("window", "node", 3) };
            if (withArm) joins.Add(("arm", "node", 2));
            return Of(joins, out at);
        }

        /// <summary>A small one: a lab on top of a node, and a robot arm on the node's side.</summary>
        public static Station WithArm() => Of(new[] { ("lab_short", "node", 1), ("arm", "node", 5) }, out _);

        /// <param name="joins">Which part goes on which port of another one. Each goes in with its own first port, and the node is there already.</param>
        /// <param name="at">Where each of them is.</param>
        private static Station Of(IEnumerable<(string part, string on, int port)> joins, out Dictionary<string, Pose> at)
        {
            var places = new Dictionary<string, Pose> { ["node"] = Pose.Origin };
            foreach (var (part, on, port) in joins)
                places[part] = places[on] * CareerGame.Parts.Part("station_" + on).Module!.PortOut(port) * CareerGame.Parts.Part("station_" + part).Module!.PortIn(0).Inverse;
            at = places;
            string all = string.Join(", ", places.Select(part => FormattableString.Invariant($"{{\"Id\": \"station_{part.Key}\", \"At\": [{part.Value.At.X}, {part.Value.At.Y}, {part.Value.At.Z}], \"Turn\": [{part.Value.Turn.W}, {part.Value.Turn.X}, {part.Value.Turn.Y}, {part.Value.Turn.Z}]}}")));
            return StationSave.Read($"{{\"Time\": 0, \"Position\": [747100, 0, 0], \"Velocity\": [0, 1865, 1361], \"Parts\": [{all}]}}", CareerGame.Parts, CelestialBody.Earth);
        }
    }
}
