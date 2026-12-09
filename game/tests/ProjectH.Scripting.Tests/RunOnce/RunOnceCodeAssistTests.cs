using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.RunOnce;

/// <summary>
/// Spec 070, "Editor": AC-25 and AC-26, on <see cref="CodeAssist.Suggest"/>, in spec 009's notation (<see cref="Assist"/>):
/// <c>|</c> is the caret, and Suggest is not narrowed by the word being typed, so "offers run_once" is "the result holds
/// (run_once, Keyword)". The exact line-start sets of earlier specs, restated with run_once by this spec, are in the files
/// of those specs (each marked "restated by spec 070").
/// </summary>
public class RunOnceCodeAssistTests
{
    private const string Traffic = "Traffic.ai";

    /// <summary>A main.ai that imports Traffic, so the class file is part of the project.</summary>
    private static readonly (string Name, string Text) MainWithTraffic = (Main, "import Traffic\nprint(1)");

    private static bool OffersRunOnce(IReadOnlyList<Suggestion> suggestions)
        => suggestions.Any(suggestion => suggestion.Name == "run_once" && suggestion.Kind == SuggestionKind.Keyword);

    private static void Offers(string marked, params (string Name, string Text)[] others)
        => Assert.True(OffersRunOnce(Suggest(marked, others)),
            $"Suggest in main.ai = {Show(marked)} does not offer run_once as a Keyword: it gives {Show(Suggest(marked, others))}.");

    private static void DoesNotOffer(string marked, params (string Name, string Text)[] others)
        => Assert.False(Suggest(marked, others).Any(suggestion => suggestion.Name == "run_once"),
            $"Suggest in main.ai = {Show(marked)} offers run_once: it gives {Show(Suggest(marked, others))}.");

    private static void DoesNotOfferIn(string fileName, string marked, params (string Name, string Text)[] others)
        => Assert.False(SuggestIn(fileName, marked, others).Any(suggestion => suggestion.Name == "run_once"),
            $"Suggest in {fileName} = {Show(marked)} offers run_once: it gives {Show(SuggestIn(fileName, marked, others))}.");

    // ------------------------------------------------------------------ AC-25 Where it is offered

    [Fact]
    public void AC25_after_typing_run_at_the_start_of_a_top_level_line_of_main_ai_run_once_is_offered_as_a_keyword()
        => Offers("run|");

    [Fact]
    public void AC25_run_once_is_offered_on_a_new_top_level_line_after_other_lines()
        => Offers("import Housing\nprint(1)\nrun|");

    [Fact]
    public void AC25_run_once_is_offered_on_a_top_level_line_after_a_block()
        => Offers("if true:\n    print(1)\nrun|");

    [Fact]
    public void AC25_run_once_has_no_parameters_and_no_description()
    {
        var entry = Suggest("run|").FirstOrDefault(suggestion => suggestion.Name == "run_once");

        Assert.True(entry is not null, $"Suggest in main.ai = \"run|\" does not offer run_once: it gives {Show(Suggest("run|"))}.");
        Assert.Equal(SuggestionKind.Keyword, entry!.Kind);
        Assert.Empty(entry.Parameters);
        Assert.Null(entry.Description);
    }

    [Fact]
    public void AC25_run_once_is_not_offered_at_the_start_of_a_line_of_a_class_file()
        => DoesNotOfferIn(Traffic, "run|\nclass Traffic:\n    var speed = 1", MainWithTraffic);

    [Fact]
    public void AC25_run_once_is_not_offered_in_a_class_body()
        => DoesNotOfferIn(Traffic, "class Traffic:\n    var speed = 1\n    run|", MainWithTraffic);

    [Fact]
    public void AC25_run_once_is_not_offered_in_a_method_of_a_class()
        => DoesNotOfferIn(Traffic, "class Traffic:\n    var speed = 1\n    function go():\n        run|", MainWithTraffic);

    [Fact]
    public void AC25_run_once_is_not_offered_inside_a_function_of_main_ai()
        => DoesNotOffer("function f():\n    run|");

    [Theory]
    [InlineData("if true:\n    run|")]
    [InlineData("while true:\n    run|")]
    [InlineData("for i in range(3):\n    run|")]
    [InlineData("run_once:\n    run|")]
    public void AC25_run_once_is_not_offered_inside_a_block_of_main_ai(string marked)
        => DoesNotOffer(marked);

    // ------------------------------------------------------------------ AC-26 Only one block

    [Fact]
    public void AC26_it_is_not_offered_when_another_line_of_main_ai_opens_a_run_once_block()
        => DoesNotOffer("run_once:\n    print(\"s\")\nr|");

    [Fact]
    public void AC26_the_caret_line_does_not_count_so_retyping_the_only_header_still_offers_it()
        => Offers("run|\n    print(\"s\")");

    [Fact]
    public void AC26_a_block_header_below_the_caret_counts_too()
        => DoesNotOffer("print(1)\nr|\nrun_once:\n    print(\"s\")");
}
