using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 016 AC-15: every constant of docs/modules.md section 8 that this spec's rules use exists on <see cref="Tuning"/>,
/// as a public const field named as in the table, with the table's value. Read by name, so the test compiles before the
/// constants exist and names the missing ones.
/// </summary>
public class TuningTests
{
    /// <summary>The rows of docs/modules.md section 8 that spec 016's rules (M0, M4 to M8, M11) use.</summary>
    public static TheoryData<string, double> Spec016Constants() => new()
    {
        { "Capacity", 100 },                       // M0
        { "CommercialJobsPerBuilding", 10 },       // M4
        { "CommercialHiresPerBuilding", 4 },       // M4
        { "IndustryJobsPerBuilding", 20 },         // M4
        { "IndustryHiresPerBuilding", 10 },        // M4
        { "ItemsPerIndustryWorker", 1 },           // M5
        { "StoragePerCommercialBuilding", 300 },   // M6
        { "ItemsBoughtPerPerson", 0.5 },           // M6
        { "ItemsSoldPerWorker", 10 },              // M6
        { "ItemPrice", 150 },                      // M7
        { "IndustryRevenuePerWorker", 120 },       // M7
        { "ExportPrice", 50 },                     // M7
        { "Salary", 100 },                         // M7 housing tax
        { "HouseUpkeep", 5 },                      // M7 maintenance
        { "CommercialUpkeep", 20 },                // M7 maintenance
        { "IndustryUpkeep", 30 },                  // M7 maintenance
        { "HospitalUpkeep", 100 },                 // M7 maintenance
        { "PeoplePerHouse", 5 },                   // named by the spec's starting city ("Tuning.PeoplePerHouse 5")
    };

    [Theory]
    [MemberData(nameof(Spec016Constants))]
    public void AC15_Tuning_has_the_constant_with_the_value_of_section_8(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (docs/modules.md section 8: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; docs/modules.md section 8 gives {value}.");
    }
}
