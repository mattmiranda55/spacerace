using System;
using System.Collections.Generic;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Menus;
using UnityEngine;

namespace SpaceRace.Flying
{
    /// <summary>
    /// Someone out of their seat. In the ship they pull themselves along by whatever is in reach. Outside they fly on their suit's own jets, or on a jet pack that they
    /// get into where it hangs. On the outside of a station their hands work too, and use no gas. Places are the cabin's own.
    /// </summary>
    public sealed class Afloat : IDisposable
    {
        private const float LooksUp = 88 * Mathf.Deg2Rad;
        /// <summary>Getting into a jet pack takes them in front of it and then back into it. Each part takes this many seconds, and starts this far ahead of it, in meters.</summary>
        private const float ToFront = 1.3f, IntoPlace = 1.2f, Ahead = 0.8f;
        /// <summary>How big around someone with a jet pack on is, in meters, and how quickly they get there once there's room.</summary>
        private const float WithPack = 0.45f, Grows = 0.4f;
        /// <summary>From how close they take hold of something outside, in meters. They let go a little farther away.</summary>
        private const double Grabs = 0.85;

        /// <summary>A stretch that they glide along by themselves.</summary>
        private readonly struct Glide
        {
            public readonly Vector3 To;
            public readonly float Takes;
            /// <summary>What happens at the end, or null.</summary>
            public readonly Action? Then;
            public Glide(Vector3 to, float takes, Action? then) { (To, Takes, Then) = (to, takes, then); }
        }

        public readonly Rooms Rooms;
        private readonly IMothership _ship;
        private readonly Rooms.FromTheRocket _hull;
        private readonly Queue<Glide> _glides = new Queue<Glide>();
        private Vector3 _glidesFrom;
        private float _glided, _turnsFrom, _upFrom, _turnsTo, _upTo;
        private Vector3 _outAt, _outVelocity;

        public Floater Floater { get; private set; }
        /// <summary>They wear the spacewalk suit, so they can go outside.</summary>
        public bool Suited { get; private set; }
        /// <summary>The jet pack they wear, or -1.</summary>
        public int Pack { get; private set; } = -1;
        /// <summary>Which way they look, in radians: to the right of the way from the windows into the cabin, and up.</summary>
        public float Turn, Up;
        /// <summary>Which way they think is up, as a turn from the cabin's own. Another room can have another, and then they roll over to it.</summary>
        public Quaternion Stands { get; private set; } = Quaternion.identity;
        private Quaternion _upright = Quaternion.identity;
        /// <summary>How far they still have to roll, in degrees, and how quickly they do.</summary>
        private float _rolls;
        private const float RollsOver = 2.2f;

        /// <summary>Keeps their eyes on the same thing while up becomes another way.</summary>
        private void StandBy(Quaternion upright, float seconds)
        {
            Quaternion Straight() => _upright * Quaternion.Euler(-Up * Mathf.Rad2Deg, Turn * Mathf.Rad2Deg, 0);
            if (Quaternion.Angle(upright, _upright) > 1)
            {
                Vector3 over = Looks * Vector3.up, ahead = Quaternion.Inverse(upright) * (Looks * Vector3.forward);
                (_upright, Turn, Up) = (upright, Mathf.Atan2(ahead.x, ahead.z), Mathf.Clamp(Mathf.Asin(Mathf.Clamp(ahead.y, -1, 1)), -LooksUp, LooksUp));
                _rolls = Vector3.SignedAngle(Straight() * Vector3.up, over, Straight() * Vector3.forward);
            }
            _rolls = Mathf.Abs(_rolls) < 0.05f ? 0 : _rolls * Mathf.Exp(-RollsOver * seconds);
            Stands = _rolls == 0 ? _upright : Quaternion.AngleAxis(_rolls, Straight() * Vector3.forward) * _upright;
        }

        public Afloat(Rooms rooms, IMothership ship, Vector3 at, Vector3 looks)
        {
            (Rooms, _ship) = (rooms, ship);
            _hull = new Rooms.FromTheRocket(rooms);
            (Turn, Up) = (Mathf.Atan2(looks.x, looks.z), Mathf.Asin(Mathf.Clamp(looks.y, -1, 1)));
            Floater = new Floater(rooms, Rooms.Of(at));
        }

        /// <summary>The suit lockers are close enough to change at.</summary>
        public bool AtLockers => !Flies && Rooms.AtLockers(At);

        /// <summary>They changed into the spacewalk suit, or out of it.</summary>
        /// <param name="outside">The ship's outside, for them to bump into.</param>
        public void Wear(bool spacewalkSuit, IEnumerable<MeshFilter> outside)
        {
            Suited = spacewalkSuit;
            Rooms.ChangesSuit(At);
            if (Suited) Rooms.AddOutside(outside);
        }

        /// <summary>They're on their own way round the planet, pushed by jets.</summary>
        public bool Flies => Walker != null;
        private Spacewalker? _walker;
        public Spacewalker? Walker => _walker;
        /// <summary>Whether the jets stop them by themselves. They keep that while they hold on to something.</summary>
        private bool _assist = Settings.Assist.On;
        /// <summary>They're outside the ship.</summary>
        public bool Out { get; private set; }
        /// <summary>They hold on to something, or could.</summary>
        public bool Holds => !Flies && !Gliding && Ride == null && Floater.Holds;
        /// <summary>They're getting into a jet pack or out of it.</summary>
        public bool Gliding => _glides.Count > 0;
        /// <summary>1 where the lamps inside reach them, and 0 out in space.</summary>
        public float Indoors => Rooms.Indoors(At);
        /// <summary>How far they are from the way in, in meters.</summary>
        public double ToDoor => Rooms.ToDoor(At);

        /// <summary>The jet pack they could get into from here, or the hanger they could hang theirs on. -1 if there's none.</summary>
        public int PackNear
        {
            get
            {
                if (!Suited || Gliding || Out) return -1;
                int near = Rooms.PackNear(At);
                // Each goes back where it came from.
                return Pack >= 0 && near != Pack ? -1 : near;
            }
        }

        /// <summary>Gets into the jet pack that's near, or hangs it back.</summary>
        /// <param name="packs">All that hang here, or did.</param>
        public void UsePack(JetPack[] packs)
        {
            int pack = PackNear;
            if (pack < 0) return;
            var (place, ahead) = Rooms.Hanger(pack);
            Vector3 front = place + ahead * Ahead, way = Quaternion.Inverse(_upright) * ahead;
            bool takes = Pack < 0;
            if (Flies) StopFlying();
            Rooms.Radius = (float)Floater.Radius;
            _glides.Enqueue(new Glide(front, ToFront, null));
            _glides.Enqueue(new Glide(place, IntoPlace, () =>
            {
                Pack = takes ? pack : -1;
                if (takes) Fly(packs[pack], place, Vector3.zero);
            }));
            if (!takes) _glides.Enqueue(new Glide(front, IntoPlace, null));
            (_turnsTo, _upTo) = (Mathf.Atan2(way.x, way.z), 0);
            StartGlide(At);
        }

        /// <summary>The robot arm's controls, while they hold those. They stay where they are then.</summary>
        public Rooms.Console? Console { get; private set; }
        /// <summary>At first they look a little down, at the screens, in radians.</summary>
        private const float ToScreens = -0.22f;

        /// <summary>Goes to the controls that are in reach and takes hold of them, or lets go again.</summary>
        public void TakeControls(Rooms.Console? console)
        {
            Console = console;
            if (console == null) return;
            StandBy(console.Stands, 0);
            _glides.Enqueue(new Glide(console.Eyes, ToFront, null));
            (_turnsTo, _upTo) = (0, ToScreens);
            StartGlide(At);
        }

        /// <summary>The robot arm they ride on, from when they reach for its plate until that hangs on the hull again.</summary>
        public ArmRide? Ride { get; private set; }
        /// <summary>Their boots are in its straps.</summary>
        public bool Strapped { get; private set; }
        /// <summary>They have the plate in their hands.</summary>
        public bool Carries { get; private set; }
        /// <summary>They carry it this far in front of their eyes, in meters.</summary>
        public const float InFront = 0.6f;
        /// <summary>How far they can turn to the side with their boots in it, in radians.</summary>
        private const float TurnsAside = 125 * Mathf.Deg2Rad;
        private Vector3 _rideAt;
        /// <summary>How far the picture is from the last step but one to the last, for what goes along with the plate.</summary>
        public double Part { get; private set; } = 1;
        /// <summary>They're getting off.</summary>
        private bool _leaves;

        /// <summary>Takes the plate off the hull, brings it to the arm's hand, and gets on.</summary>
        public void GetOn(ArmRide ride)
        {
            if (Flies) StopFlying();
            Ride = ride;
            var (at, up, _) = ride.Place(1);
            (_turnsTo, _upTo) = Toward(-up);
            _glides.Enqueue(new Glide(at + up * InFront, ToFront, () =>
            {
                ride.Take();
                Carries = true;
            }));
            StartGlide(At);
        }

        /// <summary>Gets off again and hangs the plate back.</summary>
        public void GetOff()
        {
            if (Ride == null || !Strapped) return;
            var (at, up, _) = Ride.Place(1);
            Floater = new Floater(Rooms, Rooms.Of(At));
            (Strapped, _leaves) = (false, true);
            StandBy(Rooms.Upright(At), 0);
            (_turnsTo, _upTo) = Toward(-up);
            _glides.Enqueue(new Glide(at + up * InFront, IntoPlace, () =>
            {
                Ride.GiveBack();
                Carries = true;
            }));
            StartGlide(At);
        }

        /// <summary>How to look some way, as <see cref="Turn"/> and <see cref="Up"/>.</summary>
        private (float turn, float up) Toward(Vector3 way)
        {
            way = Quaternion.Inverse(_upright) * way.normalized;
            return (Mathf.Atan2(way.x, way.z), Mathf.Clamp(Mathf.Asin(Mathf.Clamp(way.y, -1, 1)), -LooksUp, LooksUp));
        }

        /// <summary>Goes wherever the plate goes, in front of it or on it.</summary>
        private void GoWithPlate(double part)
        {
            Part = part;
            var (at, up, ahead) = Ride!.Place(part);
            if (Strapped)
            {
                _rideAt = Eyes(at, up, ahead, Turn, Up);
                return;
            }
            Floater = new Floater(Rooms, Rooms.Of(at + up * InFront));
            (Turn, Up) = Toward(-up);
            if (Ride.Moves) return;
            Carries = false;
            if (!Ride.Held)
            {
                (Ride, _leaves) = (null, false);
                return;
            }
            StandBy(Quaternion.LookRotation(ahead, up), 0);
            (_turnsTo, _upTo) = (0, 0);
            _glides.Enqueue(new Glide(Eyes(at, up, ahead, 0, 0), ToFront, () =>
            {
                Strapped = true;
                GoWithPlate(1);
            }));
            StartGlide(At);
        }

        /// <summary>Where the eyes are of someone who stands on the plate.</summary>
        private static Vector3 Eyes(Vector3 at, Vector3 up, Vector3 ahead, float turn, float looksUp) =>
            at + Quaternion.LookRotation(ahead, up) * (AstronautMover.NeckAtRest + Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0) * AstronautMover.EyesFromNeck(looksUp));

        private void StartGlide(Vector3 from) => (_glidesFrom, _glided, _turnsFrom, _upFrom) = (from, 0, Turn, Up);

        private void GlideOn(float seconds)
        {
            Glide now = _glides.Peek();
            _glided += seconds;
            float there = Mathf.SmoothStep(0, 1, _glided / now.Takes);
            Turn = Mathf.LerpAngle(_turnsFrom * Mathf.Rad2Deg, _turnsTo * Mathf.Rad2Deg, there) * Mathf.Deg2Rad;
            Up = Mathf.Lerp(_upFrom, _upTo, there);
            Floater = new Floater(Rooms, Rooms.Of(Vector3.Lerp(_glidesFrom, now.To, there)));
            if (_glided < now.Takes) return;
            _glides.Dequeue();
            now.Then?.Invoke();
            StartGlide(now.To);
        }

        /// <summary>How they stand on the plate, or are about to. Null if they don't.</summary>
        private Quaternion? OnPlate
        {
            get
            {
                if (Ride == null || !Ride.Held || Carries || !(Strapped || Gliding) || _leaves) return null;
                var (_, up, ahead) = Ride.Place(1);
                return Quaternion.LookRotation(ahead, up);
            }
        }

        /// <param name="part">How far the picture is from the last step of the flight but one to the last.</param>
        /// <param name="mayLeave">The way out is open and stays that way.</param>
        /// <param name="wanted">To the right, up and ahead of where they look, up to one long.</param>
        public void Move(double part, bool mayLeave, Vector3 wanted, float seconds)
        {
            if (Flies) ReadWalker(part);
            bool holdsOn = Pack < 0 && Rooms.HasHandholds;
            Out = Out ? !Rooms.Returns(At) : (Flies || holdsOn && Suited && mayLeave) && Rooms.Leaves(At);
            _ship.Away = Out;
            Rooms.Follow(this, mayLeave);
            StandBy(Console?.Stands ?? OnPlate ?? Rooms.Upright(At), seconds);
            if (Gliding)
            {
                Wanted = Vector3.zero;
                GlideOn(seconds);
                return;
            }
            if (Console != null || Ride != null)
            {
                Wanted = Vector3.zero;
                if (Ride != null) GoWithPlate(part);
                return;
            }
            Wanted = wanted;
            Vector3 way = Stands * (Quaternion.Euler(0, Turn * Mathf.Rad2Deg, 0) * (Quaternion.Euler(-Up * Mathf.Rad2Deg, 0, 0) * Vector3.forward * wanted.z + Vector3.right * wanted.x) + Vector3.up * wanted.y);
            way = Vector3.ClampMagnitude(way, 1);
            if (Flies)
            {
                Walker!.Wanted = ToUnity.Back(Rooms.ToRocket.MultiplyVector(way));
                if (Pack < 0 && (!Out || holdsOn && Rooms.Touches(At, (float)Grabs))) StopFlying();
                else if (Pack >= 0 && Rooms.Radius < WithPack && !Rooms.Touches(At, Rooms.Radius + 0.05f)) Rooms.Radius = Mathf.Min(Rooms.Radius + Grows * seconds, WithPack);
                return;
            }
            Vector3 aside = Rooms.OutOfTheWay(At);
            Floater.Advance(seconds, Rooms.Of(aside != Vector3.zero ? aside : way));
            if (holdsOn ? !Out || Floater.Holds : !Suited || !mayLeave || !Rooms.Leaves(At)) return;
            _ship.Away = Out = true;
            Fly(_ship.SuitJets, At, Velocity);
        }

        /// <summary>From here on they're on their own way round the planet.</summary>
        private void Fly(JetPack jets, Vector3 at, Vector3 velocity)
        {
            Vec3d place = ToUnity.Back(Rooms.ToRocket.MultiplyPoint3x4(at)), drift = ToUnity.Back(Rooms.ToRocket.MultiplyVector(velocity));
            _ship.Outside = _walker = new Spacewalker(_ship.Ship, _hull, place, drift, jets) { Assist = _assist };
            ReadWalker(1);
        }

        /// <summary>They have something to hold on to again.</summary>
        private void StopFlying()
        {
            _assist = Walker!.Assist;
            _ship.Outside = _walker = null;
            Floater = new Floater(Rooms, Rooms.Of(_outAt), Rooms.Of(_outVelocity));
        }

        private void ReadWalker(double part)
        {
            _outAt = Rooms.FromRocket.MultiplyPoint3x4(ToUnity.Vector(Walker!.At(part)));
            _outVelocity = Rooms.FromRocket.MultiplyVector(ToUnity.Vector(Walker.Drift));
        }

        /// <param name="looked">How far they looked right and up since the last frame, in radians.</param>
        public void Look(Vector2 looked)
        {
            if (Gliding || Carries) return;
            Turn += looked.x;
            if (Strapped) Turn = Mathf.Clamp(Turn, -TurnsAside, TurnsAside);
            Up = Mathf.Clamp(Up + looked.y, -LooksUp, LooksUp);
        }

        /// <summary>Where they're pulling themselves, the way it was asked for.</summary>
        public Vector3 Wanted { get; private set; }
        public Vector3 At => Strapped ? _rideAt : Flies ? _outAt : Rooms.Of(Floater.Middle);
        public Vector3 Velocity => Ride != null ? Vector3.zero : Flies ? _outVelocity : Rooms.Of(Floater.Velocity);
        public Quaternion Looks => Stands * Quaternion.Euler(-Up * Mathf.Rad2Deg, Turn * Mathf.Rad2Deg, 0);

        public void Dispose()
        {
            (_ship.Outside, _ship.Away) = (null, false);
            Rooms.Dispose();
        }
    }
}
