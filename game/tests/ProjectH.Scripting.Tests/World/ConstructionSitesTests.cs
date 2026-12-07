using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 064 — Construction site: a new building's cell shows a site with a swinging crane for a few seconds before the
/// building appears. The Scripting criteria AC-1 to AC-6, AC-18 and AC-19, on the public contract
/// <see cref="ConstructionSites"/>. The City-stage criteria AC-7 to AC-17 are in Game/ConstructionSiteGameTests.cs
/// (game/tests/godot/spec064_construction_site.gd).
///
/// Times are compared within 1e-9 s (AC-2). Tests named AC&lt;n&gt;_B&lt;k&gt;_… check a sentence of rule B&lt;k&gt; or of the
/// contract with buildings the criterion does not use.
/// </summary>
public class ConstructionSitesTests
{
    private const double Tolerance = 1e-9;

    private static readonly PlacedBuilding A = new(BuildingType.Housing, new GridCell(0, 0));
    private static readonly PlacedBuilding B = new(BuildingType.Commercial, new GridCell(1, 0));
    private static readonly PlacedBuilding C = new(BuildingType.Industry, new GridCell(0, 1));

    private static PlacedBuilding[] None => [];

    private static void Remaining(ConstructionSites sites, PlacedBuilding building, double expected, string when)
    {
        var actual = sites.RemainingSeconds(building);
        Assert.True(Math.Abs(actual - expected) <= Tolerance, $"{when}: {building} has {actual:R} s remaining, expected {expected:R}.");
    }

    private static void Building(ConstructionSites sites, PlacedBuilding building, bool underConstruction, double remaining, string when)
    {
        Assert.True(sites.IsUnderConstruction(building) == underConstruction,
            $"{when}: IsUnderConstruction({building}) is {!underConstruction}, expected {underConstruction}.");
        Remaining(sites, building, remaining, when);
    }

    private static void SitesAre(ConstructionSites sites, PlacedBuilding[] expected, string when)
    {
        var actual = sites.Sites;
        Assert.NotNull(actual);
        Assert.True(actual.Count == expected.Length && expected.All(actual.Contains),
            $"{when}: Sites holds [{string.Join(", ", actual)}], expected [{string.Join(", ", expected)}].");
    }

    // --- AC-1 -----------------------------------------------------------------------------------------

    [Fact]
    public void AC1_Seconds_is_4() => Assert.Equal(4.0, ConstructionSites.Seconds);

    // --- AC-2 -----------------------------------------------------------------------------------------

    [Fact]
    public void AC2_a_house_tracked_on_a_new_tracker_is_under_construction_with_4_s_remaining()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        Building(sites, A, true, 4.0, "After Track([A])");
        SitesAre(sites, [A], "After Track([A])");
    }

    [Fact]
    public void AC2_after_Advance_3_9_it_is_still_under_construction_with_0_1_s_remaining()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(3.9);
        Building(sites, A, true, 0.1, "After Track([A]) and Advance(3.9)");
        SitesAre(sites, [A], "After Track([A]) and Advance(3.9)");
    }

    [Fact]
    public void AC2_after_Advance_0_1_more_it_is_finished_with_0_remaining()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(3.9);
        sites.Advance(0.1);
        Building(sites, A, false, 0.0, "After Track([A]), Advance(3.9) and Advance(0.1)");
        SitesAre(sites, None, "After the site finished");
    }

    [Fact]
    public void AC2_a_finished_building_stays_finished_on_every_later_Track_that_still_holds_it()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(3.9);
        sites.Advance(0.1);
        sites.Track([A]);
        Building(sites, A, false, 0.0, "After the site finished and Track([A])");
        sites.Track([A, B]);
        Building(sites, A, false, 0.0, "After Track([A, B])");
        sites.Advance(1);
        sites.Track([B, A], built: false);
        Building(sites, A, false, 0.0, "After Advance(1) and Track([B, A])");
        SitesAre(sites, [B], "After Track([B, A])");
    }

    // --- AC-3 -----------------------------------------------------------------------------------------

    [Fact]
    public void AC3_Track_built_true_records_its_buildings_as_finished()
    {
        var sites = new ConstructionSites();
        sites.Track([A, B], built: true);
        Building(sites, A, false, 0.0, "After Track([A, B], built: true)");
        Building(sites, B, false, 0.0, "After Track([A, B], built: true)");
        SitesAre(sites, None, "After Track([A, B], built: true)");
    }

    [Fact]
    public void AC3_a_building_first_tracked_after_launch_is_under_construction_and_the_launch_ones_are_not()
    {
        var sites = new ConstructionSites();
        sites.Track([A, B], built: true);
        sites.Track([A, B, C]);
        Building(sites, A, false, 0.0, "After launch with [A, B] and Track([A, B, C])");
        Building(sites, B, false, 0.0, "After launch with [A, B] and Track([A, B, C])");
        Building(sites, C, true, 4.0, "After launch with [A, B] and Track([A, B, C])");
        SitesAre(sites, [C], "After Track([A, B, C])");
    }

    // --- AC-4 -----------------------------------------------------------------------------------------

    [Fact]
    public void AC4_timers_are_separate()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(2);
        sites.Track([A, B]);
        Building(sites, A, true, 2.0, "Track A, Advance(2), track A and B");
        Building(sites, B, true, 4.0, "Track A, Advance(2), track A and B");
        SitesAre(sites, [A, B], "Track A, Advance(2), track A and B");

        sites.Advance(2);
        Building(sites, A, false, 0.0, "Then Advance(2)");
        Building(sites, B, true, 2.0, "Then Advance(2)");
        SitesAre(sites, [B], "Then Advance(2)");
    }

    /// <summary>B6: buildings placed in the same update finish in the same update.</summary>
    [Fact]
    public void AC4_B6_buildings_tracked_together_finish_together()
    {
        var sites = new ConstructionSites();
        sites.Track([A, B, C]);
        sites.Advance(3.5);
        SitesAre(sites, [A, B, C], "Track [A, B, C] and Advance(3.5)");
        sites.Advance(0.5);
        SitesAre(sites, None, "Then Advance(0.5)");
    }

    // --- AC-5 -----------------------------------------------------------------------------------------

    [Fact]
    public void AC5_a_building_removed_during_its_site_is_forgotten()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1);
        sites.Track(None);
        Building(sites, A, false, 0.0, "Track A, Advance(1), track nothing");
        SitesAre(sites, None, "Track A, Advance(1), track nothing");
    }

    [Fact]
    public void AC5_tracked_again_after_removal_it_gets_a_new_site_from_zero()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1);
        sites.Track(None);
        sites.Track([A]);
        Building(sites, A, true, 4.0, "Track A, Advance(1), track nothing, track A again");
        SitesAre(sites, [A], "After A was tracked again");
    }

    /// <summary>Contract: "forgets every tracked building no longer in it" holds for finished buildings too.</summary>
    [Fact]
    public void AC5_a_finished_building_removed_and_placed_again_later_gets_a_new_site()
    {
        var sites = new ConstructionSites();
        sites.Track([A], built: true);
        sites.Track(None);
        sites.Track([A]);
        Building(sites, A, true, 4.0, "Launch with A, track nothing, track A again");
    }

    /// <summary>B7: another building placed on the cell freed by a removed site gets its own new site.</summary>
    [Fact]
    public void AC5_B7_another_building_on_the_cell_of_a_removed_site_gets_a_new_site_from_zero()
    {
        var shopOnACell = new PlacedBuilding(BuildingType.Commercial, A.Cell);
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(3);
        sites.Track([shopOnACell]);
        Building(sites, A, false, 0.0, "Track A, Advance(3), then a shop on A's cell instead");
        Building(sites, shopOnACell, true, 4.0, "Track A, Advance(3), then a shop on A's cell instead");
        SitesAre(sites, [shopOnACell], "Track A, Advance(3), then a shop on A's cell instead");
    }

    /// <summary>Only the buildings no longer listed are forgotten: the others keep their countdown.</summary>
    [Fact]
    public void AC5_removing_one_site_leaves_the_others_running()
    {
        var sites = new ConstructionSites();
        sites.Track([A, B]);
        sites.Advance(1);
        sites.Track([B]);
        Building(sites, B, true, 3.0, "Track A and B, Advance(1), track B");
        SitesAre(sites, [B], "Track A and B, Advance(1), track B");
    }

    // --- AC-6 -----------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(-0.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void AC6_Advance_with_0_a_negative_number_NaN_or_an_infinity_changes_nothing(double realSeconds)
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1);
        sites.Track([A, B]);
        sites.Advance(realSeconds);
        Building(sites, A, true, 3.0, $"After Advance({realSeconds})");
        Building(sites, B, true, 4.0, $"After Advance({realSeconds})");
        SitesAre(sites, [A, B], $"After Advance({realSeconds})");

        // And the countdown carries on normally afterwards.
        sites.Advance(3);
        Building(sites, A, false, 0.0, $"After Advance({realSeconds}) and Advance(3)");
        Building(sites, B, true, 1.0, $"After Advance({realSeconds}) and Advance(3)");
    }

    [Fact]
    public void AC6_Advance_1000_finishes_every_site()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(2);
        sites.Track([A, B, C]);
        sites.Advance(1000);
        foreach (var building in new[] { A, B, C })
        {
            Building(sites, building, false, 0.0, "After Advance(1000)");
        }

        SitesAre(sites, None, "After Advance(1000)");
    }

    // --- AC-18 ----------------------------------------------------------------------------------------

    [Fact]
    public void AC18_Track_null_throws_ArgumentNullException_and_changes_nothing()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1);
        Assert.Throws<ArgumentNullException>(() => sites.Track(null!));
        Assert.Throws<ArgumentNullException>(() => sites.Track(null!, built: true));
        Building(sites, A, true, 3.0, "After Track(null)");
        SitesAre(sites, [A], "After Track(null)");
    }

    [Fact]
    public void AC18_a_building_listed_twice_counts_once()
    {
        var sites = new ConstructionSites();
        sites.Track([A, A]);
        Building(sites, A, true, 4.0, "After Track([A, A])");
        SitesAre(sites, [A], "After Track([A, A])");
        Assert.Single(sites.Sites);
    }

    /// <summary>A duplicate in a later Track neither restarts nor finishes the site.</summary>
    [Fact]
    public void AC18_a_building_listed_twice_later_keeps_its_countdown()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1.5);
        sites.Track([A, B, A]);
        Building(sites, A, true, 2.5, "Track A, Advance(1.5), Track([A, B, A])");
        Building(sites, B, true, 4.0, "Track A, Advance(1.5), Track([A, B, A])");
        Assert.Equal(2, sites.Sites.Count);
    }

    // --- AC-19 ----------------------------------------------------------------------------------------

    [Fact]
    public void AC19_built_true_touches_only_buildings_not_seen_before()
    {
        var sites = new ConstructionSites();
        sites.Track([A]);
        sites.Advance(1);
        sites.Track([A, B], built: true);
        Building(sites, A, true, 3.0, "Track A, Advance(1), Track([A, B], built: true)");
        Building(sites, B, false, 0.0, "Track A, Advance(1), Track([A, B], built: true)");
        SitesAre(sites, [A], "Track A, Advance(1), Track([A, B], built: true)");
    }

    /// <summary>Contract: "A building already tracked keeps its state whatever built says", the other way round too.</summary>
    [Fact]
    public void AC19_a_finished_building_stays_finished_when_tracked_without_built()
    {
        var sites = new ConstructionSites();
        sites.Track([A], built: true);
        sites.Track([A], built: false);
        Building(sites, A, false, 0.0, "Launch with A, then Track([A])");
        SitesAre(sites, None, "Launch with A, then Track([A])");
    }

    // --- Untracked buildings --------------------------------------------------------------------------

    /// <summary>Contract: RemainingSeconds is 0 for a building not tracked; a new tracker has no site.</summary>
    [Fact]
    public void AC2_a_building_never_tracked_is_not_under_construction_and_has_0_remaining()
    {
        var sites = new ConstructionSites();
        Building(sites, A, false, 0.0, "On a new tracker");
        SitesAre(sites, None, "On a new tracker");
        sites.Track([B]);
        Building(sites, A, false, 0.0, "After Track([B])");
    }
}
