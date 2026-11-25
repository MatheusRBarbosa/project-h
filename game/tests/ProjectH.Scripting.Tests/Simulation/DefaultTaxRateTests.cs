using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 022 - Default tax rate of 5 %: the Scripting side. The City node and the sandbox (AC-3 to AC-6) are checked in
/// Game/DefaultTaxRateGameTests.cs.
/// </summary>
public class DefaultTaxRateTests
{
    /// <summary>
    /// AC-1 / T1: <c>Tuning.DefaultTaxRate</c> is 5. Read by name, as spec 016's TuningTests do, so the test compiles before
    /// the constant exists (a const cannot be a NotImplementedException stub) and says what is missing.
    /// </summary>
    [Fact]
    public void AC1_Tuning_DefaultTaxRate_is_a_const_of_5()
    {
        var field = typeof(Tuning).GetField("DefaultTaxRate", BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, "Tuning has no public static field DefaultTaxRate (spec 022 T1: 5).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, "Tuning.DefaultTaxRate is not a const field.");
        Assert.True(field.FieldType == typeof(double), $"Tuning.DefaultTaxRate is a {field.FieldType.Name}; the contract says double.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == 5, $"Tuning.DefaultTaxRate is {actual}; spec 022 T1 gives 5.");
    }

    /// <summary>AC-2: the Scripting city is unchanged; a new CityState keeps its tax rates at 0 (spec 006 AC-2).</summary>
    [Fact]
    public void AC2_a_new_CityState_has_its_three_tax_rates_at_0()
    {
        var city = new CityState();

        Assert.Equal(0, city.Economy.HousingTaxRate);
        Assert.Equal(0, city.Economy.CommercialTaxRate);
        Assert.Equal(0, city.Economy.IndustryTaxRate);
    }
}
