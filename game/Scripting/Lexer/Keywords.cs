namespace ProjectH.Scripting.Lexer;

/// <summary>The words that are not names: the keywords of the language and the words reserved for later.</summary>
internal static class Keywords
{
    private static readonly Dictionary<string, TokenKind> KindByWord = new(StringComparer.Ordinal)
    {
        ["var"] = TokenKind.Var,
        ["if"] = TokenKind.If,
        ["elif"] = TokenKind.Elif,
        ["else"] = TokenKind.Else,
        ["while"] = TokenKind.While,
        ["for"] = TokenKind.For,
        ["in"] = TokenKind.In,
        ["and"] = TokenKind.And,
        ["or"] = TokenKind.Or,
        ["not"] = TokenKind.Not,
        ["true"] = TokenKind.True,
        ["false"] = TokenKind.False,
        ["null"] = TokenKind.Null,
        ["function"] = TokenKind.Function,
        ["class"] = TokenKind.Class,
        ["return"] = TokenKind.Return,
        ["break"] = TokenKind.Break,
        ["continue"] = TokenKind.Continue,
        ["import"] = TokenKind.Import,
        ["public"] = TokenKind.Public,
        ["private"] = TokenKind.Private,
        ["this"] = TokenKind.This,
        ["run_once"] = TokenKind.RunOnce,
    };

    private static readonly HashSet<TokenKind> Kinds = [.. KindByWord.Values];

    /// <summary>Every keyword and reserved word, as the player types it.</summary>
    public static IReadOnlyList<string> Words { get; } = [.. KindByWord.Keys];

    /// <summary>The kind of the word if it is a keyword or a reserved word. Case-sensitive.</summary>
    public static bool TryGetKind(string word, out TokenKind kind) => KindByWord.TryGetValue(word, out kind);

    public static bool Contains(TokenKind kind) => Kinds.Contains(kind);
}
