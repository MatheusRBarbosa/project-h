using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 009 AC-17 (descriptions on suggestions) and AC-18 (parameters), rule S13, on <see cref="CodeAssist.Suggest"/>.
/// The examples are those of AC-1 to AC-15 (<see cref="Examples"/>).
/// </summary>
public class SuggestionDetailsTests
{
    private static readonly (string Name, string Text)[] BankAndTraffic = [("Bank.ai", Assist.Bank), ("Traffic.ai", Assist.Traffic)];

    public static TheoryData<string> ModuleNamesData() => new(Assist.ModuleNames);

    // ---- AC-17 ----

    [Theory]
    [MemberData(nameof(ModuleNamesData))]
    public void AC17_each_member_of_a_built_in_module_has_its_description(string module)
    {
        var result = Suggest($"import {module}\n{module}.|");
        Assert.NotEmpty(result);

        foreach (var suggestion in result)
        {
            Assert.True(
                suggestion.Description == CityModules.Describe(module, suggestion.Name),
                $"{module}.{suggestion.Name} ({suggestion.Kind}): expected the description \"{CityModules.Describe(module, suggestion.Name)}\", got {Quoted(suggestion.Description)}.");
        }
    }

    [Fact]
    public void AC17_on_an_import_line_modules_have_their_description_and_classes_none()
    {
        var result = Suggest("import |", BankAndTraffic);
        Assert.NotEmpty(result);

        foreach (var suggestion in result)
        {
            var expected = suggestion.Kind == SuggestionKind.Module ? CityModules.Describe(suggestion.Name) : null;
            Assert.True(
                suggestion.Description == expected,
                $"{suggestion.Name} ({suggestion.Kind}) on an import line: expected the description {Quoted(expected)}, got {Quoted(suggestion.Description)}.");
        }
    }

    [Fact]
    public void AC17_every_other_suggestion_of_AC3_to_AC15_has_no_description_and_modules_have_theirs()
    {
        var problems = new List<string>();
        foreach (var example in Examples.From(3, 15))
        {
            foreach (var suggestion in SuggestIn(example.FileName, example.Marked, example.Others))
            {
                // Spec 021 ("Changes to earlier specs", AC-17): Enum suggestions have descriptions too.
                // Spec 025 K2: so has the Function wait_month.
                var expected = suggestion.Kind switch
                {
                    SuggestionKind.Module => CityModules.Describe(suggestion.Name),
                    SuggestionKind.Enum => BuiltinEnums.Describe(suggestion.Name),
                    SuggestionKind.Function when suggestion.Name == "wait_month" => WaitMonthAssistTests.Description,
                    _ => null,
                };
                if (suggestion.Description != expected)
                {
                    problems.Add($"{example}: {suggestion.Name} ({suggestion.Kind}) has {Quoted(suggestion.Description)}, expected {Quoted(expected)}");
                }
            }
        }

        Assert.True(problems.Count == 0, "Descriptions that S13 does not give:\n  " + string.Join("\n  ", problems));
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_set_tax_rate_has_module_and_rate_and_set_budget_module_and_amount()
    {
        var result = Suggest("import Economy\nEconomy.|");

        Assert.Equal(["module", "rate"], ParametersOf(result, "set_tax_rate", SuggestionKind.Method));
        Assert.Equal(["module", "amount"], ParametersOf(result, "set_budget", SuggestionKind.Method));
    }

    [Fact]
    public void AC18_expand_has_no_parameters()
        => Assert.Empty(ParametersOf(Suggest("import Housing\nHousing.|"), "expand", SuggestionKind.Method));

    /// <summary>S13: "A Function or Method has its parameter names in order", for every method of every module.</summary>
    [Theory]
    [MemberData(nameof(ModuleNamesData))]
    public void AC18_every_module_method_has_the_parameters_of_CityModules_All(string module)
    {
        var result = Suggest($"import {module}\n{module}.|");

        foreach (var method in CityModules.All.Single(info => info.Name == module).Methods)
        {
            Assert.Equal(method.Parameters, ParametersOf(result, method.Name, SuggestionKind.Method));
        }
    }

    [Fact]
    public void AC18_Bank_withdraw_has_amount()
        => Assert.Equal(["amount"], ParametersOf(Suggest("import Bank\nBank.|", ("Bank.ai", Assist.Bank)), "withdraw", SuggestionKind.Method));

    /// <summary>S13 on this.: a private method with no parameters has none.</summary>
    [Fact]
    public void AC18_S13_this_fee_has_none_and_this_withdraw_has_amount()
    {
        var result = SuggestIn("Bank.ai", Assist.Bank + "\n        this.|", (Main, ""));

        Assert.Empty(ParametersOf(result, "fee", SuggestionKind.Method));
        Assert.Equal(["amount"], ParametersOf(result, "withdraw", SuggestionKind.Method));
    }

    [Fact]
    public void AC18_a_players_function_area_has_w_and_h()
        => Assert.Equal(["w", "h"], ParametersOf(Suggest("var top = 1\nfunction area(w, h):\n    var a = w * h\n    |\nvar later = 2"), "area", SuggestionKind.Function));

    [Fact]
    public void AC18_print_has_values()
        => Assert.Equal(["values"], ParametersOf(Suggest("|"), "print", SuggestionKind.Function));

    [Fact]
    public void AC18_range_has_start_and_end()
        => Assert.Equal(["start", "end"], ParametersOf(Suggest("for i in |"), "range", SuggestionKind.Function));

    [Fact]
    public void AC18_every_keyword_variable_module_class_and_attribute_has_no_parameters()
    {
        var problems = new List<string>();
        foreach (var example in Examples.All)
        {
            foreach (var suggestion in SuggestIn(example.FileName, example.Marked, example.Others))
            {
                if (suggestion.Parameters is null)
                {
                    problems.Add($"{example}: {suggestion.Name} ({suggestion.Kind}) has null Parameters (empty is expected for none)");
                }
                else if (suggestion.Kind is not (SuggestionKind.Function or SuggestionKind.Method) && suggestion.Parameters.Count > 0)
                {
                    problems.Add($"{example}: {suggestion.Name} ({suggestion.Kind}) has the parameters [{string.Join(", ", suggestion.Parameters)}]");
                }
            }
        }

        Assert.True(problems.Count == 0, "Parameters where S13 gives none:\n  " + string.Join("\n  ", problems));
    }

    private static IReadOnlyList<string> ParametersOf(IReadOnlyList<Suggestion> result, string name, SuggestionKind kind)
    {
        var found = result.Where(suggestion => suggestion.Name == name && suggestion.Kind == kind).ToArray();
        Assert.True(found.Length == 1, $"Expected one {kind} {name} in the result, found {found.Length}. The result: {Show(result)}");
        Assert.True(found[0].Parameters is not null, $"{kind} {name} has null Parameters.");
        return found[0].Parameters;
    }

    private static string Quoted(string? text) => text is null ? "null" : $"\"{text}\"";
}
