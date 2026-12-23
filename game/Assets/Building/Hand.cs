using System.Collections.Generic;
using SpaceRace.Flight;
using UnityEngine;

namespace SpaceRace.Building
{
    /// <summary>What the player is holding: a part and everything stuck to it.</summary>
    public sealed class Hand
    {
        public IReadOnlyList<CraftPart> Branch;
        /// <summary>The start of the rocket was picked up, so it starts it again when it's put down.</summary>
        public readonly bool WasStart;
        /// <summary>The workshop before this was picked up.</summary>
        public readonly Craft Before;
        /// <summary>Where the mouse was when it was picked up.</summary>
        public readonly Vector2 From;
        public Quatd Twist;
        /// <summary>The point of the first part that stays under the mouse.</summary>
        public readonly Vec3d Grip;

        public CraftPart First => Branch[0];

        public Hand(IReadOnlyList<CraftPart> branch, Craft before, Vector2 from, bool wasStart, Vec3d? grip = null)
        {
            Branch = branch;
            Before = before;
            From = from;
            WasStart = wasStart;
            Twist = First.Twist;
            Grip = grip ?? new Vec3d(0, First.Spec.Length / 2, 0);
        }
    }
}
