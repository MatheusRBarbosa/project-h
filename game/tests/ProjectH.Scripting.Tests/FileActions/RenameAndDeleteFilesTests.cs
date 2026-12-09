namespace ProjectH.Scripting.Tests.FileActions;

/// <summary>
/// Spec 069 (rename and delete files), the Scripting side: AC-4, AC-12, AC-14 to AC-17 and AC-27 to AC-29, on the public
/// contract <see cref="ProjectFiles.ImportersOf"/>, <see cref="ProjectFiles.NameRenamedFile"/> and
/// <see cref="ProjectFiles.RenameFile"/>. The Godot side is in Game/RenameAndDeleteFilesGameTests.cs.
///
/// Tests named AC&lt;n&gt;_N5_… or AC&lt;n&gt;_D2_… check a sentence of rule N5 or D2 that the criterion does not spell out,
/// under the criterion that covers that rule.
/// </summary>
public class RenameAndDeleteFilesTests
{
    // --- Project P of the acceptance criteria (each text ends with a line break) ---

    private const string MainP = "import Bank\nprint(Bank.withdraw(10))  # Bank here\nprint(\"Bank\")\n";
    private const string BankP = "class Bank:\n    var name = \"Bank\"\n    function withdraw(amount):\n        return amount\n";
    private const string TaxP = "import Bank\nclass Tax:\n    function f():\n        return Bank.withdraw(1)\n";
    private const string OtherP = "class Other:\n    var Bank = 1\n";

    // --- AC-14's expected texts ---

    private const string MainAfter = "import PiggyBank\nprint(PiggyBank.withdraw(10))  # Bank here\nprint(\"Bank\")\n";
    private const string PiggyBankAfter = "class PiggyBank:\n    var name = \"Bank\"\n    function withdraw(amount):\n        return amount\n";
    private const string TaxAfter = "import PiggyBank\nclass Tax:\n    function f():\n        return PiggyBank.withdraw(1)\n";

    /// <summary>A fresh copy of P each time, so no test sees another's changes.</summary>
    private static Dictionary<string, string> P() => new(StringComparer.Ordinal)
    {
        ["main.ai"] = MainP,
        ["Bank.ai"] = BankP,
        ["Tax.ai"] = TaxP,
        ["Other.ai"] = OtherP,
    };

    private static Dictionary<string, string> Files(params (string Name, string Text)[] files)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            dictionary.Add(name, text);
        }

        return dictionary;
    }

    // =========================================================================================================
    // AC-4: ImportersOf
    // =========================================================================================================

    [Fact]
    public void AC4_ImportersOf_P_Bank_is_main_ai_then_Tax_ai()
    {
        Assert.Equal(["main.ai", "Tax.ai"], ProjectFiles.ImportersOf(P(), "Bank"));
    }

    [Fact]
    public void AC4_a_commented_import_line_is_not_an_import()
    {
        var files = P();
        files.Add("Zoo.ai", "# import Bank\nclass Zoo:\n    var a = 1\n");

        Assert.Equal(["main.ai", "Tax.ai"], ProjectFiles.ImportersOf(files, "Bank"));
    }

    [Fact]
    public void AC4_ImportersOf_P_Tax_is_empty()
    {
        Assert.Empty(ProjectFiles.ImportersOf(P(), "Tax"));
    }

    /// <summary>
    /// D2: "those files in Files-list order": main.ai first, then the others sorted by name ignoring case, runs of digits
    /// by value (spec 008 F1, AC-35), whatever order the dictionary holds them in.
    /// </summary>
    [Fact]
    public void AC4_D2_importers_come_in_Files_list_order_whatever_the_dictionary_order()
    {
        var files = Files(
            ("Zebra.ai", "import Bank\nclass Zebra:\n    var a = 1\n"),
            ("File10.ai", "import Bank\nclass File10:\n    var a = 1\n"),
            ("Bank.ai", BankP),
            ("apple.ai", "import Bank\nclass apple:\n    var a = 1\n"),
            ("File2.ai", "import Bank\nclass File2:\n    var a = 1\n"),
            ("main.ai", "import Bank\n"));

        Assert.Equal(["main.ai", "apple.ai", "File2.ai", "File10.ai", "Zebra.ai"], ProjectFiles.ImportersOf(files, "Bank"));
    }

    /// <summary>
    /// N5: an import line is "a line whose first two whole words, outside a comment, are import and Old. Spaces and tabs
    /// before them are allowed ..., and so is anything after them." A whole word is a longest run of letters, digits and _,
    /// and case counts.
    /// </summary>
    [Theory]
    [InlineData("import Bank\n", true)]
    [InlineData("    import Bank\n", true)]
    [InlineData("\timport Bank\n", true)]
    [InlineData("import  \tBank\n", true)]
    [InlineData("import Bank  # bank\n", true)]
    [InlineData("print(1)\nimport Bank", true)]
    [InlineData("import Bankrupt\n", false)]
    [InlineData("import bank\n", false)]
    [InlineData("Import Bank\n", false)]
    [InlineData("importBank\n", false)]
    [InlineData("print(1)  # import Bank\n", false)]
    [InlineData("# import Bank\n", false)]
    [InlineData("var Bank = 1\n", false)]
    [InlineData("import Other\nprint(Bank.name)\n", false)]
    public void AC4_N5_which_lines_are_import_lines(string text, bool imports)
    {
        var files = Files(("main.ai", "print(0)\n"), ("Bank.ai", BankP), ("Zoo.ai", text));

        var importers = ProjectFiles.ImportersOf(files, "Bank");

        Assert.True(importers.Contains("Zoo.ai") == imports,
            $"Zoo.ai = {Show(text)}: expected it {(imports ? "" : "not ")}to count as importing Bank; ImportersOf gave [{string.Join(", ", importers)}].");
    }

    // =========================================================================================================
    // AC-12: NameRenamedFile
    // =========================================================================================================

    private static readonly string[] Existing = ["main.ai", "Bank.ai", "Tax.ai"];

    [Fact]
    public void AC12_piggy_bank_is_valid_PiggyBank()
    {
        var name = ProjectFiles.NameRenamedFile("piggy bank", "Bank.ai", Existing);

        Assert.Equal(new NewFileName(true, "PiggyBank", "PiggyBank.ai", null), name);
    }

    [Fact]
    public void AC12_tax_is_refused_with_a_problem_because_Tax_ai_exists()
    {
        var name = ProjectFiles.NameRenamedFile("tax", "Bank.ai", Existing);

        Assert.False(name.IsValid, "\"tax\" is valid; Tax.ai is another file of the project.");
        Assert.False(string.IsNullOrEmpty(name.Problem), "\"tax\": expected a Problem.");
    }

    [Theory]
    [InlineData("bank")]
    [InlineData("Bank")]
    [InlineData("bank.ai")]
    public void AC12_the_current_name_is_not_valid_with_no_problem(string typed)
    {
        var name = ProjectFiles.NameRenamedFile(typed, "Bank.ai", Existing);

        Assert.Equal(new NewFileName(false, "Bank", "Bank.ai", null), name);
    }

    [Fact]
    public void AC12_BAnk_differs_only_in_case_and_is_valid()
    {
        var name = ProjectFiles.NameRenamedFile("BAnk", "Bank.ai", Existing);

        Assert.Equal(new NewFileName(true, "BAnk", "BAnk.ai", null), name);
    }

    [Theory]
    [InlineData("main")]
    [InlineData("Population")]
    [InlineData("2 roads")]
    public void AC12_a_refused_name_is_not_valid_with_a_problem(string typed)
    {
        var name = ProjectFiles.NameRenamedFile(typed, "Bank.ai", Existing);

        Assert.False(name.IsValid, $"\"{typed}\" is valid.");
        Assert.False(string.IsNullOrEmpty(name.Problem), $"\"{typed}\": expected a Problem.");
        Assert.Null(name.FileName);
    }

    [Fact]
    public void AC12_a_blank_name_is_not_valid_with_no_file_name()
    {
        var name = ProjectFiles.NameRenamedFile("  ", "Bank.ai", Existing);

        Assert.False(name.IsValid);
        Assert.Null(name.FileName);
    }

    /// <summary>N2: "rule 7 does not count the file being renamed", even when the list holds it in another case.</summary>
    [Fact]
    public void AC12_N2_only_the_file_being_renamed_is_not_counted_as_taken()
    {
        var name = ProjectFiles.NameRenamedFile("piggy bank", "Bank.ai", ["main.ai", "Bank.ai", "PiggyBank.ai"]);

        Assert.False(name.IsValid, "\"piggy bank\" is valid although PiggyBank.ai is another file of the project.");
        Assert.Contains("PiggyBank.ai", name.Problem ?? "");
    }

    // =========================================================================================================
    // AC-14 to AC-17: RenameFile
    // =========================================================================================================

    [Fact]
    public void AC14_renaming_Bank_to_PiggyBank_with_references_gives_exactly_the_four_texts()
    {
        var result = ProjectFiles.RenameFile(P(), "Bank.ai", "PiggyBank", true);

        ShouldHoldExactly(result,
            ("main.ai", MainAfter),
            ("PiggyBank.ai", PiggyBankAfter),
            ("Tax.ai", TaxAfter),
            ("Other.ai", OtherP));
    }

    [Fact]
    public void AC15_the_renamed_project_runs_and_prints_10_then_Bank()
    {
        var result = ProjectFiles.RenameFile(P(), "Bank.ai", "PiggyBank", true);

        Project.Run(result.Select(pair => (pair.Key, pair.Value)).ToArray()).ShouldSucceedPrinting("10", "Bank");
    }

    [Fact]
    public void AC16_only_whole_words_with_the_same_case_not_after_a_dot_change()
    {
        var files = Files(
            ("main.ai", "import Bank\nimport Other\nvar Banker = 1\nvar bank = 2\nprint(Other.Bank, Bank.name, Banker, bank)\n"),
            ("Bank.ai", BankP),
            ("Other.ai", OtherP));

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "Vault", true);

        ShouldHold(result, "main.ai", "import Vault\nimport Other\nvar Banker = 1\nvar bank = 2\nprint(Other.Bank, Vault.name, Banker, bank)\n");
    }

    [Fact]
    public void AC17_with_the_checkbox_cleared_only_the_file_name_changes()
    {
        var result = ProjectFiles.RenameFile(P(), "Bank.ai", "PiggyBank", false);

        ShouldHoldExactly(result,
            ("main.ai", MainP),
            ("PiggyBank.ai", BankP),
            ("Tax.ai", TaxP),
            ("Other.ai", OtherP));
    }

    [Fact]
    public void AC17_the_project_renamed_without_references_fails_with_a_Parse_error_in_main_ai_at_line_1()
    {
        var result = ProjectFiles.RenameFile(P(), "Bank.ai", "PiggyBank", false);

        Project.Run(result.Select(pair => (pair.Key, pair.Value)).ToArray()).ShouldFail(ScriptErrorKind.Parse, 1, file: "main.ai");
    }

    /// <summary>
    /// N5's word rule, in a file that imports Bank: a whole word is a longest run of ASCII letters, digits and _, so
    /// Bank_x, x_Bank, Bank2 and 2Bank are other words; a word right after a dot stays; a # inside a string starts no comment.
    /// </summary>
    [Fact]
    public void AC16_N5_words_with_underscores_or_digits_attached_are_other_words()
    {
        var files = Files(
            ("main.ai", "import Bank\nvar Bank_x = 1\nvar x_Bank = 2\nvar Bank2 = 3\nprint(Bank_x, x_Bank, Bank2, Bank.name)\n"),
            ("Bank.ai", BankP));

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "Vault", true);

        ShouldHold(result, "main.ai", "import Vault\nvar Bank_x = 1\nvar x_Bank = 2\nvar Bank2 = 3\nprint(Bank_x, x_Bank, Bank2, Vault.name)\n");
    }

    [Fact]
    public void AC16_N5_a_hash_inside_a_string_starts_no_comment_and_single_quoted_strings_stay()
    {
        var files = Files(
            ("main.ai", "import Bank\nprint(\"#\", Bank.name)\nprint('Bank', Bank.name)  # Bank\nprint(Other.Bank)\n"),
            ("Bank.ai", BankP));

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "Vault", true);

        ShouldHold(result, "main.ai", "import Vault\nprint(\"#\", Vault.name)\nprint('Bank', Vault.name)  # Bank\nprint(Other.Bank)\n");
    }

    /// <summary>N5: "Other files are never touched, even if they use the word Old (there it is another name)."</summary>
    [Fact]
    public void AC14_N5_a_file_that_does_not_import_the_class_is_never_touched()
    {
        var files = P();
        files.Add("Zoo.ai", "# import Bank\nclass Zoo:\n    var a = Bank\n");

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "PiggyBank", true);

        ShouldHold(result, "Zoo.ai", "# import Bank\nclass Zoo:\n    var a = Bank\n");
        ShouldHold(result, "Other.ai", OtherP);
    }

    /// <summary>N2, S3: a rename that only changes upper and lower case is a rename like any other.</summary>
    [Fact]
    public void AC14_N2_a_case_only_rename_renames_the_file_and_its_class()
    {
        var files = Files(
            ("main.ai", "import Trafficlights\nprint(Trafficlights.a)\n"),
            ("Trafficlights.ai", "class Trafficlights:\n    var a = 1\n"));

        var result = ProjectFiles.RenameFile(files, "Trafficlights.ai", "TrafficLights", true);

        ShouldHoldExactly(result,
            ("main.ai", "import TrafficLights\nprint(TrafficLights.a)\n"),
            ("TrafficLights.ai", "class TrafficLights:\n    var a = 1\n"));
    }

    /// <summary>N5: the starting comment of a new file (spec 008 F8) is a comment, so it never changes.</summary>
    [Fact]
    public void AC14_N5_the_starting_comment_of_a_new_file_stays()
    {
        var files = Files(("main.ai", "import Bus\nprint(Bus.add(2))\n"), ("Bus.ai", ProjectFiles.NewClassSource("Bus")));

        var result = ProjectFiles.RenameFile(files, "Bus.ai", "Tram", true);

        var expected = ProjectFiles.NewClassSource("Bus").Replace("class Bus:", "class Tram:", StringComparison.Ordinal);
        ShouldHold(result, "Tram.ai", expected);
        ShouldHold(result, "main.ai", "import Tram\nprint(Tram.add(2))\n");
    }

    // =========================================================================================================
    // AC-27 to AC-29: added after RED
    // =========================================================================================================

    [Fact]
    public void AC27_RenameFile_and_ImportersOf_leave_the_dictionary_they_are_given_unchanged()
    {
        var files = P();

        ProjectFiles.RenameFile(files, "Bank.ai", "PiggyBank", true);
        ProjectFiles.ImportersOf(files, "Bank");

        ShouldHoldExactly(files,
            ("main.ai", MainP),
            ("Bank.ai", BankP),
            ("Tax.ai", TaxP),
            ("Other.ai", OtherP));
    }

    [Fact]
    public void AC28_RenameFile_throws_ArgumentNullException_for_a_null_argument()
    {
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.RenameFile(null!, "Bank.ai", "PiggyBank", true));
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.RenameFile(P(), null!, "PiggyBank", true));
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.RenameFile(P(), "Bank.ai", null!, true));
    }

    [Theory]
    [InlineData("Zoo.ai")]
    [InlineData("main.ai")]
    public void AC28_RenameFile_throws_ArgumentException_for_a_file_that_cannot_be_renamed(string oldFileName)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() => ProjectFiles.RenameFile(P(), oldFileName, "PiggyBank", true));
        Assert.IsNotType<ArgumentNullException>(error);
    }

    [Theory]
    [InlineData("Tax")]
    [InlineData("tax")]
    [InlineData("Bank")]
    [InlineData("piggy bank")]
    [InlineData("")]
    [InlineData("Population")]
    public void AC28_RenameFile_throws_ArgumentException_for_a_name_that_is_not_a_valid_new_class_name(string newClassName)
    {
        foreach (var updateReferences in new[] { true, false })
        {
            var error = Assert.ThrowsAny<ArgumentException>(() => ProjectFiles.RenameFile(P(), "Bank.ai", newClassName, updateReferences));
            Assert.IsNotType<ArgumentNullException>(error);
        }
    }

    // Added at VERIFY: the Contract refuses main.ai "any case", which the P-based cases above cannot reach.
    [Theory]
    [InlineData("Main.ai")]
    [InlineData("MAIN.AI")]
    public void AC28_RenameFile_refuses_main_ai_in_any_case(string entryName)
    {
        var files = Files((entryName, MainP), ("Bank.ai", BankP));

        var error = Assert.ThrowsAny<ArgumentException>(() => ProjectFiles.RenameFile(files, entryName, "Vault", true));
        Assert.IsNotType<ArgumentNullException>(error);
    }

    [Fact]
    public void AC28_RenameFile_accepts_BAnk()
    {
        var result = ProjectFiles.RenameFile(P(), "Bank.ai", "BAnk", false);

        ShouldHoldExactly(result,
            ("main.ai", MainP),
            ("BAnk.ai", BankP),
            ("Tax.ai", TaxP),
            ("Other.ai", OtherP));
    }

    [Fact]
    public void AC28_ImportersOf_throws_ArgumentNullException_for_a_null_argument()
    {
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.ImportersOf(null!, "Bank"));
        Assert.Throws<ArgumentNullException>(() => ProjectFiles.ImportersOf(P(), null!));
    }

    [Fact]
    public void AC28_ImportersOf_a_class_nobody_imports_is_empty()
    {
        Assert.Empty(ProjectFiles.ImportersOf(P(), "Nobody"));
    }

    private const string Ac29Main = "  import Bank\nprint(\"it's \\\" Bank\", Bank.name)\nprint('Bank\nprint(Bank.name)\n";

    [Fact]
    public void AC29_an_indented_import_line_counts()
    {
        var files = Files(("main.ai", Ac29Main), ("Bank.ai", BankP));

        Assert.Equal(["main.ai"], ProjectFiles.ImportersOf(files, "Bank"));
    }

    [Fact]
    public void AC29_escaped_quotes_and_an_unclosed_quote_protect_only_their_string()
    {
        var files = Files(("main.ai", Ac29Main), ("Bank.ai", BankP));

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "Vault", true);

        ShouldHold(result, "main.ai", "  import Vault\nprint(\"it's \\\" Bank\", Vault.name)\nprint('Bank\nprint(Vault.name)\n");
    }

    /// <summary>N5: "a backslash always escapes the character after it", in single-quoted strings too.</summary>
    [Fact]
    public void AC29_N5_a_backslash_escapes_the_quote_in_a_single_quoted_string()
    {
        var files = Files(("main.ai", "import Bank\nprint('\\' Bank', Bank.name)\n"), ("Bank.ai", BankP));

        var result = ProjectFiles.RenameFile(files, "Bank.ai", "Vault", true);

        ShouldHold(result, "main.ai", "import Vault\nprint('\\' Bank', Vault.name)\n");
    }

    // --- Helpers ---

    private static void ShouldHold(IReadOnlyDictionary<string, string> files, string name, string expected)
    {
        Assert.True(files.TryGetValue(name, out var actual), $"Expected a file {name}; the files are [{string.Join(", ", files.Keys)}].");
        Assert.True(actual == expected, $"{name}:\n  expected {Show(expected)}\n  got      {Show(actual!)}");
    }

    private static void ShouldHoldExactly(IReadOnlyDictionary<string, string> files, params (string Name, string Text)[] expected)
    {
        Assert.True(
            files.Keys.Order(StringComparer.Ordinal).SequenceEqual(expected.Select(file => file.Name).Order(StringComparer.Ordinal)),
            $"Expected exactly the files [{string.Join(", ", expected.Select(file => file.Name))}], got [{string.Join(", ", files.Keys)}].");
        foreach (var (name, text) in expected)
        {
            ShouldHold(files, name, text);
        }
    }

    private static string Show(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\"", "\\\"") + "\"";
}
