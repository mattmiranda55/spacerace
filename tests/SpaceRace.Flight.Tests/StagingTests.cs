using SpaceRace.Flight;
using Xunit;
using static SpaceRace.Flight.Tests.Help;

namespace SpaceRace.Flight.Tests;

public class StagingTests
{
    private static Craft Launcher() => CraftFile.FromDesign(Stock.Design("OR-1"), Stock, 0);

    private static string Read(Craft craft) => string.Join(" | ", new Staging(craft).Stages.Select(stage => string.Join(" ", stage.Select(item => item.Spec.Id))));

    private static StageItem Item(Staging staging, string id) => staging.Stages.SelectMany(stage => stage).Single(item => item.Spec.Id == id);

    private static CraftPart Join(Craft craft, CraftPart to, string id, bool above, int stage = 0)
    {
        PartSpec spec = Stock.Part(id);
        CraftPart[] hand = [new(1, spec, null, Pose.Origin, Quatd.Identity, 0, stage)];
        Fit fit = Fit.Ends(craft, hand, Pose.Origin).First(way => way.target.Part == to.Id && way.target.Way.Y > 0 == above).fit;
        return craft.Add(hand, fit, 1)[0];
    }

    [Fact]
    public void The_launcher_stages_itself_from_the_bottom_up()
    {
        Assert.Equal("cluster_sl_16 | decoupler_16 engine_vac_16 | fairing_16 | release_ring_16", Read(Launcher()));
        Assert.Equal("engine_sl_16", Read(CraftFile.FromDesign(Stock.Design("HP-1"), Stock, 0)));
        Assert.Equal("", Read(new Craft("Empty")));
    }

    [Fact]
    public void It_stages_the_same_when_built_from_the_top_down()
    {
        var craft = new Craft("Test");
        CraftPart top = craft.Add([new(1, Stock.Part("tank_short_16"), null, Pose.Origin, Quatd.Identity, 0)], Fit.Loose(Pose.Origin), 1)[0];
        CraftPart engine = Join(craft, top, "engine_vac_16", false);
        CraftPart split = Join(craft, engine, "decoupler_16", false);
        Assert.Equal("decoupler_16 engine_vac_16", Read(craft).Split(" | ").Last());
        CraftPart low = Join(craft, split, "tank_long_16", false);
        Join(craft, low, "cluster_sl_16", false);
        Assert.Equal("cluster_sl_16 | decoupler_16 engine_vac_16", Read(craft));
    }

    [Fact]
    public void A_decoupler_with_nothing_on_it_has_no_stage()
    {
        var craft = new Craft("Test");
        CraftPart tank = craft.Add([new(1, Stock.Part("tank_short_16"), null, Pose.Origin, Quatd.Identity, 0)], Fit.Loose(Pose.Origin), 1)[0];
        Join(craft, tank, "decoupler_16", true);
        Assert.Equal("", Read(craft));
    }

    [Fact]
    public void Engines_placed_together_stage_together()
    {
        var craft = new Craft("Test");
        PartSpec tank = Stock.Part("tank_medium_16");
        CraftPart core = craft.Add([new(1, tank, null, Pose.Origin, Quatd.Identity, 0)], Fit.Loose(Pose.Origin), 1)[0];
        Fit side = Fit.Surface(core, new Vec3d(0.8, 1.6, 0), Vec3d.UnitX, tank, Outline.Round((0, 0.8), (tank.Length, 0.8)), Quatd.Identity, false);
        CraftPart booster = craft.Add([new(1, tank, null, Pose.Origin, Quatd.Identity, 0)], side, 2)[0];
        Join(craft, booster, "engine_sl_16", false);
        StageItem engines = Assert.Single(Assert.Single(new Staging(craft).Stages));
        Assert.Equal(2, engines.Parts.Count);
    }

    [Fact]
    public void Parts_and_stages_move_where_the_player_puts_them()
    {
        Craft craft = Launcher();
        var staging = new Staging(craft);
        craft.Arrange(staging.WithItemIn(Item(staging, "fairing_16"), 1));
        Assert.Equal("cluster_sl_16 | decoupler_16 engine_vac_16 fairing_16 | release_ring_16", Read(craft));
        staging = new Staging(craft);
        craft.Arrange(staging.WithItemAlone(Item(staging, "engine_vac_16"), 2));
        Assert.Equal("cluster_sl_16 | decoupler_16 fairing_16 | engine_vac_16 | release_ring_16", Read(craft));
        craft.Arrange(new Staging(craft).WithStageMoved(0, 4));
        Assert.Equal("decoupler_16 fairing_16 | engine_vac_16 | release_ring_16 | cluster_sl_16", Read(craft));
        craft.Arrange(new Staging(craft).WithStageMoved(3, 0));
        craft.Arrange(new Staging(craft).WithSwapped(2, 3));
        Assert.Equal("cluster_sl_16 | decoupler_16 fairing_16 | release_ring_16 | engine_vac_16", Read(craft));
    }

    [Fact]
    public void Moving_the_only_part_of_a_stage_removes_the_stage()
    {
        Craft craft = Launcher();
        var staging = new Staging(craft);
        craft.Arrange(staging.WithItemAlone(Item(staging, "fairing_16"), 0));
        Assert.Equal("fairing_16 | cluster_sl_16 | decoupler_16 engine_vac_16 | release_ring_16", Read(craft));
    }

    [Fact]
    public void The_players_order_is_saved_and_new_parts_find_their_place()
    {
        Craft craft = Launcher();
        var staging = new Staging(craft);
        craft.Arrange(staging.WithSwapped(2, 3));
        craft = CraftFile.FromJson(CraftFile.ToJson(craft), Stock);
        Assert.Equal("cluster_sl_16 | decoupler_16 engine_vac_16 | release_ring_16 | fairing_16", Read(craft));

        CraftPart antenna = craft.Parts.Single(part => part.Spec.Id == "flat_antenna_16");
        CraftPart split = Join(craft, antenna, "decoupler_16", true);
        Join(craft, split, "flat_bus_16", true);
        Assert.Equal("cluster_sl_16 | decoupler_16 engine_vac_16 | release_ring_16 | fairing_16 | decoupler_16", Read(craft));
    }

    [Fact]
    public void A_rocket_saved_before_staging_still_opens()
    {
        string json = CraftFile.ToJson(Launcher());
        Assert.DoesNotContain("Stage", json);
        Assert.Equal(4, new Staging(CraftFile.FromJson(json, Stock)).Stages.Count);
    }
}
