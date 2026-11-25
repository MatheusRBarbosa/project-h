using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Runtime;

/// <summary>
/// Spec 030: yielded by a paced <see cref="Interpreter"/> just before each piece of work that takes a slot (P4): a
/// statement, a condition check, the set-up of an attribute, or the end of a pass (<see cref="End"/>). The work runs
/// on the next MoveNext, up to the next mark.
/// </summary>
internal sealed class SlotMark
{
    /// <summary>The end of main.ai: a slot in which nothing runs.</summary>
    public static readonly SlotMark End = new(file: null, line: 0);

    private SlotMark(string? file, int line)
    {
        File = file;
        Line = line;
    }

    /// <summary>Null for <see cref="End"/>.</summary>
    public string? File { get; }

    /// <summary>1-based; 0 for <see cref="End"/>.</summary>
    public int Line { get; }

    public static SlotMark At(Token token) => new(token.File, token.Line);
}
