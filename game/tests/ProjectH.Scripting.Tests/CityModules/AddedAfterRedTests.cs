namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "Added after RED (answers to the qa-agent)": AC-24 to AC-26. The failing
/// programs are in <see cref="CityFailingPrograms"/>, so AC-20 checks their error fields too.
/// </summary>
public class CityAddedAfterRedTests
{
    [Fact]
    public void AC24_the_right_hand_side_of_a_read_only_assignment_runs_first_and_its_change_stays()
    {
        // Prints nothing. Fails with Runtime in main.ai at line 2, column 9, message contains "building_count" and
        // "read-only". Afterwards Housing BuildingCount is 3 (it started at 2).
        CityFailingPrograms.Check("006 AC-24");
    }

    [Fact]
    public void AC25_a_variable_may_be_called_Housing_in_a_file_that_does_not_import_it()
    {
        Script.Run(Script.Joined("var Housing = 1", "print(Housing)"), options: null, "006 AC-25 var Housing")
            .ShouldSucceedPrinting("1");
    }

    [Fact]
    public void AC25_a_function_may_be_called_Health_in_a_file_that_does_not_import_it()
    {
        Script.Run(Script.Joined("function Health(n):", "    return n * 2", "print(Health(4))"), options: null, "006 AC-25 function Health")
            .ShouldSucceedPrinting("8");
    }

    [Fact]
    public void AC25_a_loop_variable_may_be_called_Economy_in_a_file_that_does_not_import_it()
    {
        Script.Run(Script.Joined("for Economy in range(2):", "    print(Economy)"), options: null, "006 AC-25 for Economy")
            .ShouldSucceedPrinting("0", "1");
    }

    [Fact]
    public void AC25_a_member_of_a_variable_called_Housing_is_the_is_a_variable_error()
    {
        // Fails with Runtime in main.ai at line 2, column 7, message contains "Housing".
        CityFailingPrograms.Check("006 AC-25 var Housing then Housing.demand");
    }

    [Fact]
    public void AC26_class_set_up_can_act_on_the_city_and_the_change_stays_when_set_up_fails_later()
    {
        // Prints nothing. Fails with Runtime in Builder.ai at line 4. Afterwards Housing BuildingCount is 1.
        CityFailingPrograms.Check("006 AC-26");
    }
}
