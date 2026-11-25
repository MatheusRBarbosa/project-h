namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 020, added in the verify pass: sentences of N4 and Decision 7 that no criterion row reaches. An unknown member
/// is the N4 error "at the member" whatever is done with it (assigned, called), and assigning to an enum name is the
/// Parse error in any block, including a class method.
/// </summary>
public class BuiltinEnumsVerifyGapsTests
{
    public static TheoryData<string, int, int, string[]> UnknownMemberUsedOtherwise => new()
    {
        { "TaxType.HOUSE = 1", 1, 9, Enums.TaxTypeMembers },
        { "ServiceType.FIRE()", 1, 13, ["ServiceType.HEALTH"] },
        { "print(1)\nprint(TaxType.Industry)", 2, 15, Enums.TaxTypeMembers },
    };

    [Theory]
    [MemberData(nameof(UnknownMemberUsedOtherwise))]
    public void AC9_N4_an_unknown_member_assigned_or_called_is_still_the_unknown_member_error(string source, int line, int column, string[] message)
    {
        var outcome = Script.Run(source + "\n", label: $"020 verify N4 {source}")
            .ShouldFail(Enums.Runtime, line, column, message);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    public static TheoryData<string, int, int> AssignmentInABlock => new()
    {
        { "function f():\n    ServiceType = 1\n    return 1", 2, 5 },
        { "while false:\n    TaxType = 2", 2, 5 },
        { "for i in range(1):\n    if true:\n        TaxType = i", 3, 9 },
    };

    [Theory]
    [MemberData(nameof(AssignmentInABlock))]
    public void AC10_D7_assigning_to_an_enum_name_in_any_block_is_the_parse_error(string source, int line, int column)
    {
        var outcome = Script.Run(source + "\n", label: $"020 verify D7 {source}")
            .ShouldFail(Enums.Parse, line, column, ["built-in"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC10_D7_assigning_to_an_enum_name_in_a_class_method_is_the_parse_error()
    {
        var outcome = Project.Run(
                Project.File("Bank.ai", Script.Listing("class Bank:", "    function f():", "        TaxType = 1")),
                Project.MainFile(Script.Listing("import Bank", "print(1)")))
            .ShouldFail(Enums.Parse, line: 3, column: 9, ["TaxType", "built-in"], prints: [], file: "Bank.ai");
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }
}
