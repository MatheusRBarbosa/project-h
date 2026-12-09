namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, "Keywords": AC-51. Spec 005 (C11, AC-28) replaces the count: AiScript.Keywords now holds 22 words,
/// the 18 of AC-51 plus `import`, `public`, `private` and `this`; spec 070 adds `run_once`, 23 in all. The exact list is
/// checked by <see cref="ErrorsLimitsAndWordsTests.AC28_keywords_are_exactly_the_22_words_and_run_once_of_spec_070_each_once_in_any_order"/>;
/// what remains of AC-51 here is that the 18 words are all still keywords, each once.
/// </summary>
public class KeywordsTests
{
    private static readonly string[] The18Words =
    [
        "var", "if", "elif", "else", "while", "for", "in", "and", "or", "not", "true", "false", "null",
        "function", "class", "return", "break", "continue",
    ];

    [Fact]
    public void AC51_the_18_words_are_all_keywords_each_once()
    {
        var keywords = AiScript.Keywords;

        Assert.NotNull(keywords);
        foreach (var word in The18Words)
        {
            Assert.Equal(1, keywords.Count(keyword => keyword == word));
        }
    }

    [Theory]
    [InlineData("print")]
    [InlineData("range")]
    public void AC51_builtin_functions_are_not_keywords(string builtin)
    {
        Assert.DoesNotContain(builtin, AiScript.Keywords);
    }
}
