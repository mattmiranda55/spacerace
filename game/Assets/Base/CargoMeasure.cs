using System;
using System.Collections;
using SpaceRace.Drawing;
using SpaceRace.Flight;
using SpaceRace.Flying;
using SpaceRace.Measuring;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceRace.Base
{
    /// <summary>
    /// Opens the large ship's cargo door in orbit with the real keys, lets go of a stack of satellites and a big one, and then gets the
    /// player out of their seat to float down into the airlock and back.
    /// </summary>
    public sealed class CargoMeasure : VabRun
    {
        private sealed class Results : RunInfo
        {
            public FrameTimer.Speed Outside = new FrameTimer.Speed(), InTheAirlock = new FrameTimer.Speed(), WithTheStack = new FrameTimer.Speed();
            public int LetGo, MostHands;
            public double SecondsDown;
            public FrameTimer.Speed InThePack = new FrameTimer.Speed(), Spacewalk = new FrameTimer.Speed();
            public double GasUsed, Farthest, HeldStill, AirOutTook, AirInTook, HatchesBoth;
            public bool SuitOff, PackOn, WentOut, CameBackIn, PackBack;
            public bool KeptIn, BackInTheSeat, Shut, LostFocus, Passed;
        }

        private readonly Results _results = new Results();
        private int _held;
        private float _nextHeld;
        private CargoBay Bay => Built.Cargo!;
        private Cockpit Seat => Flight!.Cockpit!;
        private Vector3 At => Seat.Afloat!.At;

        /// <summary>From outside, turning with the ship. No turn looks at the door from straight ahead.</summary>
        private IEnumerator Outside(string name, double distance, double pitch, double turn, double up = 0) => From(name, distance, pitch, Middle + up, 180 + turn);
        private double Middle => Rocket.Built.Parts[Bay.Part].Pose.At.Y + 6;

        protected override IEnumerator Run()
        {
            RunInfo.RunFlatOut();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null;
            yield return ToOrbit(RocketPlan.Heavy);
            yield return Frames(60);
            Flight!.View.Chase.Bolted = true;
            double from = Built.Time;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hands") >= 0)
            {
                yield return FilmHands();
                _results.Passed = _results.MostHands == 2;
                _results.Save(SavePath);
                Application.Quit(_results.Passed ? 0 : 1);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-spacewalk") >= 0)
            {
                yield return Spacewalk();
                _results.LostFocus = LostFocus;
                _results.Passed = _results.SuitOff && _results.PackOn && _results.WentOut && _results.CameBackIn && _results.PackBack && _results.BackInTheSeat && _results.HeldStill < 0.1 && _results.HatchesBoth == 0;
                _results.Save(SavePath);
                Application.Quit(_results.Passed ? 0 : 1);
                yield break;
            }
            if (ToShow) yield return FilmDoor();
            else yield return Pictures();
            yield return FlyTo(Built.Time + 16);
            yield return TimeFrames(timed => _results.WithTheStack = timed);
            yield return Outside("08 all ten out", 45, 0.2, 70, -3);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + CargoBay.TrayTakes + 0.2);
            yield return Outside("09 middle tray", 16, 0.1, 30, -1);
            yield return FlyTo(Bay.Free[0].LetGoAt + 58);
            yield return Outside("10 stack unfolding", 60, 0.2, 100, -3);
            yield return Press(Key.X);
            from = Built.Time;
            yield return FlyTo(from + 5);
            yield return Outside("11 first one away", 18, 0.1, 50, 0);
            yield return FlyTo(from + 47);
            yield return Outside("12 its wings open", 40, 0.1, 60, 0);
            yield return TimeFrames(timed => _results.Outside = timed);
            _results.LetGo = Bay.Free.Count;

            yield return Press(Key.V);
            yield return Frames(5);
            yield return Picture("20 seated");
            yield return Press(Key.E);
            if (Seat.Afloat == null) throw new InvalidOperationException("E didn't get them out of the seat.");
            yield return Frames(30);
            yield return Picture("21 out of the seat");
            // Over the edge of the upper deck and down through the hatch in the floor.
            from = Time.time;
            yield return ToTheAirlock();
            _results.SecondsDown = Time.time - from;
            yield return Look("24 in the airlock", 270, 0);
            yield return TimeFrames(timed => _results.InTheAirlock = timed);
            // Nobody gets any farther in the launch suit.
            yield return Press(Key.E);
            yield return Frames(60);
            _results.KeptIn = !Built.Airlock!.Empties && Built.Airlock.Air.Pressure == AirRoom.Full;
            yield return Picture("25 needs the other suit");
            yield return BackToTheSeat();
            yield return Press(Key.E);
            yield return Frames(35);
            _results.BackInTheSeat = Seat.Afloat == null && Seat.Inside;
            yield return Picture("29 seated again");
            yield return Press(Key.V);
            yield return Press(Key.C);
            yield return FlyTo(Built.Time + CargoBay.TrayTakes + CargoBay.DoorTakes + 0.5);
            yield return Outside("30 shut again", 30, 0.1, 25);
            _results.Shut = Bay.Door(Rocket.State.Time) == 0 && !Bay.Opens;
            _results.LostFocus = LostFocus;
            _results.Passed = _results.LetGo == CargoHold.Plates + 1 && _results.KeptIn && _results.BackInTheSeat && _results.Shut;
            _results.Save(SavePath);
            Debug.Log($"The cargo bay {(_results.Passed ? "worked" : "FAILED")}: {SavePath}");
            Application.Quit(_results.Passed ? 0 : 1);
        }

        private IEnumerator Pictures()
        {
            yield return Outside("01 shut", 30, 0.1, 25);
            yield return Press(Key.C);
            double from = Built.Time;
            yield return FlyTo(from + 3.6);
            yield return Outside("02 pops out", 14, 0.1, 35, 3);
            yield return FlyTo(from + 7);
            yield return Outside("03 half open", 24, 0.1, 25);
            yield return FlyTo(from + CargoBay.DoorTakes + 0.2);
            yield return Outside("04 open", 24, 0.05, 0);
            yield return Outside("05 open from the side", 30, 0.25, 50);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + CargoBay.TrayTakes + 0.2);
            yield return Outside("06 stack out", 20, 0.15, 40, -4);
            yield return Press(Key.X);
            yield return FlyTo(Built.Time + 9);
            yield return Outside("07 stack leaving", 26, 0.15, 60, -3);
        }

        private IEnumerator ToTheMainFloor()
        {
            yield return FloatTo(new Vector3(-1.2f, 4, 1.7f));
            yield return FloatTo(new Vector3(-0.5f, 1.75f, 1.6f));
            // The hatch stands up on this side.
            yield return FloatTo(new Vector3(-1.4f, 1.6f, 0.2f));
        }

        private IEnumerator ToTheAirlock()
        {
            yield return ToTheMainFloor();
            yield return FloatTo(new Vector3(0, 1.5f, -0.3f));
            yield return Frames(40);
            yield return Look("23 hatch", 0, -70);
            yield return FloatTo(new Vector3(0, -1.2f, -0.2f));
        }

        private IEnumerator BackToTheSeat()
        {
            yield return FloatTo(new Vector3(0, 1.6f, -0.3f));
            yield return FloatTo(new Vector3(-1.4f, 1.6f, 0.2f));
            yield return FloatTo(new Vector3(-0.5f, 1.55f, 1.6f));
            yield return FloatTo(new Vector3(-1.2f, 4, 1.7f));
            yield return FloatTo(new Vector3(-0.42f, 4.4f, -2.2f));
        }

        /// <summary>Waits for the airlock, and notes whether both of its hatches were ever open.</summary>
        private IEnumerator Airlock(string what, Func<Airlock, bool> done, Action<double>? took = null)
        {
            double from = Built.Time;
            Airlock room = Built.Airlock!;
            while (!done(room))
            {
                _results.HatchesBoth = Math.Max(_results.HatchesBoth, Math.Min(room.Upper, room.Lower));
                yield return null;
                if (Built.Time - from > 90) throw new InvalidOperationException($"The airlock never got to {what}: {room.Air.Pressure:F0} Pa, hatches {room.Upper:F2} and {room.Lower:F2}, they're at {At:F2}.");
            }
            took?.Invoke(Built.Time - from);
        }

        /// <summary>Down to the lockers for the other suit, through the airlock, into a jet pack, out through the cargo door, round the ship to its windows, and all the way back.</summary>
        private IEnumerator Spacewalk()
        {
            yield return Press(Key.C);
            yield return Press(Key.V);
            yield return Press(Key.E);
            yield return ToTheMainFloor();
            yield return FloatTo(new Vector3(0, 1.5f, -0.7f));
            yield return Look("50 at the lockers", 180, -5);
            yield return Press(Key.E);
            yield return Frames(60);
            if (!Seat.Afloat!.Suited) throw new InvalidOperationException("E at the lockers didn't change the suit.");
            // Off and on again.
            yield return Press(Key.E);
            yield return Frames(60);
            _results.SuitOff = !Seat.Afloat.Suited;
            yield return Press(Key.E);
            yield return Frames(60);
            yield return FloatTo(new Vector3(0, 1.4f, -0.2f));
            yield return Look("51 the upper hatch", 0, -65);
            yield return FloatTo(new Vector3(0, -1.2f, -0.1f));
            yield return Look("52 in the airlock", 270, -5);
            yield return Press(Key.E);
            yield return Airlock("letting air out", room => room.Air.Pressure < 60_000);
            yield return Look("53 air going out", 270, -5);
            yield return Look("53 lower hatch shut", 0, -60);
            yield return Airlock("an open lower hatch", room => room.Lower == 1, took => _results.AirOutTook = took);
            yield return Look("54 lower hatch open", 0, -75);
            yield return FloatTo(new Vector3(0, -3.6f, -0.15f));
            yield return FloatTo(new Vector3(-1.0f, -3.4f, -1.0f));
            yield return Look("55 jet pack on its hanger", 345, -15);
            yield return Look("55 up at the airlock", 30, 50);
            yield return Press(Key.E);
            yield return Until("the jet pack", () => Seat.Afloat.Pack >= 0 && !Seat.Afloat.Gliding, 10);
            _results.PackOn = Seat.Flies && !Seat.Out;
            yield return Frames(30);
            yield return Look("56 in the jet pack", 180, -10);
            yield return Look("56 the sticks", 180, -62);
            yield return TimeFrames(timed => _results.InThePack = timed);
            yield return Walk("out", 0, new Vector3(-1.65f, -3.4f, -0.5f), new Vector3(-1.95f, -5.2f, -1.2f), new Vector3(-1.87f, -5.4f, -3.4f), new Vector3(-1.6f, -5.6f, -5.4f), new Vector3(0, -7, -11));
            _results.WentOut = Seat.Out;
            yield return Look("57 back at the door", 0, 0);
            yield return Look("57 own body", 0, -65);
            yield return Press(Key.V);
            yield return Look("58 from behind", 0, 0);
            yield return Look("58 from behind and the side", 70, -10);
            yield return Press(Key.V);
            Vector3 stays = At;
            for (float t = 0; t < 4; t += Time.deltaTime) yield return null;
            _results.HeldStill = Vector3.Distance(At, stays);
            yield return Walk("windows", 0, new Vector3(0, 0, -11), new Vector3(0, 3.5f, -7.5f));
            yield return Look("59 in at the windows", 0, 0);
            yield return Walk("far", 1, new Vector3(-6, 2, -22));
            yield return Press(Key.V);
            yield return Look("60 whole ship from behind", 15, -10);
            yield return Press(Key.V);
            yield return Look("60 the planet", 160, -40);
            yield return TimeFrames(timed => _results.Spacewalk = timed);
            _results.GasUsed = Built.Packs[0].FullTank - Seat.Afloat.Walker!.Pack.Gas;
            yield return Walk("home", 0, new Vector3(-1.7f, -5.6f, -9), new Vector3(-1.87f, -5.4f, -3.4f), new Vector3(-1.95f, -5.2f, -1.2f), new Vector3(-1.6f, -3.6f, -0.8f));
            _results.CameBackIn = !Seat.Out && Seat.Flies;
            yield return Press(Key.E);
            yield return Until("the hanger", () => Seat.Afloat.Pack < 0 && !Seat.Afloat.Gliding, 10);
            _results.PackBack = !Seat.Flies && Built.Outside == null;
            yield return Look("61 pack hung back", 30, -10);
            yield return FloatTo(new Vector3(-0.2f, -3.6f, -0.4f));
            yield return FloatTo(new Vector3(0, -1.0f, -0.2f));
            yield return Press(Key.E);
            yield return Airlock("an open upper hatch", room => room.Upper == 1, took => _results.AirInTook = took);
            yield return Look("62 upper hatch open", 0, 75);
            yield return FloatTo(new Vector3(0, 1.5f, -0.7f));
            yield return Press(Key.E);
            yield return Frames(60);
            yield return BackToTheSeat();
            yield return Press(Key.E);
            yield return Frames(35);
            _results.BackInTheSeat = Seat.Afloat == null && Seat.Inside;
            yield return Picture("63 seated again");
        }

        /// <summary>Along a path with the jet pack, looking where they go, and slowing down for each corner. With -film it makes a film of it.</summary>
        private IEnumerator Walk(string name, float wait, params Vector3[] path)
        {
            int next = 0;
            float started = Time.time, there = 0;
            void Steer()
            {
                if (next == path.Length)
                {
                    Hold();
                    return;
                }
                _results.Farthest = Math.Max(_results.Farthest, At.magnitude);
                Vector3 way = path[next] - At;
                if (way.magnitude < 0.35f)
                {
                    next++;
                    there = Time.time;
                    return;
                }
                if (Steering.Toward(Seat.Afloat!, path[next], 0.4f, 3)) Hold(Key.W);
                else Hold();
            }
            bool Goes() => next < path.Length || Time.time - there < wait;
            if (ToShow) yield return Film(name, 1, Goes, Steer);
            else
                while (Goes())
                {
                    Steer();
                    yield return null;
                    if (Time.time - started < 60) continue;
                    yield return Picture("99 stuck outside");
                    throw new InvalidOperationException($"They got stuck at {At:F2} on the way to {path[next]:F2}.");
                }
            Hold();
            for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null;
        }

        /// <summary>The pilot looks over the screens, moves the stick and reaches for the panel. Then they get up and pull themselves down into the airlock.</summary>
        private IEnumerator FilmHands()
        {
            yield return Press(Key.V);
            Flight!.ShowOverlay(false);
            yield return Frames(5);
            // When, and how far up and to the right they look by then, in degrees.
            var looks = new (float at, float up, float aside)[] { (0, -24, -38), (2.5f, -24, -38), (4, -30, 0), (5, -62, 8), (8, -62, 8), (9, -40, -38), (10.5f, -40, -38), (11.5f, -12, 0) };
            float started = Time.time;
            bool reached = false;
            yield return Film("hands", 1, () => Time.time - started < 11.6f, () =>
            {
                float t = Time.time - started;
                int k = 0;
                while (k < looks.Length - 2 && t > looks[k + 1].at) k++;
                float part = Mathf.SmoothStep(0, 1, (t - looks[k].at) / (looks[k + 1].at - looks[k].at));
                Seat.Looks = (Mathf.Lerp(looks[k].up, looks[k + 1].up, part) * Constants.Degree, Mathf.Lerp(looks[k].aside, looks[k + 1].aside, part) * Constants.Degree);
                if (t > 5.3f && t < 6) Hold(Key.D);
                else if (t > 6.3f && t < 7) Hold(Key.A);
                else if (t > 7.2f && t < 7.8f) Hold(Key.W);
                else Hold();
                if (reached || t < 9.4f) return;
                reached = true;
                Seat.Press(PanelButton.Stage);
            });
            yield return Press(Key.E);
            var path = new[] { new Vector3(-1.2f, 4, 1.7f), new Vector3(-0.5f, 1.75f, 1.6f), new Vector3(-1.4f, 1.6f, 0.2f), new Vector3(0, 1.5f, -0.3f), new Vector3(0, -1.2f, -0.2f) };
            int next = 0;
            float ended = 0;
            yield return Film("floating", 1, () => next < path.Length || Time.time - ended < 3, () =>
            {
                _results.MostHands = Math.Max(_results.MostHands, Seat.Holding);
                Vector3 way = next < path.Length ? path[next] - At : Vector3.left;
                if (next < path.Length && way.magnitude < 0.25f)
                {
                    ended = Time.time;
                    next++;
                }
                float turn = new Vector2(way.x, way.z).magnitude < 0.1f ? Seat.Afloat!.Turn : Mathf.Atan2(way.x, way.z), up = Mathf.Asin(way.normalized.y), fast = 2.2f * Time.deltaTime;
                Seat.Afloat!.Turn += Mathf.Clamp(Mathf.DeltaAngle(Seat.Afloat.Turn * Mathf.Rad2Deg, turn * Mathf.Rad2Deg) * Mathf.Deg2Rad, -fast, fast);
                Seat.Afloat.Up = Mathf.MoveTowards(Seat.Afloat.Up, up, fast);
                if (next < path.Length && Vector3.Angle(Seat.Afloat.Looks * Vector3.forward, way) < 40) Hold(Key.W);
                else Hold();
            });
        }

        /// <summary>The door opening, the top tray sliding out, and its stack of satellites leaving.</summary>
        private IEnumerator FilmDoor()
        {
            const double door = 1.5, tray = door + CargoBay.DoorTakes + 0.5, away = tray + CargoBay.TrayTakes + 0.5, end = away + 17;
            // When, how far, how high up from level, which way round, and how far up the ship it looks.
            var path = new (double at, double far, double pitch, double turn, double up)[] { (0, 34, 0.12, 40, 0), (tray, 25, 0.06, 12, 0), (away, 22, 0.15, 42, -3), (end, 40, 0.2, 66, -3) };
            double from = Built.Time;
            Flight!.ShowOverlay(false);
            yield return Film("door", 1, () => Built.Time < from + end, () =>
            {
                double t = Built.Time - from;
                if (t > door && t < door + 0.1) Hold(Key.C);
                else if (t > tray && t < tray + 0.1 || t > away && t < away + 0.1) Hold(Key.X);
                else Hold();
                int k = 0;
                while (k < path.Length - 2 && t > path[k + 1].at) k++;
                var (a, b) = (path[k], path[k + 1]);
                double part = Math.Clamp((t - a.at) / (b.at - a.at), 0, 1);
                part = part * part * (3 - 2 * part);
                double Mix(double x, double y) => x + (y - x) * part;
                Aim(Mix(a.far, b.far), Mix(a.pitch, b.pitch), Middle + Mix(a.up, b.up), 180 + Mix(a.turn, b.turn));
            });
            Hold();
            Flight.ShowOverlay(true);
        }

        private IEnumerator Look(string name, float turn, float up)
        {
            (Seat.Afloat!.Turn, Seat.Afloat.Up) = (turn * Mathf.Deg2Rad, up * Mathf.Deg2Rad);
            yield return Frames(2);
            yield return Picture(name);
        }

        /// <summary>Looks where they're going and holds W until they're there.</summary>
        private IEnumerator FloatTo(Vector3 place)
        {
            float started = Time.time;
            // Someone who goes past it a little wide is there too, for there may be nothing in reach to turn back with.
            while (Vector3.Distance(At, place) > 0.2f && !(Vector3.Distance(At, place) < 0.6f && Vector3.Dot(Seat.Afloat!.Velocity, place - At) < 0 && !Seat.Afloat.Holds))
            {
                Vector3 way = (place - At).normalized;
                (Seat.Afloat!.Turn, Seat.Afloat.Up) = (Mathf.Atan2(way.x, way.z), Mathf.Asin(way.y));
                Hold(Key.W);
                yield return null;
                _results.MostHands = Math.Max(_results.MostHands, Seat.Holding);
                if (Seat.Holding == 2 && _held < 6 && Time.time > _nextHeld)
                {
                    _nextHeld = Time.time + 2;
                    yield return Picture($"40 pulling along {++_held}");
                }
                if (Time.time - started < 30) continue;
                yield return Picture("99 stuck");
                throw new InvalidOperationException($"They got stuck at {At:F2} on the way to {place:F2}.");
            }
            Hold();
            for (int i = 0; i < 15; i++) yield return null;
        }
    }
}
