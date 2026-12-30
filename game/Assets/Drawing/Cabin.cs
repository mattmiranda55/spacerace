using UnityEngine;

namespace SpaceRace.Drawing
{
    /// <summary>A seat for someone in a launch suit: where their hips are in the cabin, and how it's turned. Facing the cabin's +Z, upright, is no turn at all.</summary>
    public readonly struct Seat
    {
        public readonly Vector3 At;
        public readonly Quaternion Turn;
        public Seat(Vector3 at, Quaternion turn) { At = at; Turn = turn; }
    }

    /// <summary>The inside of a ship with a seat for the player.</summary>
    public interface ICabin
    {
        /// <summary>Y is up from the floor.</summary>
        Transform Cabin { get; }
        Seat Seat { get; }
        /// <summary>The panes of all its screens. What's on one is the picture of its material, "Screen" and a name.</summary>
        Renderer Screens { get; }
        /// <summary>Whether it shows. From farther away its windows are dark.</summary>
        void Inside(bool shows);
    }
}
