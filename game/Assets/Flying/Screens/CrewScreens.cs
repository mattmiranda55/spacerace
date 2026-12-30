using System;
using System.Collections.Generic;
using System.Linq;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceRace.Flying
{
    /// <summary>The working screens in a cabin. They're only drawn while someone can see them.</summary>
    public sealed class CrewScreens : IDisposable
    {
        private static readonly int Lamps = Shader.PropertyToID("_Lamps");
        /// <summary>Seconds between new pictures of the horizon, and of everything that changes more slowly.</summary>
        private const float HorizonEvery = 1 / 30f, RestEvery = 0.25f;

        private readonly ICabin _cabin;
        private readonly AttitudeSheet _attitude;
        private readonly OrbitSheet _orbit;
        private readonly CabinSheet _seats;
        private readonly ChecklistSheet _tablet = new ChecklistSheet();
        private readonly TodaySheet _today = new TodaySheet();
        private readonly StandbySheet _standby = new StandbySheet();
        private readonly Sheet[] _all;
        private readonly Material[] _before;
        private readonly List<Material> _own = new List<Material>();
        private Flight.Flight _flight = null!;
        private CrewReadout _crew = null!;
        private float _horizonAt, _restAt;
        private int _turn;
        private bool? _on;
        private double? _entersAt;

        public CrewScreens(ICabin cabin, Paints paints)
        {
            _cabin = cabin;
            _all = new Sheet[] { _attitude = new AttitudeSheet(paints), _orbit = new OrbitSheet(paints), _seats = new CabinSheet(paints), _tablet, _today, _standby };
            var names = new Dictionary<string, Sheet> { ["attitude"] = _attitude, ["orbit"] = _orbit, ["cabin"] = _seats, ["tablet"] = _tablet, ["timeline"] = _today, ["standby"] = _standby };
            _before = cabin.Screens.sharedMaterials;
            cabin.Screens.sharedMaterials = Array.ConvertAll(_before, paint =>
            {
                // The lettering on the buttons isn't a screen.
                if (!names.TryGetValue(paint.name.Replace("Screen ", ""), out Sheet sheet)) return paint;
                var own = new Material(paint);
                own.SetTexture(Lamps, sheet.Picture);
                _own.Add(own);
                return own;
            });
            On = false;
        }

        /// <summary>Someone sees them.</summary>
        public bool On
        {
            set
            {
                if (_on == value) return;
                _on = value;
                _horizonAt = _restAt = 0;
                _turn = 0;
                foreach (Sheet sheet in _all) sheet.On = value;
            }
        }

        /// <summary>Starts over with another flight.</summary>
        public void Follow(Flight.Flight flight)
        {
            _flight = flight;
            _crew = new CrewReadout(flight);
            _entersAt = null;
        }

        /// <param name="rocket">The rocket's own place in the scene.</param>
        /// <param name="today">What the timeline knows. It's only asked for when it's needed.</param>
        public void Show(Aboard now, Transform rocket, Func<IEnumerable<Milestone>> today)
        {
            _crew.Watch(now);
            if (_on != true) return;
            float time = Time.unscaledTime;
            if (time >= _horizonAt)
            {
                _horizonAt = time + HorizonEvery;
                Vec3d head = ToUnity.Back(Quaternion.Inverse(rocket.rotation) * (_cabin.Cabin.rotation * SeatedCrew.HeadUp(_cabin)));
                _attitude.Show(_crew, _flight, head);
                _standby.Show(_flight, head);
            }
            // The first time all at once, and after that one after another.
            if (time < _restAt) return;
            bool all = _restAt == 0;
            _restAt = time + RestEvery / 4;
            int turn = _turn++ % 4;
            if (all || turn == 0)
            {
                var route = new Route(_flight, _crew.Burn);
                _entersAt = route.EntersAt;
                _orbit.Show(_crew, _flight, route);
            }
            if (all || turn == 1) _seats.Show(_crew, _flight);
            if (all || turn == 2) _tablet.Show(_crew);
            if (all || turn == 3) _today.Show(_crew, _crew.Today(today(), _entersAt));
        }

        public void Dispose()
        {
            if (_cabin.Screens != null) _cabin.Screens.sharedMaterials = _before;
            foreach (Material own in _own) Object.Destroy(own);
            foreach (Sheet sheet in _all) sheet.Dispose();
        }
    }
}
