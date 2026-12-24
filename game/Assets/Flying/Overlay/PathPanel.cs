using System;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine.UIElements;

namespace SpaceRace.Flying
{
    /// <summary>The highest and lowest points of a rocket's path, in the right corner when there's only one craft.</summary>
    public sealed class PathPanel : VisualElement
    {
        private readonly Dial _highest = Dial.Height("APOAPSIS", 140), _lowest = Dial.Height("PERIAPSIS", 304);

        public PathPanel()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("overlay-side");
            AddToClassList("right");
            Add(_highest);
            Add(_lowest);
        }

        public void Show(Flight.Flight flight)
        {
            bool flying = flight.State.Phase == FlightPhase.Flying;
            EnableInClassList("waiting", !flying);
            _highest.ShowHeight(flying ? Math.Max(Ascent.Apoapsis(flight), 0) : 0, null);
            _lowest.ShowHeight(flying ? Math.Max(Ascent.Periapsis(flight), 0) : 0, null);
        }
    }
}
