using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 031 B11 and AC-16: the sample main.ai. It replaces spec 015 A6 and AC-23 ("Changes to earlier specs", spec 015:
/// "A6 is replaced by B11"): spec 015's AC23_SampleMainSource_is_exactly_the_three_lines_of_A6_... is replaced by AC-16
/// below, and AC23_A5_the_sample_applies_and_its_first_month_prints_Hello_world (a CityRoutine run, retired with
/// CityRoutine by B12) by spec 031 AC-17, whose Scripting part is the runner test below. Spec 010 AC-14
/// (SavingCode/SavedProjectTests.cs) checks the same text.
/// </summary>
public class SampleProgramTests
{
    /// <summary>B11: exactly these four lines, with no final line break.</summary>
    private const string B11Sample =
        "# Run plays main.ai once. Apply saves it and plays it over and over.\n"
        + "var name = 'world'\n"
        + "print(\"Hello, \" + name + \"!\")\n"
        + "wait_month()";

    [Fact]
    public void AC16_SampleMainSource_is_exactly_the_four_lines_of_B11_with_no_final_line_break()
    {
        Assert.Equal(B11Sample, ProjectFiles.SampleMainSource);
        Assert.Equal(4, ProjectFiles.SampleMainSource.Split('\n').Length);
        Assert.False(ProjectFiles.SampleMainSource.EndsWith('\n'));
        Assert.DoesNotContain('\r', ProjectFiles.SampleMainSource);
    }

    /// <summary>
    /// AC-17 (B11 "Applied at a first launch, it greets once a month"), the part the runner decides: applied, the sample
    /// prints Hello, world! once in its first second, nothing more until the month begins, and once more after it.
    /// </summary>
    [Fact]
    public void AC17_applied_through_the_runner_the_sample_greets_once_a_month()
    {
        var runner = new ProgramRunner();
        var applied = runner.Apply(new Dictionary<string, string>(StringComparer.Ordinal) { ["main.ai"] = ProjectFiles.SampleMainSource });
        Assert.True(applied.Success, $"Apply of the sample: {applied.Error}");
        var city = new CityState();

        Assert.Equal(["Hello, world!"], Advance(runner, 1, city));
        Assert.True(runner.IsWaiting, "After its first second, the applied sample should wait at wait_month().");
        Assert.Empty(Advance(runner, 8, city));

        runner.MonthBegan();
        Assert.Equal(["Hello, world!"], Advance(runner, 1, city));
        Assert.True(runner.IsWaiting, "A second after the month began, the applied sample should wait at wait_month() again.");
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    private static IReadOnlyList<string> Advance(ProgramRunner runner, double clockSeconds, CityState city)
    {
        var output = new RunRecording();
        runner.Advance(clockSeconds, output, city);
        return output.Entries;
    }
}
