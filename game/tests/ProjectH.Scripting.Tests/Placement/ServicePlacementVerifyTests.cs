using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.Placement;

/// <summary>
/// Spec 056, gaps found at VERIFY: edges of A3 to A5 the RED tests did not reach. A chosen cell built but not yet synced
/// must hold its cell against towers, leisure places and the cells expand picks (A3: "the cell already holds anything
/// placed on the grid"; A4: "reserved"); removals take the last entry of their own type only (A5); and a radius may be a
/// fraction (C2).
/// </summary>
public class ServicePlacementVerifyTests
{
    /// <summary>A3, A4: a hospital on (5, 5), never synced, keeps its cell: a tower or a park on it is refused.</summary>
    [Fact]
    public void A4_a_chosen_cell_not_yet_synced_refuses_a_tower_and_a_leisure_place()
    {
        var city = Placing.City(budget: 20000);

        Placing.Run(city, "verify A4 tower and park", ["Health", "Telecom", "Leisure"],
                "print(Health.expand(5, 5))",
                "print(Telecom.build_tower(5, 5), Leisure.build(LeisureType.PARK, 5, 5))")
            .ShouldSucceedPrinting("true", "false false");

        Assert.Equal(Health, Placing.On(city, new GridCell(5, 5)));
    }

    /// <summary>A4: Telecom.expand() picks a free cell; the cell a hospital was just given, not yet synced, is not free.</summary>
    [Fact]
    public void A4_Telecom_expand_never_picks_the_cell_a_hospital_was_just_given()
    {
        var city = Placing.City(budget: 20000, houses: 20);

        Placing.Run(city, "verify A4 expand", ["Health", "Telecom"], "print(Health.expand(1, 2))", "print(Telecom.expand())")
            .ShouldSucceedPrinting("true", "true");

        Assert.Equal(Health, Placing.On(city, new GridCell(1, 2)));
        Assert.DoesNotContain(new GridCell(1, 2), city.Telecom.Towers);
    }

    /// <summary>A5: remove_school(BASIC) takes the last BASIC entry; the MIDDLE school on its chosen cell stays.</summary>
    [Fact]
    public void A5_remove_school_of_one_level_leaves_the_chosen_cell_of_another_level()
    {
        var city = Placing.City(budget: 100000);

        Placing.Run(city, "verify A5 school levels", ["Education"],
                "print(Education.build_school(EducationLevel.MIDDLE, 3, 4))",
                "print(Education.build_school(EducationLevel.BASIC, -3, 4))",
                "print(Education.remove_school(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "true");

        Assert.Equal(
            Placing.Show([new ServicePlacement(HighSchool, new GridCell(3, 4))]),
            Placing.Show(city.Placements));
        Assert.Equal(HighSchool, Placing.On(city, new GridCell(3, 4)));
        Assert.Null(Placing.On(city, new GridCell(-3, 4)));
    }

    /// <summary>A5, amendment: a prison on a chosen cell by a station; remove_prison frees that cell and its entry.</summary>
    [Fact]
    public void A5_remove_prison_frees_the_chosen_cell_and_its_entry()
    {
        var city = Placing.City(budget: 100000);

        Placing.Run(city, "verify A5 prison", ["Security"],
                "print(Security.expand(5, 5))",
                "print(Security.build_prison(6, 6))",
                "print(Security.remove_prison())")
            .ShouldSucceedPrinting("true", "true", "true");

        Assert.Equal(
            Placing.Show([new ServicePlacement(PoliceStation, new GridCell(5, 5))]),
            Placing.Show(city.Placements));
        Assert.Null(Placing.On(city, new GridCell(6, 6)));
        Assert.Equal(PoliceStation, Placing.On(city, new GridCell(5, 5)));
    }

    /// <summary>C2: "fractions allowed": radius 0.5 reaches only the cell itself, 1.4 the 5 cells within 1 (√2 is past it).</summary>
    [Fact]
    public void C2_a_fractional_radius_counts_only_the_cells_whose_centre_is_inside()
    {
        var city = Placing.City(houses: 20);

        Placing.Run(city, "verify C2 fractions", ["Administration"],
                "print(Administration.houses_in_range(0, 0, 0.5), Administration.houses_in_range(0, 0, 1.4), Administration.houses_in_range(0, 0, 1.42))")
            .ShouldSucceedPrinting("1 5 9");
    }
}
