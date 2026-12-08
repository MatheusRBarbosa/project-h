using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 036 AC-17 (D2: "code assistance offers them and SurplusMode.STORE"), on <see cref="CodeAssist.Suggest"/> and
/// <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The full member sets of spec 035's
/// UtilitiesCodeAssistTests are restated there.
/// </summary>
public class StorageCodeAssistTests
{
    [Fact]
    public void AC17_after_Utilities_dot_the_five_variables_and_two_methods_are_offered_with_their_descriptions_and_parameters()
    {
        var result = Suggest("import Utilities\nUtilities.|");

        foreach (var (name, kind) in new[]
                 {
                     ("storage_count", SuggestionKind.Attribute), ("storage_capacity", SuggestionKind.Attribute), ("stored", SuggestionKind.Attribute),
                     ("drawn", SuggestionKind.Attribute), ("storage_cost", SuggestionKind.Attribute),
                     ("build_storage", SuggestionKind.Method), ("remove_storage", SuggestionKind.Method),
                 })
        {
            var found = result.Where(suggestion => suggestion.Name == name).ToArray();
            Assert.True(found.Length == 1 && found[0].Kind == kind, $"After Utilities. expected {kind} {name} once, got {Show(result)}.");
            Assert.Equal(CityModules.Describe("Utilities", name), found[0].Description);
        }

        Assert.Equal(["x?", "z?"], result.Single(suggestion => suggestion.Name == "build_storage").Parameters.ToArray());
        Assert.Empty(result.Single(suggestion => suggestion.Name == "remove_storage").Parameters);
        Assert.Empty(result.Single(suggestion => suggestion.Name == "stored").Parameters);
    }

    [Theory]
    [InlineData("print(SurplusMode.|")]
    [InlineData("import Utilities\nUtilities.set_surplus(SurplusMode.|")]
    public void AC17_after_SurplusMode_dot_STORE_is_offered_third(string marked)
        => Suggests("EnumMember: WASTE SELL STORE", marked);

    [Fact]
    public void AC17_SurplusMode_STORE_has_its_description_and_no_parameters()
    {
        var store = Suggest("print(SurplusMode.ST|").SingleOrDefault(suggestion => suggestion.Name == "STORE");

        Assert.True(store is not null, "After SurplusMode.ST code assistance offers no STORE.");
        Assert.Equal(SuggestionKind.EnumMember, store!.Kind);
        Assert.Equal(BuiltinEnums.Describe("SurplusMode", "STORE"), store.Description);
        Assert.Empty(store.Parameters);
    }

    private const string HoverText =
        "import Utilities\n" +
        "Utilities.set_surplus(SurplusMode.STORE)\n" +
        "print(Utilities.build_storage(), Utilities.stored, Utilities.drawn)";

    /// <summary>Each word, by its line, first and last column, and its description ("Enum|member" for an enum member).</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 35, 39, "SurplusMode|STORE" },
        { 3, 17, 29, "Utilities|build_storage" },
        { 3, 44, 49, "Utilities|stored" },
        { 3, 62, 66, "Utilities|drawn" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC17_hovering_a_storage_word_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "SurplusMode" ? BuiltinEnums.Describe("SurplusMode", parts[1]) : CityModules.Describe(parts[0], parts[1]);
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
