using System.Text;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// How the Scripting criteria of spec 009 (AC-1 to AC-23) are checked, in the spec's notation:
/// - in a file text, <c>|</c> marks the caret: it is removed from the text, and its 1-based line and column are
///   the position passed (a tab is one column, S1);
/// - results compare as sets of (name, kind): the order is not checked, and Suggest is not narrowed by the word
///   being typed (S2);
/// - the project is main.ai alone unless files are given.
/// An expected set is written as <c>"Keyword: var if; Function: print; Variable: total"</c>; "nothing" is an empty result.
/// </summary>
internal static class Assist
{
    public const string Main = "main.ai";

    /// <summary>Bank.ai of the spec (the class of docs/ai-language.md), 8 lines.</summary>
    public const string Bank =
        "class Bank:\n" +
        "    private var balance = 100\n" +
        "    var name = \"city bank\"\n" +
        "    private function fee():\n" +
        "        return 5\n" +
        "    function withdraw(amount):\n" +
        "        this.balance = this.balance - amount - this.fee()\n" +
        "        return this.balance";

    /// <summary>A small class file for the examples that need a second class (AC-5, AC-15).</summary>
    public const string Traffic =
        "class Traffic:\n" +
        "    var speed = 1\n" +
        "    function update(dt):\n" +
        "        return dt";

    /// <summary>The module names, in the order of spec 006 M1; spec 033 A1 adds Administration seventh, spec 035 A1 Utilities eighth, spec 037 B1 Telecom ninth, spec 039 A1 Offices tenth, spec 040 A1 Security eleventh, spec 041 A1 Emergency twelfth, spec 043 B1 Education thirteenth.</summary>
    public static readonly string[] ModuleNames = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"]; // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth

    /// <summary>The marked text without its caret, and the caret's 1-based line and column.</summary>
    public static (string Text, int Line, int Column) Caret(string marked)
    {
        var at = marked.IndexOf('|');
        if (at < 0 || marked.IndexOf('|', at + 1) >= 0)
        {
            throw new ArgumentException($"A test text needs exactly one '|' for the caret: {Show(marked)}", nameof(marked));
        }

        var before = marked[..at];
        var line = before.Count(character => character == '\n') + 1;
        var column = at - (before.LastIndexOf('\n') + 1) + 1;
        return (marked.Remove(at, 1), line, column);
    }

    /// <summary>A project: main.ai empty unless given, plus the other files.</summary>
    public static Dictionary<string, string> Files(params (string Name, string Text)[] files)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            dictionary[name] = text;
        }

        return dictionary;
    }

    /// <summary>Suggest in main.ai (the project is main.ai alone, plus the files given).</summary>
    public static IReadOnlyList<Suggestion> Suggest(string marked, params (string Name, string Text)[] others)
        => SuggestIn(Main, marked, others);

    /// <summary>Suggest in <paramref name="fileName"/>, whose text is <paramref name="marked"/>, with the other files given.</summary>
    public static IReadOnlyList<Suggestion> SuggestIn(string fileName, string marked, params (string Name, string Text)[] others)
    {
        var (text, line, column) = Caret(marked);
        var files = Files(others);
        files[fileName] = text;
        var result = CodeAssist.Suggest(files, fileName, line, column);
        Assert.True(result is not null, $"CodeAssist.Suggest returned null for {fileName} = {Show(marked)}.");
        return result;
    }

    /// <summary>The expected set, in the notation of this class, as the same text <see cref="Show(IEnumerable{Suggestion})"/> gives.</summary>
    public static string Set(string expected)
    {
        var items = new List<(string Name, SuggestionKind Kind)>();
        foreach (var group in expected.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = group.IndexOf(':');
            var kind = Enum.Parse<SuggestionKind>(group[..colon].Trim());
            foreach (var name in group[(colon + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                items.Add((name, kind));
            }
        }

        return Show(items);
    }

    /// <summary>A result as a set, grouped by kind in the order of the enum, names sorted: "Keyword {for, if}; Function {print}".</summary>
    public static string Show(IEnumerable<Suggestion> suggestions) => Show(suggestions.Select(suggestion => (suggestion.Name, suggestion.Kind)));

    private static string Show(IEnumerable<(string Name, SuggestionKind Kind)> items)
    {
        var distinct = items.Distinct().ToArray();
        if (distinct.Length == 0)
        {
            return "nothing";
        }

        return string.Join("; ", distinct
            .GroupBy(item => item.Kind)
            .OrderBy(group => group.Key)
            .Select(group => $"{group.Key} {{{string.Join(", ", group.Select(item => item.Name).Order(StringComparer.Ordinal))}}}"));
    }

    /// <summary>The result, as a set, is exactly <paramref name="expected"/> (notation of <see cref="Set"/>; "nothing" for none).</summary>
    public static void Same(string expected, IReadOnlyList<Suggestion> actual, string where)
    {
        var wanted = expected == "nothing" ? "nothing" : Set(expected);
        var got = Show(actual);
        Assert.True(wanted == got, $"{where}\n  expected: {wanted}\n  got:      {got}");
    }

    /// <summary>Suggest in main.ai gives exactly <paramref name="expected"/>.</summary>
    public static void Suggests(string expected, string marked, params (string Name, string Text)[] others)
        => Same(expected, Suggest(marked, others), $"Suggest in main.ai = {Show(marked)}{Others(others)}");

    /// <summary>Suggest in <paramref name="fileName"/> gives exactly <paramref name="expected"/>.</summary>
    public static void SuggestsIn(string fileName, string expected, string marked, params (string Name, string Text)[] others)
        => Same(expected, SuggestIn(fileName, marked, others), $"Suggest in {fileName} = {Show(marked)}{Others(others)}");

    /// <summary>The members of a built-in module as AC-1 expects them: its variables as Attribute, its methods as Method, from CityModules.All.</summary>
    public static string MembersOf(string module)
    {
        var info = CityModules.All.Single(candidate => candidate.Name == module);
        var parts = new List<string>();
        if (info.Variables.Count > 0)
        {
            parts.Add("Attribute: " + string.Join(' ', info.Variables));
        }

        if (info.Methods.Count > 0)
        {
            parts.Add("Method: " + string.Join(' ', info.Methods.Select(method => method.Name)));
        }

        return string.Join("; ", parts);
    }

    /// <summary>A file text as a test message shows it: in quotes, with line ends and tabs visible, long texts cut.</summary>
    public static string Show(string text)
    {
        var shown = new StringBuilder();
        foreach (var character in text.Length > 160 ? text[..160] : text)
        {
            shown.Append(character switch
            {
                '\n' => " / ",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => character.ToString(),
            });
        }

        return $"\"{shown}{(text.Length > 160 ? $"…\" ({text.Length} characters)" : "\"")}";
    }

    private static string Others((string Name, string Text)[] others)
        => others.Length == 0 ? "" : ", with " + string.Join(", ", others.Select(file => $"{file.Name} = {Show(file.Text)}"));

    /// <summary>
    /// Runs <paramref name="work"/> on a thread of its own and fails the test if it has not ended within the deadline,
    /// so a Suggest or Describe that never returns fails instead of hanging the suite.
    /// </summary>
    public static void WithinDeadline(TimeSpan deadline, string what, Action work)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                work();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        {
            IsBackground = true,
        };

        thread.Start();
        if (!thread.Join(deadline))
        {
            Assert.Fail($"{what} did not end within {deadline.TotalSeconds:0} seconds.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
