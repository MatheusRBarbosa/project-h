namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, "Errors": AC-31 to AC-40. Every program here is in <see cref="FailingPrograms"/>, where each row
/// carries exactly what its criterion states (output, kind, line, and column or message only where given).
/// </summary>
public class ErrorsTests
{
    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-31", MemberType = typeof(FailingPrograms))]
    public void AC31_a_runtime_error_stops_the_program_and_keeps_what_was_printed(string program)
    {
        FailingPrograms.Check(program);
    }

    [Fact]
    public void AC32_a_runtime_error_inside_a_loop_reports_the_line_of_the_statement()
    {
        // Prints "5", "10", then fails with Runtime at line 3.
        FailingPrograms.Check("AC-32");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-33", MemberType = typeof(FailingPrograms))]
    public void AC33_a_lex_or_parse_error_means_nothing_runs(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-34 row", MemberType = typeof(FailingPrograms))]
    public void AC34_operators_reject_the_wrong_kinds_of_value(string program)
    {
        FailingPrograms.Check(program);
    }

    [Fact]
    public void AC34_the_error_line_is_the_line_of_the_operation()
    {
        FailingPrograms.Check("AC-34 line of the operation");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-35", MemberType = typeof(FailingPrograms))]
    public void AC35_lex_errors(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-36", MemberType = typeof(FailingPrograms))]
    public void AC36_parse_errors(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-37", MemberType = typeof(FailingPrograms))]
    public void AC37_reserved_words_say_not_supported_yet(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-38", MemberType = typeof(FailingPrograms))]
    public void AC38_keywords_and_reserved_words_cannot_be_variable_names(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-39", MemberType = typeof(FailingPrograms))]
    public void AC39_unknown_function(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.AllRows), MemberType = typeof(FailingPrograms))]
    public void AC40_error_fields_are_always_filled(string program)
    {
        var outcome = FailingPrograms.Get(program).Run();

        var problems = new List<string>();
        var error = outcome.Result?.Error;
        if (error is null)
        {
            problems.Add("Expected a non-null Error.");
        }
        else
        {
            if (error.Line < 1)
            {
                problems.Add($"Expected Error.Line >= 1, but it is {error.Line}.");
            }

            if (error.Column < 1)
            {
                problems.Add($"Expected Error.Column >= 1, but it is {error.Column}.");
            }

            if (string.IsNullOrEmpty(error.Message))
            {
                problems.Add("Expected Error.Message not to be empty.");
            }
            else if (error.Message.Contains("main.ai", StringComparison.Ordinal))
            {
                problems.Add("Expected Error.Message not to contain \"main.ai\".");
            }
        }

        outcome.Verify(problems);
    }
}
