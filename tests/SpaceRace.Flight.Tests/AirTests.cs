using Xunit;

namespace SpaceRace.Flight.Tests;

public class AirTests
{
    [Fact]
    public void Air_leaves_a_hole_as_fast_as_the_books_say()
    {
        // 0.0404 kg/s for each square meter, for each pascal over the root of the warmth, is what choked air does. A stream fills 0.8 of the hole.
        Assert.Equal(0.8 * 0.0404 * 101_325 / Math.Sqrt(293), AirRoom.Flow(101_325, 0, 1), 0.3);
        Assert.Equal(AirRoom.Flow(101_325, 0, 1), AirRoom.Flow(101_325, 50_000, 1), 6);
        Assert.True(AirRoom.Flow(101_325, 90_000, 1) < AirRoom.Flow(101_325, 0, 1) * 0.8);
        Assert.Equal(0, AirRoom.Flow(50_000, 101_325, 1));
    }

    private static double SecondsUntil(Airlock room, Func<bool> done, double most = 120)
    {
        double time = 0;
        for (; !done(); time += Flight.StepLength)
        {
            Assert.True(time < most);
            Assert.True(room.Upper == 0 || room.Lower == 0);
            room.Step(Flight.StepLength);
        }
        return time;
    }

    [Fact]
    public void The_airlock_opens_one_hatch_at_a_time_and_only_once_the_air_lets_it()
    {
        var room = new Airlock { NearUpper = true, NearLower = true };
        Assert.InRange(SecondsUntil(room, () => room.Upper == 1), 1.5, 1.7);
        Assert.Equal(0, room.Lower);
        room.Empties = true;
        double takes = SecondsUntil(room, () => room.Lower > 0);
        Assert.InRange(takes, 20, 30);
        // What's left pushes on the hatch no harder than someone can pull.
        Assert.InRange(room.Air.Pressure, 100, 330);
        SecondsUntil(room, () => room.Lower == 1);
        room.Empties = false;
        SecondsUntil(room, () => room.Upper == 1);
        Assert.Equal(AirRoom.Full, room.Air.Pressure, 400.0);
    }

    [Fact]
    public void An_airlock_that_nobody_is_in_fills_up_again()
    {
        var room = new Airlock { NearLower = true, Empties = true };
        SecondsUntil(room, () => room.Lower == 1);
        room.LeaveAlone();
        SecondsUntil(room, () => room.Air.Pressure > AirRoom.Breathable);
        Assert.Equal(0, room.Lower);
    }

    [Fact]
    public void The_capsules_whole_cabin_lets_its_air_out_and_gets_it_back()
    {
        var nose = new NoseHatch { Opens = true };
        double out_ = 0, back = 0;
        for (; !nose.IsOpen; out_ += Flight.StepLength)
        {
            // The hatch never moves under a cap that's in its way or against the air.
            if (nose.Hatch > 0) Assert.True(nose.Cap == 1 && nose.Air.Pressure < 450);
            nose.Step(Flight.StepLength);
        }
        Assert.InRange(out_, 25, 45);
        nose.Opens = false;
        for (; !nose.IsShut; back += Flight.StepLength) nose.Step(Flight.StepLength);
        Assert.InRange(back, 25, 60);
    }

    [Fact]
    public void The_suits_own_jets_are_weak_and_run_out_soon()
    {
        JetPack small = JetPack.OnTheSuit(), big = JetPack.Big();
        double Gains(JetPack pack) => JetPack.ExhaustSpeed * Math.Log(1 + pack.FullTank / (Spacewalker.Person + pack.Mass));
        Assert.InRange(Gains(small), 3, 6);
        Assert.InRange(Gains(big), 30, 40);
    }
}
