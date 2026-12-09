using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 009 (code suggestions and descriptions), "Suggestions (Scripting)": AC-1 to AC-16, on the public contract
/// <see cref="CodeAssist.Suggest"/>. Notation: see <see cref="Assist"/>.
///
/// Tests named AC&lt;n&gt;_S&lt;k&gt;_... check a sentence of rule S&lt;k&gt; that the criterion does not spell out, under
/// the criterion that gives examples of that rule. The rules are normative (spec 009, "Rules").
/// </summary>
public class SuggestionsTests
{
    // Spec 033 D3 ("Changes to earlier specs"): Administration is offered on import lines like the other modules.
    // Spec 035 F4: and Utilities. Spec 037 E3: and Telecom. Spec 039 G4: and Offices. Spec 040 G5: and Security. Spec 041 G5: and Emergency.
    private const string Modules = "Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents"; // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    // Spec 017 AC-9 adds build_cost; spec 019 AC-10 adds availability.
    private const string HousingMembers = "Attribute: demand capacity building_count availability build_cost; Method: expand contract";
    // Spec 025 K1 ("Changes to earlier specs"): wherever Function print is expected, Function wait_month is too.
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    /// <summary>
    /// Spec 021 A2 ("Changes to earlier specs": S11 / S12, AC-10, AC-12, AC-14, AC-15): every position where S11 suggests
    /// names also suggests the two built-in enums, in every file, imported or not. Appended to every S11 set below.
    /// </summary>
    // Spec 033 D3: ZoneType is offered wherever the enum names are.
    // Spec 035 F4: and SurplusMode.
    private const string EnumNames = "; Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    private static readonly (string Name, string Text)[] BankFile = [("Bank.ai", Assist.Bank)];
    private static readonly (string Name, string Text)[] BankAndTraffic = [("Bank.ai", Assist.Bank), ("Traffic.ai", Assist.Traffic)];
    private static readonly (string Name, string Text)[] MainWithHelper = [(Main, Examples.MainWithHelper)];

    public static TheoryData<string> ModuleNamesData() => new(Assist.ModuleNames);

    // ---- AC-1: members of a built-in module (S6) ----

    [Fact]
    public void AC1_Housing_dot_suggests_its_five_variables_and_two_methods()
        => Suggests(HousingMembers, "import Housing\nHousing.|");

    [Fact]
    public void AC1_S2_the_letters_already_typed_do_not_narrow_the_members()
        => Suggests(HousingMembers, "import Housing\nHousing.dem|");

    [Theory]
    [MemberData(nameof(ModuleNamesData))]
    public void AC1_each_module_dot_suggests_exactly_its_variables_and_methods_from_CityModules_All(string module)
        => Suggests(MembersOf(module), $"import {module}\n{module}.|");

    [Fact]
    public void AC1_Health_does_not_offer_base_cost_or_base_salary()
    {
        var names = Suggest("import Health\nHealth.|").Select(suggestion => suggestion.Name).ToArray();

        Assert.DoesNotContain("base_cost", names);
        Assert.DoesNotContain("base_salary", names);
    }

    [Theory]
    [InlineData("import Housing\nHousing.|demand")]
    [InlineData("import Housing\nHousing.de|mand")]
    [InlineData("import Housing\nHousing.|xyz(1, 2) # what follows")]
    public void AC1_S2_what_follows_the_caret_does_not_matter(string marked)
        => Suggests(HousingMembers, marked);

    // ---- AC-2: a dot after anything else gives nothing (S6) ----

    [Theory]
    [InlineData("Housing.|")]
    [InlineData("import Housing\nhousing.|")]
    [InlineData("var x = 1\nx.|")]
    [InlineData("import Housing\nHousing.demand.|")]
    [InlineData("print(3.|")]
    [InlineData("this.|")]
    public void AC2_a_dot_after_anything_but_an_imported_module_or_class_gives_nothing(string marked)
        => Suggests("nothing", marked);

    // ---- AC-3: public members of a player's class (S6) ----

    [Fact]
    public void AC3_Bank_dot_suggests_its_public_attribute_and_method()
        => Suggests("Attribute: name; Method: withdraw", "import Bank\nBank.|", BankFile);

    [Fact]
    public void AC3_members_are_read_even_when_the_class_file_has_a_Lex_error()
    {
        var broken = Assist.Bank.Replace("    var name = \"city bank\"", "    var name = \"city bank\";");
        Assert.NotEqual(Assist.Bank, broken);

        Suggests("Attribute: name; Method: withdraw", "import Bank\nBank.|", ("Bank.ai", broken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("    var name = \"city bank\"\n    function withdraw(amount):\n        return amount")]
    public void AC3_a_class_file_that_is_empty_or_has_no_class_line_gives_nothing(string bank)
        => Suggests("nothing", "import Bank\nBank.|", ("Bank.ai", bank));

    [Fact]
    public void AC3_without_import_Bank_it_gives_nothing()
        => Suggests("nothing", "Bank.|", BankFile);

    /// <summary>S6: "A member line that cannot be read is skipped"; members are only the lines directly in the class block; public is public.</summary>
    [Fact]
    public void AC3_S6_unreadable_member_lines_and_lines_inside_methods_are_not_members()
    {
        const string bank =
            "class Bank:\n" +
            "    var\n" +
            "    function (:\n" +
            "    public var name = \"city bank\"\n" +
            "    private var balance = 1\n" +
            "    public function withdraw(amount):\n" +
            "        var local = 1\n" +
            "        function inner():\n" +
            "        return local\n" +
            "    private function fee():\n" +
            "        return 5\n" +
            "    function";

        Suggests("Attribute: name; Method: withdraw", "import Bank\nBank.|", ("Bank.ai", bank));
    }

    /// <summary>S6 and S12: a class file sees the classes it imports, through their public members.</summary>
    [Fact]
    public void AC3_S6_a_class_file_that_imports_Bank_gets_its_public_members()
        => SuggestsIn("Traffic.ai", "Attribute: name; Method: withdraw", "import Bank\nclass Traffic:\n    function go():\n        return Bank.|", BankFile);

    // ---- AC-4: this. (S6) ----

    [Fact]
    public void AC4_this_dot_in_a_method_suggests_every_member_public_and_private()
        => SuggestsIn("Bank.ai", "Attribute: balance name; Method: fee withdraw", Assist.Bank + "\n        this.|", (Main, ""));

    [Fact]
    public void AC4_this_dot_in_an_attributes_initial_value_suggests_the_same_but_not_its_own_line()
        => SuggestsIn(
            "Bank.ai",
            "Attribute: balance name; Method: fee withdraw",
            Assist.Bank.Replace("class Bank:\n", "class Bank:\n    var total = this.|\n"),
            (Main, ""));

    /// <summary>S6: this. gives members "in a method body or in an attribute's initial value"; anywhere else, nothing.</summary>
    [Fact]
    public void AC4_S6_this_dot_directly_in_the_class_body_gives_nothing()
        => SuggestsIn("Traffic.ai", "nothing", "class Traffic:\n    var speed = 1\n    this.|");

    // ---- AC-5: import lines (S5) ----

    [Fact]
    public void AC5_import_suggests_every_module_and_every_class_of_the_project()
        => Suggests($"Module: {Modules}; Class: Bank Traffic", "import |", BankAndTraffic);

    [Fact]
    public void AC5_a_name_already_imported_is_not_suggested_again()
        => Suggests("Module: Population Economy Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents; Class: Bank Traffic", "import Housing\nimport |", BankAndTraffic); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC5_in_a_class_file_its_own_class_and_main_are_not_suggested()
        => SuggestsIn("Bank.ai", $"Module: {Modules}; Class: Traffic", "import |\n" + Assist.Bank, (Main, ""), ("Traffic.ai", Assist.Traffic));

    [Theory]
    [InlineData("print(1)\nimport |")]
    [InlineData("    import |")]
    [InlineData("import Housing |")]
    public void AC5_import_in_the_wrong_place_or_after_the_name_gives_nothing(string marked)
        => Suggests("nothing", marked, BankAndTraffic);

    /// <summary>S2 on an import line: the letters typed do not narrow the list.</summary>
    [Fact]
    public void AC5_S2_import_with_letters_typed_suggests_the_same()
        => Suggests($"Module: {Modules}; Class: Bank Traffic", "import Ho|", BankAndTraffic);

    /// <summary>S4: blank lines and comment-only lines are ignored, so they do not stop "every line above is an import line".</summary>
    [Fact]
    public void AC5_S4_blank_and_comment_lines_above_do_not_count()
        => Suggests("Module: Population Economy Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents; Class: Bank Traffic", "# what this city uses\n\nimport Housing\n# more\nimport |", BankAndTraffic); // restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    /// <summary>S5: an imported class is taken off the list like a module.</summary>
    [Fact]
    public void AC5_S5_an_imported_class_is_not_suggested_again()
        => Suggests($"Module: {Modules}; Class: Traffic", "import Bank\nimport |", BankAndTraffic);

    /// <summary>S5: below the class line of a class file, an import line is in the wrong place.</summary>
    [Fact]
    public void AC5_S5_import_below_the_class_line_gives_nothing()
        => SuggestsIn("Traffic.ai", "nothing", "class Traffic:\nimport |", BankFile);

    // ---- AC-6: start of a line in main.ai (S10, S12) ----

    [Fact]
    public void AC6_empty_main_ai_suggests_the_line_start_keywords_and_print()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month", "|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC6_below_an_import_and_a_var_suggests_the_module_and_the_variable_but_not_import()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month; Module: Housing; Variable: total", "import Housing\nvar total = 1\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC6_letters_typed_do_not_narrow_and_import_is_offered_below_import_lines()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Housing", "import Housing\npr|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S4 and S10: comment-only and blank lines do not stop "every line above is an import line".</summary>
    [Fact]
    public void AC6_S4_blank_and_comment_lines_do_not_stop_import_being_offered()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Housing", "# setup\nimport Housing\n\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S12: the player's classes the file imports are names, of kind Class.</summary>
    [Fact]
    public void AC6_S12_an_imported_class_is_suggested_as_a_Class()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Class: Bank", "import Bank\n|", BankFile); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    // ---- AC-7: elif and else (S10) ----

    [Fact]
    public void AC7_after_an_if_block_elif_and_else_are_added()
        => Suggests("Keyword: var if while for function run_once elif else; Function: print wait_month", "if true:\n    print(1)\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC7_after_a_line_at_the_same_indentation_that_is_not_if_no_elif_or_else()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month", "if true:\n    print(1)\nprint(2)\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC7_after_a_while_block_no_elif_or_else()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month", "while true:\n    print(1)\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC7_an_inner_if_at_the_caret_indentation_gives_elif_and_else()
        => Suggests("Keyword: var if while for elif else; Function: print wait_month", "if true:\n    if false:\n        print(1)\n    |");

    /// <summary>S10: the nearest line above at the caret's indentation may be an elif.</summary>
    [Fact]
    public void AC7_S10_after_an_elif_block_elif_and_else_are_added()
        => Suggests("Keyword: var if while for function run_once elif else; Function: print wait_month", "if true:\n    print(1)\nelif false:\n    print(2)\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S4: blank and comment-only lines between the if block and the caret are ignored.</summary>
    [Fact]
    public void AC7_S4_blank_and_comment_lines_after_the_if_block_are_ignored()
        => Suggests("Keyword: var if while for function run_once elif else; Function: print wait_month", "if true:\n    print(1)\n\n# then\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S10: elif and else "wherever if is in the list", so also in a method of a class file.</summary>
    [Fact]
    public void AC7_S10_in_a_method_elif_and_else_follow_an_if_too()
        => SuggestsIn("Traffic.ai", "Keyword: var if while for return this elif else; Function: print wait_month", "class Traffic:\n    function go():\n        if true:\n            print(1)\n        |");

    // ---- AC-8: inside a function in main.ai (S10, S12) ----

    [Fact]
    public void AC8_inside_a_function_return_its_parameters_its_vars_and_every_top_level_var()
        => Suggests(
            "Keyword: var if while for return; Function: print wait_month area; Variable: top later w h a",
            "var top = 1\nfunction area(w, h):\n    var a = w * h\n    |\nvar later = 2");

    [Fact]
    public void AC8_below_the_function_no_variable_of_it()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month area", "function area(w, h):\n    var a = 1\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S12: main.ai's functions are suggested "defined anywhere in the file", also below the caret.</summary>
    [Fact]
    public void AC8_S12_a_function_defined_below_the_caret_is_suggested()
        => Suggests($"{ValueStart} later{EnumNames}", "print(|)\nfunction later():\n    return 1");

    /// <summary>S12: a function's own vars end with it; another function does not see them.</summary>
    [Fact]
    public void AC8_S12_another_functions_vars_are_not_suggested()
        => Suggests("Keyword: var if while for return; Function: print wait_month first second", "function first():\n    var inner = 1\nfunction second():\n    |");

    // ---- AC-9: blocks (S12) ----

    [Fact]
    public void AC9_variables_of_ended_blocks_and_loops_are_not_suggested()
        => Suggests($"{ValueStart}; Variable: a b{EnumNames}", "var a = 1\nif a:\n    var b = 2\n    for i in range(3):\n        var c = 3\n    print(|)");

    [Fact]
    public void AC9_the_var_being_created_is_not_suggested()
        => Suggests(ValueStart + EnumNames, "var x = |");

    [Fact]
    public void AC9_a_var_below_the_caret_is_not_suggested()
        => Suggests(ValueStart + EnumNames, "print(|)\nvar y = 1");

    // ---- AC-10: inside an expression (S11) ----

    [Theory]
    [InlineData("if |")]
    [InlineData("while |")]
    [InlineData("var x = |")]
    [InlineData("rate = |")]
    [InlineData("print(|")]
    [InlineData("print(1, |")]
    [InlineData("var x = rate + |")]
    [InlineData("if rate == |")]
    [InlineData("if rate > 1 and |")]
    [InlineData("if not |")]
    [InlineData("elif |")]
    [InlineData("    return |")]
    public void AC10_where_a_value_can_start_the_values_and_names_are_suggested(string line5)
        => Suggests(
            "Keyword: true false null not; Function: print wait_month f; Module: Economy; Variable: rate" + EnumNames,
            "import Economy\nvar rate = 5\nfunction f():\n    return 1\n" + line5);

    /// <summary>S11: after each of the operators, and after or.</summary>
    [Theory]
    [InlineData("var x = rate - |")]
    [InlineData("var x = rate * |")]
    [InlineData("var x = rate / |")]
    [InlineData("var x = rate % |")]
    [InlineData("var x = -|")]
    [InlineData("if rate != |")]
    [InlineData("if rate < |")]
    [InlineData("if rate <= |")]
    [InlineData("if rate >= |")]
    [InlineData("if rate or |")]
    [InlineData("print((|")]
    public void AC10_S11_after_every_operator_the_values_and_names_are_suggested(string line5)
        => Suggests(
            "Keyword: true false null not; Function: print wait_month f; Module: Economy; Variable: rate" + EnumNames,
            "import Economy\nvar rate = 5\nfunction f():\n    return 1\n" + line5);

    // ---- AC-11: after a complete value (S11) ----

    [Theory]
    [InlineData("if x |")]
    [InlineData("print(\"a\" |")]
    [InlineData("print(x) |")]
    [InlineData("if true |")]
    [InlineData("print(1 |")]
    [InlineData("print(false |")]
    [InlineData("print(null |")]
    [InlineData("print('a' |")]
    public void AC11_after_a_complete_value_and_and_or_are_suggested(string line2)
        => Suggests("Keyword: and or", "var x = 1\n" + line2);

    [Theory]
    [InlineData("else |")]
    [InlineData("if x: |")]
    public void AC11_after_else_or_a_colon_nothing(string line2)
        => Suggests("nothing", "var x = 1\n" + line2);

    // S11, changed after GREEN: no and/or where what comes next is `=` (right after `var NAME`, or after an
    // assignment target alone on its line: one name, `Name.member` or `this.member`).

    [Fact]
    public void AC11_S11_right_after_var_and_a_name_nothing()
        => Suggests("nothing", "var x |");

    [Fact]
    public void AC11_S11_after_a_lone_name_nothing()
        => Suggests("nothing", "var x = 1\nx |");

    [Fact]
    public void AC11_S11_after_a_lone_class_member_nothing()
        => Suggests("nothing", "import Bank\nBank.name |", BankFile);

    [Fact]
    public void AC11_S11_after_a_lone_this_member_in_a_method_nothing()
        => SuggestsIn("Bank.ai", "nothing", Assist.Bank + "\n        this.balance |", (Main, ""));

    /// <summary>S11: "After else, : or this without a dot, nothing."</summary>
    [Fact]
    public void AC11_S11_after_this_without_a_dot_nothing()
        => SuggestsIn("Traffic.ai", "nothing", "class Traffic:\n    function go():\n        print(this |");

    // ---- AC-12: for (S8) ----

    [Fact]
    public void AC12_after_for_nothing()
        => Suggests("nothing", "for |");

    [Theory]
    [InlineData("for i |")]
    [InlineData("for i i|")]
    public void AC12_after_for_and_a_name_the_keyword_in(string marked)
        => Suggests("Keyword: in", marked);

    [Theory]
    [InlineData("for i in |")]
    [InlineData("for i in ra|")]
    public void AC12_after_for_name_in_the_function_range(string marked)
        => Suggests("Function: range", marked);

    [Fact]
    public void AC12_inside_range_brackets_values_and_names_but_not_the_loop_variable()
        => Suggests($"{ValueStart}; Variable: n{EnumNames}", "var n = 3\nfor i in range(|");

    [Fact]
    public void AC12_inside_the_loop_its_variable_is_suggested()
        => Suggests("Keyword: var if while for; Function: print wait_month; Variable: i", "for i in range(3):\n    |");

    // ---- AC-13: new names (S7, S9) ----

    [Theory]
    [InlineData("var |")]
    [InlineData("var co|")]
    [InlineData("function |")]
    [InlineData("function f(|")]
    [InlineData("function f(a, |")]
    [InlineData("public |")]
    [InlineData("function f(a, b):\n    return a\nfunction g(|")]
    public void AC13_where_a_new_name_is_typed_nothing(string marked)
        => Suggests("nothing", marked);

    [Theory]
    [InlineData("class |")]
    [InlineData("class Traffic:\n    var |")]
    [InlineData("class Traffic:\n    public var |")]
    [InlineData("class Traffic:\n    public function |")]
    [InlineData("class Traffic:\n    private function go(|")]
    [InlineData("class Traffic:\n    function go(a, |")]
    [InlineData("class Traffic:\n    function go():\n        public |")]
    public void AC13_S7_S9_in_a_class_file_where_a_new_name_is_typed_nothing(string marked)
        => SuggestsIn("Traffic.ai", "nothing", marked);

    // ---- AC-14: strings, comments and numbers (S3) ----

    [Theory]
    [InlineData("print(\"Hou|")]
    [InlineData("print('it\\'s Hou|")]
    [InlineData("# Hou|")]
    [InlineData("print(1) # Hou|")]
    [InlineData("var x = 1|")]
    [InlineData("var x = 1.5|")]
    [InlineData("print('Hou|")]
    [InlineData("print(\"say \\\"Hou|")]
    [InlineData("    # Hou|")]
    public void AC14_in_a_string_or_comment_or_after_a_digit_nothing(string marked)
        => Suggests("nothing", marked);

    [Theory]
    [InlineData("print(\"a#b\", |")]
    [InlineData("print(\"say \\\"hi\\\"\", |")]
    [InlineData("print('it\\'s', |")]
    public void AC14_after_a_closed_string_holding_a_hash_or_an_escaped_quote_the_value_set(string marked)
        => Suggests(ValueStart + EnumNames, marked);

    /// <summary>S3: a string or comment is judged "on its line": an unterminated string above does not reach the caret's line.</summary>
    [Fact]
    public void AC14_S3_an_unterminated_string_on_the_line_above_does_not_count()
        => Suggests("Keyword: var if while for function run_once; Function: print wait_month", "print(\"abc\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    /// <summary>S3 and S4: a quote inside a comment line above does not start a string, and the comment line is ignored.</summary>
    [Fact]
    public void AC14_S3_a_quote_in_a_comment_above_does_not_count()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month", "# it's here\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    // ---- AC-15: places in a class file (S10, S11, S12) ----

    [Fact]
    public void AC15_empty_class_file_suggests_import_and_class()
        => SuggestsIn("Traffic.ai", "Keyword: import class", "|", MainWithHelper);

    [Fact]
    public void AC15_directly_in_the_class_body_var_function_public_private()
        => SuggestsIn("Traffic.ai", "Keyword: var function public private", "import Housing\nclass Traffic:\n    |", MainWithHelper);

    [Theory]
    [InlineData("class Traffic:\n    public |")]
    [InlineData("class Traffic:\n    private |")]
    public void AC15_after_public_or_private_in_the_class_body_var_and_function(string marked)
        => SuggestsIn("Traffic.ai", "Keyword: var function", marked, MainWithHelper);

    [Fact]
    public void AC15_in_a_method_its_names_but_not_the_attributes_and_nothing_of_main_ai()
        => SuggestsIn(
            "Traffic.ai",
            "Keyword: var if while for return this; Function: print wait_month; Module: Housing; Variable: dt x",
            "import Housing\nclass Traffic:\n    var speed = 1\n    function update(dt):\n        var x = dt\n        |",
            MainWithHelper);

    [Fact]
    public void AC15_in_an_attributes_initial_value_values_this_print_and_modules_but_no_variable()
        => SuggestsIn("Traffic.ai", "Keyword: true false null not this; Function: print wait_month; Module: Housing" + EnumNames, "import Housing\nclass Traffic:\n    var speed = |", MainWithHelper);

    /// <summary>Clarified after VERIFY (S4): a function outside any class block in a class file is not a method: the "in a method" row without this.</summary>
    [Fact]
    public void AC15_S4_a_function_with_no_class_line_is_not_a_method_no_this()
        => SuggestsIn("Traffic.ai", "Keyword: var if while for return; Function: print wait_month; Variable: a", "function f(a):\n    |", MainWithHelper);

    [Fact]
    public void AC15_S4_this_dot_in_a_function_with_no_class_line_nothing()
        => SuggestsIn("Traffic.ai", "nothing", "function f(a):\n    this.|", MainWithHelper);

    [Fact]
    public void AC15_at_indentation_0_below_the_class_line_nothing()
        => SuggestsIn("Traffic.ai", "nothing", "class Traffic:\n    var speed = 1\n|", MainWithHelper);

    /// <summary>S10, class file at indentation 0 with no class line above: import (only import lines above) and class (no class line in the file). Nothing else.</summary>
    [Fact]
    public void AC15_S10_below_import_lines_with_no_class_line_import_and_class_only()
        => SuggestsIn("Traffic.ai", "Keyword: import class", "import Housing\n|", MainWithHelper);

    [Fact]
    public void AC15_S10_above_the_class_line_import_but_not_class()
        => SuggestsIn("Traffic.ai", "Keyword: import", "|\nclass Traffic:\n    var speed = 1", MainWithHelper);

    [Fact]
    public void AC15_S10_below_a_line_that_is_not_an_import_class_but_not_import()
        => SuggestsIn("Traffic.ai", "Keyword: class", "import Housing\nvar x = 1\n|", MainWithHelper);

    /// <summary>S4: "in a function" when an enclosing line starts with function "after an optional public or private".</summary>
    [Theory]
    [InlineData("class Traffic:\n    private function go(a):\n        |")]
    [InlineData("class Traffic:\n    public function go(a):\n        |")]
    public void AC15_S4_public_and_private_methods_are_methods_too(string marked)
        => SuggestsIn("Traffic.ai", "Keyword: var if while for return this; Function: print wait_month; Variable: a", marked, MainWithHelper);

    [Fact]
    public void AC15_S10_back_in_the_class_body_after_a_method()
        => SuggestsIn("Traffic.ai", "Keyword: var function public private", "class Traffic:\n    function go():\n        return 1\n    |", MainWithHelper);

    /// <summary>S12: in a method, the player's classes the file imports are names too.</summary>
    [Fact]
    public void AC15_S12_in_a_method_an_imported_class_is_suggested()
        => SuggestsIn(
            "Traffic.ai",
            "Keyword: var if while for return this; Function: print wait_month; Class: Bank",
            "import Bank\nclass Traffic:\n    function go():\n        |",
            (Main, Examples.MainWithHelper), ("Bank.ai", Assist.Bank));

    // ---- AC-16: imports that count (S12) ----

    [Fact]
    public void AC16_an_import_of_a_name_with_no_file_gives_nothing()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month", "import Nope\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC16_a_module_imported_twice_is_suggested_once()
    {
        var result = Suggest("import Housing\nimport Housing\n|");

        Assert.Equal(1, result.Count(suggestion => suggestion is { Name: "Housing", Kind: SuggestionKind.Module }));
    }

    [Fact]
    public void AC16_a_class_imported_twice_is_suggested_once()
    {
        var result = Suggest("import Bank\nimport Bank\n|", BankFile);

        Assert.Equal(1, result.Count(suggestion => suggestion is { Name: "Bank", Kind: SuggestionKind.Class }));
    }

    /// <summary>S12: "A name is suggested at most once per kind": a var created again in a nested block is one Variable.</summary>
    [Fact]
    public void AC16_S12_a_var_created_again_in_a_nested_block_is_suggested_once()
    {
        var result = Suggest("var a = 1\nif true:\n    var a = 2\n    |");

        Assert.Equal(1, result.Count(suggestion => suggestion is { Name: "a", Kind: SuggestionKind.Variable }));
    }

    /// <summary>S12 (clarified after RED): a name that is both a Variable and a Function is suggested once as each.</summary>
    [Fact]
    public void AC16_S12_a_variable_and_a_function_with_the_same_name_are_both_suggested_once_each()
    {
        var result = Suggest("var area = 1\nfunction area(w, h):\n    return w\nprint(|)");

        Same($"{ValueStart} area; Variable: area{EnumNames}", result, "Suggest in main.ai = \"var area = 1 / function area(w, h): / return w / print(|)\"");
        Assert.Equal(1, result.Count(suggestion => suggestion is { Name: "area", Kind: SuggestionKind.Variable }));
        Assert.Equal(1, result.Count(suggestion => suggestion is { Name: "area", Kind: SuggestionKind.Function }));
    }

    private static readonly (string Name, string Text)[] PopulationFile = [("Population.ai", "class Population:\n    var size = 1\n    function grow(n):\n        return n")];

    /// <summary>S12 (clarified after RED): a file named like a built-in module is never a class; on an import line the name is a Module only.</summary>
    [Fact]
    public void AC16_S12_a_file_named_like_a_module_is_not_a_class_on_an_import_line()
        => Suggests($"Module: {Modules}", "import |", PopulationFile);

    [Fact]
    public void AC16_S12_a_file_named_like_a_module_is_not_a_class_as_a_name()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Population", "import Population\n|", PopulationFile); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC16_S12_a_file_named_like_a_module_does_not_change_the_modules_members()
        => Suggests("Attribute: count growth happiness employment_rate needs next_need_at off_work children", "import Population\nPopulation.|", PopulationFile); // spec 016 adds employment_rate; spec 055 (AC-18) needs, next_need_at; changed by spec 059 (D1): off_work; changed by spec 061 (F1): children

    [Fact]
    public void AC16_no_result_of_the_examples_holds_two_suggestions_with_the_same_name_and_kind()
    {
        var problems = new List<string>();
        foreach (var example in Examples.All)
        {
            var twice = SuggestIn(example.FileName, example.Marked, example.Others)
                .GroupBy(suggestion => (suggestion.Name, suggestion.Kind))
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key.Kind} {group.Key.Name} x{group.Count()}")
                .ToArray();
            if (twice.Length > 0)
            {
                problems.Add($"{example}: {string.Join(", ", twice)}");
            }
        }

        Assert.True(problems.Count == 0, "Suggestions given more than once:\n  " + string.Join("\n  ", problems));
    }
}
