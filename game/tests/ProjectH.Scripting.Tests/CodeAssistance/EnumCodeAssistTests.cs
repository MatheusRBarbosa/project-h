using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 021 (code assistance for enums), "Suggestions (Scripting)": AC-1 to AC-8, on the public contract
/// <see cref="CodeAssist.Suggest"/> and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>.
/// The spec 009 sets that gain the enums (A2) are updated in SuggestionsTests (EnumNames).
///
/// Tests named AC&lt;n&gt;_A&lt;k&gt;_… check a sentence of rule A&lt;k&gt; that the criterion does not spell out.
/// </summary>
public class EnumCodeAssistTests
{
    // Restated by spec 039 (E1, G4): TaxType gains OFFICE, fourth.
    private const string TaxOptions = "EnumMember: TaxType.HOUSING TaxType.COMMERCIAL TaxType.INDUSTRY TaxType.OFFICE";
    // Changed by spec 059 (A1, D1): ServiceType has four members, so set_budget offers four options.
    private const string BudgetOptions = "EnumMember: ServiceType.HEALTH ServiceType.SECURITY ServiceType.EMERGENCY ServiceType.EDUCATION";
    private const string TaxMembers = "EnumMember: HOUSING COMMERCIAL INDUSTRY OFFICE";
    // Spec 033 D3: ZoneType is offered wherever TaxType and ServiceType are.
    // Spec 035 F4: and SurplusMode. Spec 043 E4: and EducationLevel.
    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy
    // Spec 025 K1: Function wait_month is suggested wherever print is.
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    /// <summary>The S11 set with import Economy on line 1 (AC-3).</summary>
    private const string S11WithEconomy = ValueStart + "; Module: Economy; " + EnumNames;

    private static readonly (string Name, string Text)[] MainWithHelper = [(Main, Examples.MainWithHelper)];

    // ---- AC-1 The options of set_tax_rate (A4) ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate( |")]
    [InlineData("import Economy\nEconomy.set_tax_rate(Ta|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(xyz|")]
    [InlineData("import Economy\nif Economy.set_tax_rate(|")]
    [InlineData("import Economy\nif true:\n    Economy.set_tax_rate(|")]
    public void AC1_the_first_argument_of_set_tax_rate_suggests_exactly_the_three_TaxType_values(string marked)
        => Suggests(TaxOptions, marked);

    /// <summary>A4: "The word may be empty or partly typed … it does not narrow the result (S2)", and S2: what follows the caret does not matter.</summary>
    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(|)")]
    [InlineData("import Economy\nEconomy.set_tax_rate(  TaxType|, 5)")]
    [InlineData("import Economy\nprint(Economy.set_tax_rate(|")]
    [InlineData("import Economy\nvar ok = Economy.set_tax_rate(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(|TaxType.HOUSING, 5)")]
    public void AC1_A4_other_first_argument_positions_give_the_same_options(string marked)
        => Suggests(TaxOptions, marked);

    /// <summary>AC-1's class-file rows: in a method (caret on line 4) and in an attribute's initial value (line 3).</summary>
    [Theory]
    [InlineData("import Economy\nclass Traffic:\n    function f():\n        Economy.set_tax_rate(|")]
    [InlineData("import Economy\nclass Traffic:\n    var ok = Economy.set_tax_rate(|")]
    public void AC1_in_a_class_file_that_imports_Economy_the_options_are_given_too(string marked)
        => SuggestsIn("Traffic.ai", TaxOptions, marked, MainWithHelper);

    [Fact]
    public void AC1_each_option_has_its_member_description_and_no_parameters()
        => ShouldHaveEnumMemberDetails(Suggest("import Economy\nEconomy.set_tax_rate(|"), "TaxType", fullNames: true);

    // ---- AC-1b Look-alikes that are not A4 positions ----

    public static TheoryData<string, string> LookAlikes => new()
    {
        { "import Economy\nEconomy.set_tax_rate((|", S11WithEconomy },
        { "import Housing\nHousing.set_tax_rate(|", $"{ValueStart}; Module: Housing; {EnumNames}" },
        { "import Economy\nset_tax_rate(|", S11WithEconomy },
    };

    [Theory]
    [MemberData(nameof(LookAlikes))]
    public void AC1b_a_look_alike_gives_the_usual_set_with_no_EnumMember(string marked, string expected)
        => Suggests(expected, marked);

    /// <summary>AC-1b: the argument on the next line gets what spec 009 gives for that line today (a line start, S10), no EnumMember.</summary>
    [Fact]
    public void AC1b_the_argument_on_the_next_line_gets_the_line_start_set()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month; Module: Economy", "import Economy\nEconomy.set_tax_rate(\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC1b_Economy_imported_only_by_another_file_gives_no_options()
        => Suggests(
            $"{ValueStart}; Class: Traffic; {EnumNames}",
            "import Traffic\nEconomy.set_tax_rate(|",
            ("Traffic.ai", "import Economy\nclass Traffic:"));

    // ---- AC-2 The options of set_budget (A4) ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_budget(|")]
    [InlineData("import Economy\nEconomy.set_budget( He|")]
    public void AC2_the_first_argument_of_set_budget_suggests_exactly_the_four_ServiceType_options(string marked) // renamed by spec 059 (A1)
        => Suggests(BudgetOptions, marked);

    [Fact]
    public void AC2_the_option_has_its_member_description_and_no_parameters()
        => ShouldHaveEnumMemberDetails(Suggest("import Economy\nEconomy.set_budget(|"), "ServiceType", fullNames: true);

    // ---- AC-3 Not an option position ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(TaxType.HOUSING, |")]
    [InlineData("import Economy\nEconomy.set_tax_rate(1 + |")]
    public void AC3_the_rate_or_after_an_operator_gives_the_S11_set(string marked)
        => Suggests(S11WithEconomy, marked);

    [Fact]
    public void AC3_after_TaxType_dot_inside_the_brackets_the_members_by_short_name()
        => Suggests(TaxMembers, "import Economy\nEconomy.set_tax_rate(TaxType.|");

    [Fact]
    public void AC3_without_import_Economy_no_options()
        => Suggests($"{ValueStart}; {EnumNames}", "Economy.set_tax_rate(|");

    [Fact]
    public void AC3_a_players_class_with_a_set_tax_rate_method_gives_no_options()
        => Suggests(
            $"{ValueStart}; Class: Bank; {EnumNames}",
            "import Bank\nBank.set_tax_rate(|",
            ("Bank.ai", "class Bank:\n    function set_tax_rate(a):\n        return a"));

    /// <summary>A4: "M is Economy": another case, or another module, is not an A4 position.</summary>
    [Theory]
    [InlineData("import Economy\nimport Housing\nHousing.set_tax_rate(|", "Module: Economy Housing")]
    [InlineData("import Economy\nset_tax_rate(|", "Module: Economy")]
    [InlineData("import Economy\nEconomy.set_tax_rate(TaxType.HOUSING, 5)\nprint(|", "Module: Economy")]
    public void AC3_A4_only_Economy_dot_set_tax_rate_on_the_same_line_gives_options(string marked, string modules)
        => Suggests($"{ValueStart}; {modules}; {EnumNames}", marked);

    /// <summary>A4 "on the same line": the call's bracket on the line above does not count.</summary>
    [Fact]
    public void AC3_A4_a_bracket_on_the_line_above_does_not_count()
    {
        var names = Suggest("import Economy\nEconomy.set_tax_rate(\n|").Select(suggestion => suggestion.Name).ToArray();

        Assert.DoesNotContain("TaxType.HOUSING", names);
    }

    // ---- AC-4 Enum members after a dot (A3) ----

    [Theory]
    [InlineData("print(TaxType.|")]
    [InlineData("TaxType.HO|")]
    [InlineData("TaxType.|")]
    [InlineData("var t = TaxType.|")]
    [InlineData("if x == TaxType.|")]
    public void AC4_after_TaxType_dot_its_three_members(string marked)
        => Suggests(TaxMembers, marked);

    [Fact]
    public void AC4_after_ServiceType_dot_its_four_members() // changed by spec 059 (A1): renamed after the four members
        => Suggests("EnumMember: HEALTH SECURITY EMERGENCY EDUCATION", "var s = ServiceType.|");

    [Fact]
    public void AC4_in_a_class_method_after_TaxType_dot_the_three_members()
        => SuggestsIn("Bank.ai", TaxMembers, "class Bank:\n    function f():\n        var k = TaxType.|", (Main, ""));

    /// <summary>A2 / A3 "in every file": in an attribute's initial value too.</summary>
    [Fact]
    public void AC4_A3_in_an_attributes_initial_value_after_TaxType_dot_the_three_members()
        => SuggestsIn("Bank.ai", TaxMembers, "class Bank:\n    var k = TaxType.|", (Main, ""));

    [Theory]
    [InlineData("TaxType")]
    [InlineData("ServiceType")]
    public void AC4_each_member_has_its_description_and_no_parameters(string enumName)
        => ShouldHaveEnumMemberDetails(Suggest($"print({enumName}.|"), enumName, fullNames: false);

    [Theory]
    [InlineData("print(taxtype.|")]
    [InlineData("print(TaxType.HOUSING.|")]
    [InlineData("print(TAXTYPE.|")]
    [InlineData("print(Servicetype.|")]
    public void AC4_another_case_or_a_dot_after_a_member_gives_nothing(string marked)
        => Suggests("nothing", marked);

    // ---- AC-5 Enum names in expressions (A2) ----

    /// <summary>The AC-10 rows of spec 009 (its sets, with the enums, are checked in SuggestionsTests), plus AC-12's range( and AC-15's attribute value.</summary>
    public static TheoryData<string, string> ExpressionPositions()
    {
        const string ac10Above = "import Economy\nvar rate = 5\nfunction f():\n    return 1\n";
        var data = new TheoryData<string, string>();
        foreach (var line5 in new[]
                 {
                     "if |", "while |", "var x = |", "rate = |", "print(|", "print(1, |", "var x = rate + |", "if rate == |",
                     "if rate > 1 and |", "if not |", "elif |", "    return |",
                 })
        {
            data.Add(Main, ac10Above + line5);
        }

        data.Add(Main, "var n = 3\nfor i in range(|");
        data.Add("Traffic.ai", "import Housing\nclass Traffic:\n    var speed = |");
        return data;
    }

    [Theory]
    [MemberData(nameof(ExpressionPositions))]
    public void AC5_where_a_value_can_be_typed_TaxType_and_ServiceType_are_suggested_with_their_descriptions(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, MainWithHelper);

        var enums = result.Where(suggestion => suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(
            // Spec 033 D3: and ZoneType. Restated by spec 043 (E4): and EducationLevel.
            enums.Select(suggestion => suggestion.Name).Order(StringComparer.Ordinal).SequenceEqual(["EducationLevel", "IndustryTier", "LeisureType", "ServiceType", "SurplusMode", "TaxType", "TransportMode", "WorldEconomy", "ZoneType"]), // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy
            $"Suggest in {fileName} = {Show(marked)}: expected Enum {{EducationLevel, ServiceType, SurplusMode, TaxType, ZoneType}}, got {Show(result)}");
        foreach (var suggestion in enums)
        {
            Assert.Equal(BuiltinEnums.Describe(suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }

        Assert.DoesNotContain(result, suggestion => suggestion.Kind == SuggestionKind.EnumMember);
    }

    /// <summary>A2: "in every file, imported or not": in a class method, with no import at all.</summary>
    [Fact]
    public void AC5_A2_in_a_class_method_with_no_import_the_enums_are_suggested()
        => SuggestsIn("Traffic.ai", $"Keyword: true false null not this; Function: print wait_month; Variable: dt; {EnumNames}", "class Traffic:\n    function go(dt):\n        print(|", MainWithHelper);

    // ---- AC-6 Not at a line start, on imports, or after other dots (A2, A5) ----

    /// <summary>A2: not at the start of a line (S10), on import lines (S5) or after a dot. Spec 009's tests of AC-5 to AC-8 and AC-15 check the full sets; this checks the enums are absent.</summary>
    [Theory]
    [InlineData(Main, "|")]
    [InlineData(Main, "import Economy\nvar x = 1\n|")]
    [InlineData(Main, "if true:\n    |")]
    [InlineData(Main, "function f(a):\n    |")]
    [InlineData(Main, "import |")]
    [InlineData(Main, "import Housing\nHousing.|")]
    [InlineData(Main, "var |")]
    [InlineData("Traffic.ai", "import Housing\nclass Traffic:\n    |")]
    [InlineData("Traffic.ai", "class Traffic:\n    function go():\n        |")]
    [InlineData("Traffic.ai", "|")]
    public void AC6_no_enum_at_a_line_start_on_an_import_line_or_after_a_module_dot(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, MainWithHelper);

        var enums = result.Where(suggestion => suggestion.Kind is SuggestionKind.Enum or SuggestionKind.EnumMember
                || suggestion.Name is "TaxType" or "ServiceType")
            .Select(suggestion => $"{suggestion.Name} ({suggestion.Kind})")
            .ToArray();
        Assert.True(enums.Length == 0, $"Suggest in {fileName} = {Show(marked)} offers {string.Join(", ", enums)}.");
    }

    [Fact]
    public void AC6_a_TaxType_ai_file_is_not_offered_on_an_import_line()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |", ("TaxType.ai", "class TaxType:")); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    /// <summary>A5: "gives no Class suggestion", also where names are suggested; the ServiceType.ai file the same way.</summary>
    [Fact]
    public void AC6_A5_files_named_after_the_enums_give_no_Class_suggestion_anywhere()
    {
        (string Name, string Text)[] files = [("TaxType.ai", "class TaxType:"), ("ServiceType.ai", "class ServiceType:\n    var HEALTH = 1")];

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |", files); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
        Suggests($"{ValueStart}; {EnumNames}", "print(|", files);
        Suggests("Keyword: var if while for function run_once import; Function: print wait_month", "|", files); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai
        Suggests("EnumMember: HEALTH SECURITY EMERGENCY EDUCATION", "print(ServiceType.|", files); // changed by spec 059 (A1)
    }

    [Fact]
    public void AC6_Housing_dot_is_unchanged()
        => Suggests("Attribute: demand capacity building_count availability build_cost; Method: expand contract", "import Housing\nHousing.|");

    // ---- AC-7 Hover (A6) ----

    private const string HoverText =
        "import Economy\n" +
        "Economy.set_tax_rate(TaxType.HOUSING, 5)\n" +
        "print(ServiceType.HEALTH, TaxType.HOUSE)\n" +
        "print(\"TaxType.HOUSING\") # TaxType";

    /// <summary>Each word of lines 2 and 3 that A6 describes, by its first and last column.</summary>
    public static TheoryData<int, int, int, string, string?> HoverWords => new()
    {
        { 2, 22, 28, "TaxType", null },
        { 2, 30, 36, "TaxType", "HOUSING" },
        { 3, 7, 17, "ServiceType", null },
        { 3, 19, 24, "ServiceType", "HEALTH" },
        { 3, 27, 33, "TaxType", null },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC7_every_character_of_an_enum_or_its_member_gives_its_description(int line, int first, int last, string enumName, string? member)
    {
        var expected = member is null ? BuiltinEnums.Describe(enumName) : BuiltinEnums.Describe(enumName, member);
        foreach (var withImport in new[] { true, false })
        {
            var (files, shift) = HoverFiles(withImport);
            for (var column = first; column <= last; column++)
            {
                var actual = CodeAssist.Describe(files, Main, line - shift, column);
                Assert.True(expected == actual,
                    $"Describe at line {line} (of the text {(withImport ? "with" : "without")} import Economy), column {column}: expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
            }
        }
    }

    [Fact]
    public void AC7_HOUSE_an_unknown_member_gives_null()
    {
        var files = Files((Main, HoverText));
        for (var column = 35; column <= 39; column++)
        {
            Assert.Null(CodeAssist.Describe(files, Main, 3, column));
        }
    }

    [Fact]
    public void AC7_a_string_and_a_comment_give_null_everywhere()
    {
        var files = Files((Main, HoverText));
        var line4 = HoverText.Split('\n')[3];
        for (var column = 1; column <= line4.Length; column++)
        {
            Assert.True(CodeAssist.Describe(files, Main, 4, column) is null, $"Describe at line 4, column {column} is not null.");
        }
    }

    [Fact]
    public void AC7_without_import_Economy_Economy_and_set_tax_rate_give_null()
    {
        var (files, _) = HoverFiles(withImport: false);
        for (var column = 1; column <= "Economy.set_tax_rate".Length; column++)
        {
            Assert.True(CodeAssist.Describe(files, Main, 1, column) is null, $"Without import Economy, Describe at line 1, column {column} is not null.");
        }
    }

    /// <summary>A6: "no import needed", "anywhere outside strings and comments", in a class file too.</summary>
    [Fact]
    public void AC7_A6_in_a_class_file_an_enum_and_its_member_have_their_descriptions()
    {
        var files = Files((Main, ""), ("Bank.ai", "class Bank:\n    var kind = ServiceType.HEALTH"));

        Assert.Equal(BuiltinEnums.Describe("ServiceType"), CodeAssist.Describe(files, "Bank.ai", 2, 16));
        Assert.Equal(BuiltinEnums.Describe("ServiceType", "HEALTH"), CodeAssist.Describe(files, "Bank.ai", 2, 28));
    }

    /// <summary>A6: the member is described only "after TaxType. / ServiceType." that the enum has: another enum's member, or another case, has none.</summary>
    [Theory]
    [InlineData("print(TaxType.HEALTH)", 16)]
    [InlineData("print(ServiceType.HOUSING)", 20)]
    [InlineData("print(taxtype.HOUSING)", 16)]
    [InlineData("print(taxtype.HOUSING)", 8)]
    [InlineData("print(HOUSING)", 8)]
    [InlineData("var TaxTypes = 1", 6)]
    public void AC7_A6_words_that_are_not_an_enum_or_its_member_give_null(string text, int column)
        => Assert.Null(CodeAssist.Describe(Files((Main, text)), Main, 1, column));

    private static (Dictionary<string, string> Files, int Shift) HoverFiles(bool withImport)
        => withImport
            ? (Files((Main, HoverText)), 0)
            : (Files((Main, HoverText[(HoverText.IndexOf('\n') + 1)..])), 1);

    // ---- AC-7b When the list opens by itself (A8) ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate( |")]
    [InlineData("import Economy\nEconomy.set_budget(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(|)")]
    public void AC7b_OpensListAt_is_true_at_an_A4_position_with_an_empty_word(string marked)
        => ShouldOpen(true, marked);

    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(Ta|")]
    [InlineData("import Economy\nEconomy.set_tax_rate((|")]
    [InlineData("import Economy\nprint(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(TaxType.HOUSING, |")]
    [InlineData("import Housing\nHousing.set_tax_rate(|")]
    [InlineData("Economy.set_tax_rate(|")]
    public void AC7b_OpensListAt_is_false_elsewhere(string marked)
        => ShouldOpen(false, marked);

    /// <summary>A8: false at "every non-A4 position": the rows of AC-1b, after TaxType., and a class with a method of that name.</summary>
    [Theory]
    [InlineData("import Economy\nEconomy.set_tax_rate(\n|")]
    [InlineData("import Economy\nset_tax_rate(|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(TaxType.|")]
    [InlineData("import Economy\nEconomy.set_budget(He|")]
    [InlineData("import Economy\nEconomy.set_tax_rate(1 + |")]
    [InlineData("import Economy\nEconomy.|")]
    [InlineData("import Economy\n|")]
    public void AC7b_A8_OpensListAt_is_false_at_other_non_A4_positions(string marked)
        => ShouldOpen(false, marked);

    [Fact]
    public void AC7b_A8_OpensListAt_is_false_for_a_players_class_and_for_Economy_imported_elsewhere()
    {
        var (bankText, bankLine, bankColumn) = Caret("import Bank\nBank.set_tax_rate(|");
        Assert.False(CodeAssist.OpensListAt(Files((Main, bankText), ("Bank.ai", "class Bank:\n    function set_tax_rate(a):\n        return a")), Main, bankLine, bankColumn));

        var (mainText, mainLine, mainColumn) = Caret("import Traffic\nEconomy.set_tax_rate(|");
        Assert.False(CodeAssist.OpensListAt(Files((Main, mainText), ("Traffic.ai", "import Economy\nclass Traffic:")), Main, mainLine, mainColumn));
    }

    /// <summary>A8 holds in a class file that imports Economy, as A4 does.</summary>
    [Fact]
    public void AC7b_A8_OpensListAt_is_true_in_a_class_file_that_imports_Economy()
    {
        var (text, line, column) = Caret("import Economy\nclass Traffic:\n    function f():\n        Economy.set_budget(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, Examples.MainWithHelper), ("Traffic.ai", text)), "Traffic.ai", line, column));
    }

    [Fact]
    public void AC7b_OpensListAt_is_false_at_the_only_position_of_an_empty_main_ai()
        => Assert.False(CodeAssist.OpensListAt(Files((Main, "")), Main, 1, 1));

    [Fact]
    public void AC7b_OpensListAt_null_arguments_throw_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CodeAssist.OpensListAt(null!, Main, 1, 1));
        Assert.Throws<ArgumentNullException>(() => CodeAssist.OpensListAt(Files((Main, "")), null!, 1, 1));
        Assert.Throws<ArgumentNullException>(() => CodeAssist.OpensListAt(new Dictionary<string, string> { [Main] = null! }, Main, 1, 1));
        Assert.Throws<ArgumentNullException>(() => CodeAssist.OpensListAt(new Dictionary<string, string> { [Main] = "import Bank\n", ["Bank.ai"] = null! }, Main, 2, 1));
    }

    [Fact]
    public void AC7b_OpensListAt_a_fileName_not_in_files_throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => CodeAssist.OpensListAt(Files((Main, "")), "Bank.ai", 1, 1));
        Assert.Throws<ArgumentException>(() => CodeAssist.OpensListAt(Files(("Bank.ai", Assist.Bank)), Main, 1, 1));
    }

    [Fact]
    public void AC7b_OpensListAt_a_line_or_column_outside_the_file_throws_ArgumentOutOfRangeException()
    {
        var files = Files((Main, "var x = 1\nprint(x)"));

        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(files, Main, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(files, Main, 3, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(files, Main, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(files, Main, 1, 11));
        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(files, Main, 2, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => CodeAssist.OpensListAt(Files((Main, "ab\r\ncd")), Main, 1, 4));
    }

    private static void ShouldOpen(bool expected, string marked)
    {
        var (text, line, column) = Caret(marked);
        var actual = CodeAssist.OpensListAt(Files((Main, text)), Main, line, column);
        Assert.True(actual == expected, $"OpensListAt in main.ai = {Show(marked)}: expected {expected}, got {actual}.");
    }

    // ---- AC-8 Robust ----

    /// <summary>Spec 009 AC-19's texts (as in RobustnessAndPositionsTests), each with the two lines of AC-8 appended.</summary>
    private static readonly Dictionary<string, string> BrokenTexts = new(StringComparer.Ordinal)
    {
        ["empty"] = "",
        ["only spaces"] = "     ",
        ["unterminated string"] = "print(\"abc",
        ["tabs and spaces mixed"] = "if x\n\tprint(1)\n    print(2)",
        ["unknown characters after a statement"] = "var x = 1;@$",
        ["class line in main"] = "class A:",
        ["this alone"] = "this",
        ["brackets"] = ")))((",
        ["a 10,000-character line"] = RobustnessAndPositionsTests.LongLine(),
    };

    public static TheoryData<string> BrokenTextNames() => new(BrokenTexts.Keys);

    [Theory]
    [MemberData(nameof(BrokenTextNames))]
    public void AC8_neither_Suggest_Describe_nor_OpensListAt_throws_with_the_enum_lines_appended(string name)
    {
        foreach (var last in new[] { "Economy.set_tax_rate(", "TaxType." })
        {
            var text = BrokenTexts[name] + "\n" + last;
            EveryPosition(Main, Files((Main, text)), $"main.ai = {name} + {last}");
            EveryPosition(Main, Files((Main, "import Economy\n" + text)), $"main.ai = import Economy / {name} + {last}");
            EveryPosition("Traffic.ai", Files((Main, "import Traffic"), ("Traffic.ai", text)), $"Traffic.ai = {name} + {last}");
        }
    }

    // ---- Helpers ----

    /// <summary>
    /// Each suggestion is an EnumMember of <paramref name="enumName"/> with the description BuiltinEnums.Describe(enum, member)
    /// and no parameters. Full names are "TaxType.HOUSING" (A4); short names are "HOUSING" (A3).
    /// </summary>
    private static void ShouldHaveEnumMemberDetails(IReadOnlyList<Suggestion> result, string enumName, bool fullNames)
    {
        Assert.NotEmpty(result);
        var problems = new List<string>();
        foreach (var suggestion in result)
        {
            if (suggestion.Kind != SuggestionKind.EnumMember)
            {
                problems.Add($"{suggestion.Name} is a {suggestion.Kind}, not an EnumMember");
                continue;
            }

            var prefix = enumName + ".";
            var member = fullNames && suggestion.Name.StartsWith(prefix, StringComparison.Ordinal) ? suggestion.Name[prefix.Length..] : suggestion.Name;
            var expected = BuiltinEnums.Describe(enumName, member);
            if (suggestion.Description != expected)
            {
                problems.Add($"{suggestion.Name}: expected the description \"{expected}\", got \"{suggestion.Description}\"");
            }

            if (suggestion.Parameters is null || suggestion.Parameters.Count != 0)
            {
                problems.Add($"{suggestion.Name}: expected no parameters (empty), got {(suggestion.Parameters is null ? "null" : $"[{string.Join(", ", suggestion.Parameters)}]")}");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    private static void EveryPosition(string fileName, Dictionary<string, string> files, string what)
    {
        var lines = files[fileName].Split('\n');
        WithinDeadline(TimeSpan.FromSeconds(120), $"Suggest, Describe and OpensListAt at every position of {what}", () =>
        {
            for (var line = 1; line <= lines.Length; line++)
            {
                for (var column = 1; column <= lines[line - 1].Length + 1; column++)
                {
                    try
                    {
                        Assert.NotNull(CodeAssist.Suggest(files, fileName, line, column));
                        _ = CodeAssist.Describe(files, fileName, line, column);
                        _ = CodeAssist.OpensListAt(files, fileName, line, column);
                    }
                    catch (Exception exception) when (exception is not Xunit.Sdk.XunitException)
                    {
                        throw new Xunit.Sdk.XunitException(
                            $"{what}: at line {line}, column {column}, {exception.GetType().Name} was thrown: {exception.Message}\n{exception}");
                    }
                }
            }
        });
    }
}
