using System.Collections;
using SpaceRace.Building;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Menus;

namespace SpaceRace.Base
{
    /// <summary>A run that builds something in the VAB and flies it.</summary>
    public abstract class VabRun : ScreenMeasure
    {
        protected VabFlight? Flight { get; private set; }
        protected Workshop Shop { get; private set; } = null!;

        protected BuiltLaunch Built => Flight!.Built;
        protected BuiltFlight Rocket => Built.Rocket;

        public override void Take(HandFlight flight)
        {
            base.Take(flight);
            Flight = flight as VabFlight;
        }

        protected IEnumerator AtVab()
        {
            yield return Until("the VAB", () => FindAnyObjectByType<Workshop>() != null && !LoadingScreen.Covering);
            Shop = FindAnyObjectByType<Workshop>();
            yield return Frames(30);
        }

        protected IEnumerator ToThePad()
        {
            Flight = null;
            yield return ClickWithMouse("Launch");
            yield return Until("the pad", () => Flight != null && Flight.Built != null && !LoadingScreen.Covering);
            yield return Frames(20);
        }

        protected IEnumerator FlyTo(double time)
        {
            while (Built.Time < time) yield return null;
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
