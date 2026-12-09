using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.Needs;

// Spec 055 - A gentle start. The script side of "Needs" (AC-1, AC-5), code assistance (AC-18), the descriptions (AC-19), the
// constants (AC-20), the numbers (AC-25) and the Contract. The month step is in NeedsMonthStepTests.cs; the game in
// Game/GentleStartGameTests.cs.

/// <summary>Spec 055 AC-1, AC-5, AC-18 to AC-20, AC-25 and the Contract.</summary>
public class NeedsModuleTests
{
    /// <summary>The modules a script imports in AC-1.</summary>
    private static readonly string[] Imports =
        ["import Population", "import Health", "import Security", "import Transport", "import Telecom", "import Leisure"];

    // ---- AC-1 ----

    [Fact]
    public void AC1_a_new_city_has_no_need_and_the_first_at_150()
    {
        var outcome = Script.Run(
            Script.Listing([.. Imports,
                "print(Population.needs, Population.next_need_at, Health.needed, Security.needed, Transport.needed, Telecom.needed, Leisure.needed)"]),
            Tests.City.Options(new CityState()),
            "055 AC-1");

        outcome.ShouldSucceedPrinting("0 150 false false false false false");
    }

    [Theory]
    [InlineData("Population.needs = 1", "needs", 12)]
    [InlineData("Population.next_need_at = 1", "next_need_at", 12)]
    [InlineData("Health.needed = true", "needed", 8)]
    [InlineData("Security.needed = true", "needed", 10)]
    [InlineData("Transport.needed = true", "needed", 11)]
    [InlineData("Telecom.needed = true", "needed", 9)]
    [InlineData("Leisure.needed = true", "needed", 9)]
    [InlineData("Health.happiness_bonus = 1", "happiness_bonus", 8)]
    [InlineData("Security.happiness_bonus = 1", "happiness_bonus", 10)]
    public void AC1_A3_assigning_a_new_variable_is_a_read_only_Runtime_error(string line, string name, int column)
    {
        var city = new CityState();
        var module = line[..line.IndexOf('.')];

        var outcome = Script.Run(Script.Listing($"import {module}", line), Tests.City.Options(city), $"055 AC-1 {line}");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column: column, messageContains: [name, "read-only"], file: "main.ai");
        Assert.False(city.Needs.Health || city.Needs.Security || city.Needs.Transport || city.Needs.Telecom || city.Needs.Leisure,
            "A failed assignment set a need.");
    }

    [Fact]
    public void AC1_A3_Education_happiness_bonus_is_read_only_too()
    {
        var outcome = Script.Run(Script.Listing("import Education", "Education.happiness_bonus = 1"), Tests.City.Options(new CityState()), "055 AC-1 Education");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column: 11, messageContains: ["happiness_bonus", "read-only"], file: "main.ai");
    }

    /// <summary>A3: a script reads what the host set: needs, next_need_at and needed follow CityState.Needs.</summary>
    [Fact]
    public void AC1_A3_A4_a_script_reads_the_needs_the_host_set()
    {
        var city = new CityState();
        city.Needs.Health = true;
        city.Needs.Security = true;
        city.Needs.Telecom = true;

        var outcome = Script.Run(
            Script.Listing([.. Imports,
                "print(Population.needs, Population.next_need_at, Health.needed, Security.needed, Transport.needed, Telecom.needed, Leisure.needed)"]),
            Tests.City.Options(city),
            "055 A3");

        // next_need_at is "the threshold of the next need still to appear": transport, at 500.
        outcome.ShouldSucceedPrinting("3 500 true true false true false");
    }

    [Fact]
    public void AC1_A3_with_all_five_needs_next_need_at_is_0()
    {
        var city = new CityState();
        city.Needs.Health = city.Needs.Security = city.Needs.Transport = city.Needs.Telecom = city.Needs.Leisure = true;

        var outcome = Script.Run(Script.Listing("import Population", "print(Population.needs, Population.next_need_at)"), Tests.City.Options(city), "055 A3 five");

        outcome.ShouldSucceedPrinting("5 0");
    }

    /// <summary>A3: the happiness bonuses a script reads are the state's.</summary>
    [Fact]
    public void AC1_A3_the_three_new_happiness_bonuses_read_the_state()
    {
        var city = new CityState();
        city.Health.HappinessBonus = 2.5;
        city.Security.HappinessBonus = 5;
        city.Education.HappinessBonus = 3.25;

        var outcome = Script.Run(
            Script.Listing("import Health", "import Security", "import Education", "print(Health.happiness_bonus, Security.happiness_bonus, Education.happiness_bonus)"),
            Tests.City.Options(city),
            "055 A3 bonuses");

        outcome.ShouldSucceedPrinting("2.5 5 3.25");
    }

    // ---- AC-5 ----

    // Changed by spec 059 (AC-2): Population gains off_work last, Health budget_bonus after budget, Security and Education
    // budget and budget_bonus last.
    [Theory]
    [InlineData("Population", new[] { "count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children" })] // changed by spec 061 (F1): children last
    [InlineData("Health", new[] { "demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget", "budget_bonus", "operational_cost", "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus" })]
    [InlineData("Security", new[] { "crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places", "prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed", "happiness_bonus", "budget", "budget_bonus" })]
    [InlineData("Transport", new[] { "line_count", "stop_count", "bus_stop_cost", "metro_station_cost", "bus_stop_radius", "metro_station_radius", "covered_houses", "coverage", "happiness_bonus", "needed" })]
    [InlineData("Telecom", new[] { "tower_count", "tower_cost", "tower_radius", "covered_houses", "coverage", "happiness_bonus", "needed" })]
    [InlineData("Leisure", new[] { "building_count", "covered_houses", "coverage", "happiness_bonus", "needed" })]
    [InlineData("Education", new[] { "education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity", "building_count", "staff_count", "graduates", "operational_cost", "happiness_bonus", "budget", "budget_bonus", "research_centres", "research_cost", "research_bonus" })] // changed by spec 060 (C2): the three readings last
    public void AC5_CityModules_All_lists_the_new_variables_after_each_modules_existing_ones(string module, string[] variables)
    {
        var info = CityModules.All.Single(candidate => candidate.Name == module);

        Assert.Equal(variables, info.Variables.ToArray());
    }

    [Fact]
    public void AC5_the_methods_are_unchanged()
    {
        string Methods(string module) => string.Join(" ", CityModules.All.Single(candidate => candidate.Name == module).Methods.Select(method => method.Name));

        Assert.Equal("", Methods("Population"));
        Assert.Equal("expand contract hire_staff fire_staff", Methods("Health"));
        Assert.Equal("expand contract hire_staff fire_staff build_prison remove_prison", Methods("Security"));
        Assert.Equal("expand contract build_tower remove_tower houses_in_range", Methods("Telecom"));
        Assert.Equal("build remove expand contract count cost radius houses_in_range", Methods("Leisure"));
    }

    // ---- AC-18 ----

    [Theory]
    [InlineData("Population", "needs next_need_at")]
    [InlineData("Health", "needed happiness_bonus")]
    [InlineData("Security", "needed happiness_bonus")]
    [InlineData("Transport", "needed")]
    [InlineData("Telecom", "needed")]
    [InlineData("Leisure", "needed")]
    [InlineData("Education", "happiness_bonus")]
    public void AC18_code_assistance_offers_the_new_variables_after_the_modules_name(string module, string names)
    {
        var offered = Suggest($"import {module}\n{module}.|");

        foreach (var name in names.Split(' '))
        {
            var found = offered.SingleOrDefault(suggestion => suggestion.Name == name);
            Assert.True(found is not null, $"After {module}. code assistance offers {Show(offered)}; {name} is missing.");
            Assert.Equal(CityModules.Describe(module, name), found!.Description);
        }
    }

    // ---- AC-19 ----

    public static TheoryData<string, string, string> TableE4() => new()
    {
        { "Population", "needs", "How many of the city's five needs have appeared: health, security, transport, telecom, leisure, in that order." },
        { "Population", "next_need_at", "Population at which the next need appears. 0 when all five have." },
        { "Health", "needed", "True once people can fall ill: from 150 inhabitants. Until then nobody gets sick." },
        { "Security", "needed", "True once crime can appear: from 300 inhabitants. Until then crime stays 0." },
        { "Transport", "needed", "True once people expect transit: from 500 inhabitants. Then houses near a stop raise happiness, the others lower it." },
        { "Telecom", "needed", "True once people expect signal: from 800 inhabitants. Then houses with signal raise happiness, the others lower it." },
        { "Leisure", "needed", "True once people expect leisure: from 1200 inhabitants. Then houses near a park, sports court or plaza raise happiness." },
        { "Telecom", "happiness_bonus", "Happiness points signal added this month; below 0 when houses lack it. 0 until people expect signal." },
        { "Transport", "happiness_bonus", "Happiness points transit added this month; below 0 when houses lack it. 0 until people expect transit." },
        { "Leisure", "happiness_bonus", "Happiness points leisure added this month; below 0 when houses lack it. 0 until people expect leisure." },
        { "Health", "happiness_bonus", "Happiness points health care added this month: up to 5 when nobody is waiting for care. 0 until people can fall ill." },
        { "Security", "happiness_bonus", "Happiness points safety added this month: up to 5 when crime is below 10. 0 until crime can appear." },
        { "Education", "happiness_bonus", "Happiness points education added this month: a tenth of the education level, up to 10." },
    };

    [Theory]
    [MemberData(nameof(TableE4))]
    public void AC19_Describe_returns_exactly_the_text_of_table_E4(string module, string member, string text)
    {
        string actual;
        try
        {
            actual = CityModules.Describe(module, member);
        }
        catch (ArgumentException exception)
        {
            actual = $"({exception.Message})";
        }

        Assert.Equal(text, actual);
        Assert.True(text.Length <= 120, $"Table E4's text for {module}.{member} has {text.Length} characters.");
    }

    /// <summary>E4: "each written once under game/Scripting/API/".</summary>
    [Theory]
    [MemberData(nameof(TableE4))]
    public void AC19_E4_each_text_is_written_once_under_Scripting_API(string module, string member, string text)
    {
        var files = GameFiles.FilesUnder("Scripting/API").Where(file => file.EndsWith(".cs", StringComparison.Ordinal)).ToArray();
        var count = files.Sum(file => Regex.Matches(File.ReadAllText(GameFiles.PathOf(file)), Regex.Escape(text)).Count);

        Assert.True(count == 1, $"The E4 text of {module}.{member} is written {count} times under game/Scripting/API/; expected once.");
    }

    // ---- AC-20 ----

    public static TheoryData<string, double> TableF() => new()
    {
        { "HappinessBase", 50 },
        { "HappinessResponse", 0.5 },
        { "NeedHealthAt", 150 },
        { "NeedSecurityAt", 300 },
        { "NeedTransportAt", 500 },
        { "NeedTelecomAt", 800 },
        { "NeedLeisureAt", 1200 },
        { "TelecomMaxBonus", 10 },
        { "TransportMaxBonus", 10 },
        { "LeisureMaxBonus", 20 },
        { "NeedRampMonths", 6 },
        { "HealthHappinessBonus", 5 },
        { "SecurityHappinessBonus", 5 },
        { "SecurityBonusCrimeBelow", 10 },
        { "EducationHappinessPerPoint", 0.1 },
        { "HappinessSnap", 0.1 },
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableF))]
    public void AC20_Tuning_has_the_constant_of_table_F_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 055 table F: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 055 table F gives {value}.");
    }

    [Fact]
    public void AC20_D2_the_crime_loop_stays_stable()
    {
        Assert.True(Tuning.CrimePenalty * Tuning.CrimeUnhappinessWeight < 1,
            $"CrimePenalty x CrimeUnhappinessWeight is {Tuning.CrimePenalty * Tuning.CrimeUnhappinessWeight}; it must stay below 1.");
    }

    // ---- AC-25 ----

    /// <summary>
    /// AC-25 and E5: "Comment lines aside, game/Scripting/Simulation/CitySimulation.cs writes none of 0.1, 0.5, 10, 20, 50,
    /// 150, 300, 500, 800 and 1200". Checked as numeric literals outside comments and strings. (Spec 051 AC-21 and spec 052
    /// AC-29 are their own tests, which must keep passing.)
    /// </summary>
    [Fact]
    public void AC25_CitySimulation_writes_no_value_of_table_F_itself()
    {
        var banned = new Regex(@"(?<![\w.])(0?\.1|0?\.5|10|20|50|150|300|500|800|1200)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");

        var found = CodeOutsideCommentsAndStrings("Scripting/Simulation/CitySimulation.cs")
            .Where(line => banned.IsMatch(line.Code))
            .Select(line => $"  line {line.Number}: {line.Code.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0,
            "CitySimulation.cs writes a value of spec 055 table F as a numeric literal instead of reading it through Tuning:\n" + string.Join("\n", found));
    }

    /// <summary>AC-25: "No .cs file under game/UI/, game/Entities/ or game/Stages/ names a constant of table F."</summary>
    [Fact]
    public void AC25_the_Godot_side_names_no_constant_of_table_F()
    {
        var names = TableF().Select(row => (string)row[0]).ToArray();
        var found = new[] { "UI", "Entities", "Stages" }
            .SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal))
            .SelectMany(file => names
                .Where(name => Regex.IsMatch(File.ReadAllText(GameFiles.PathOf(file)), $@"\b{name}\b"))
                .Select(name => $"{file} names {name}"))
            .ToArray();

        Assert.True(found.Length == 0, string.Join("\n", found));
    }

    private static IEnumerable<(int Number, string Code)> CodeOutsideCommentsAndStrings(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        var inBlock = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (inBlock)
            {
                if (text.Contains("*/", StringComparison.Ordinal))
                {
                    inBlock = false;
                }

                continue;
            }

            if (text.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = !text.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith('#'))
            {
                continue;
            }

            var code = Regex.Replace(lines[index], "\\$?@?\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
            code = Regex.Replace(code, "'(?:[^'\\\\]|\\\\.)'", "''");
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            yield return (index + 1, code);
        }
    }

    // ---- Contract ----

    [Fact]
    public void Contract_a_new_CityState_has_no_need()
    {
        var needs = new CityState().Needs;

        Assert.NotNull(needs);
        Assert.Equal("False False False False False", $"{needs.Health} {needs.Security} {needs.Transport} {needs.Telecom} {needs.Leisure}");
        Assert.Equal("0 0 0 0 0", $"{needs.HealthMonths} {needs.SecurityMonths} {needs.TransportMonths} {needs.TelecomMonths} {needs.LeisureMonths}");
        Assert.Equal(0, needs.Count);
    }

    /// <summary>A3: next_need_at of a new city is the first threshold, 150.</summary>
    [Fact]
    public void Contract_a_new_CityState_reads_NextAt_150()
        => Assert.Equal(150, new CityState().Needs.NextAt);

    [Fact]
    public void Contract_two_cities_do_not_share_their_needs()
    {
        var first = new CityState();
        var second = new CityState();
        first.Needs.Health = true;

        Assert.False(second.Needs.Health);
        Assert.NotSame(first.Needs, second.Needs);
    }

    [Theory]
    [InlineData("Health", typeof(bool), true)]
    [InlineData("Security", typeof(bool), true)]
    [InlineData("Transport", typeof(bool), true)]
    [InlineData("Telecom", typeof(bool), true)]
    [InlineData("Leisure", typeof(bool), true)]
    [InlineData("HealthMonths", typeof(int), true)]
    [InlineData("SecurityMonths", typeof(int), true)]
    [InlineData("TransportMonths", typeof(int), true)]
    [InlineData("TelecomMonths", typeof(int), true)]
    [InlineData("LeisureMonths", typeof(int), true)]
    [InlineData("Count", typeof(int), false)]
    [InlineData("NextAt", typeof(int), false)]
    public void Contract_NeedsState_has_the_member_with_its_type(string name, Type type, bool settable)
    {
        Assert.Equal("ProjectH.Scripting.API", typeof(NeedsState).Namespace);
        var property = typeof(NeedsState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"NeedsState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        Assert.Equal(settable, property.SetMethod?.IsPublic == true);
    }

    [Theory]
    [InlineData(typeof(HealthState))]
    [InlineData(typeof(SecurityState))]
    [InlineData(typeof(EducationState))]
    public void Contract_the_state_has_a_plain_double_HappinessBonus(Type type)
    {
        var property = type.GetProperty("HappinessBonus", BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"{type.Name} has no public property HappinessBonus.");
        Assert.Equal(typeof(double), property!.PropertyType);
        Assert.True(property.SetMethod?.IsPublic == true, $"{type.Name}.HappinessBonus has no public setter.");
    }

    /// <summary>The Contract: every public property of NeedsState and the three HappinessBonus never throw (spec 042's snapshot reads them).</summary>
    [Fact]
    public void Contract_every_public_property_of_NeedsState_reads_without_throwing()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var property in typeof(NeedsState).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            try
            {
                property.GetValue(city.Needs);
            }
            catch (TargetInvocationException exception)
            {
                problems.Add($"NeedsState.{property.Name} threw {exception.InnerException?.GetType().Name}.");
            }
        }

        _ = city.Health.HappinessBonus + city.Security.HappinessBonus + city.Education.HappinessBonus;
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>D1, E2 and the Contract: a new CityState still starts every value at 0, happiness and crime included (the stages save 50).</summary>
    [Fact]
    public void Contract_a_new_CityState_has_happiness_0_crime_0_and_bonuses_0()
    {
        var city = new CityState();

        Assert.Equal("0 0 0 0 0", string.Create(CultureInfo.InvariantCulture,
            $"{city.Population.Happiness} {city.Security.Crime} {city.Health.HappinessBonus} {city.Security.HappinessBonus} {city.Education.HappinessBonus}"));
    }
}
