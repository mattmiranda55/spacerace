using System.Collections;
using SpaceRace.Building;
using SpaceRace.Drawing;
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

        /// <summary>A picture from somewhere round the rocket. It looks at a height above the rocket's engines, in meters, and the turn is in degrees.</summary>
        protected IEnumerator From(string name, double distance, double pitch, double height, double turn)
        {
            ChaseCamera chase = Flight!.View.Chase;
            // The flight moves the camera's middle back every frame, so it's set for as long as the picture takes.
            void Aim()
            {
                chase.Distance = distance;
                chase.Pitch = pitch;
                chase.Yaw = turn * Constants.Degree;
                chase.Focus = height;
            }
            for (int i = 0; i < 2; i++) { Aim(); yield return null; }
            Aim();
            yield return Picture(name);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
