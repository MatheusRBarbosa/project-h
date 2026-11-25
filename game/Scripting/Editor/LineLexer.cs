using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Editor;

internal enum PieceKind { Word, Number, String, Symbol }

/// <summary>One token of a line as code assistance reads it. A word is a name or a keyword.</summary>
internal readonly record struct Piece(PieceKind Kind, string Text)
{
    public bool Is(string symbolOrWord) => (Kind is PieceKind.Word or PieceKind.Symbol) && Text == symbolOrWord;

    public bool IsKeyword => Kind == PieceKind.Word && Keywords.TryGetKind(Text, out _);

    /// <summary>A word that is not a keyword: a name the player or the language gave.</summary>
    public bool IsName => Kind == PieceKind.Word && !Keywords.TryGetKind(Text, out _);
}

/// <summary>
/// Reads one line of half-written code into tokens, never failing: unknown characters become symbols, an
/// unterminated string or a comment ends the line. Unlike <see cref="ScriptLexer"/>, it reports where the text
/// stops being code (inside a string or a comment) instead of throwing.
/// </summary>
internal static class LineLexer
{
    public static bool IsWordPart(char c) => c == '_' || char.IsLetter(c) || char.IsAsciiDigit(c);

    private static bool IsWordStart(char c) => c == '_' || char.IsLetter(c);

    /// <summary>
    /// The tokens of <paramref name="line"/>[0..<paramref name="end"/>), at most <paramref name="maxPieces"/> of them
    /// (0: no limit). <paramref name="openText"/> is true when that part of the line ends inside a string or a comment.
    /// </summary>
    public static List<Piece> Read(string line, int end, int maxPieces, out bool openText)
    {
        var pieces = new List<Piece>();
        openText = false;
        var at = 0;
        while (at < end && (maxPieces == 0 || pieces.Count < maxPieces))
        {
            var c = line[at];
            if (c is ' ' or '\t')
            {
                at++;
            }
            else if (c == '#')
            {
                openText = true;
                return pieces;
            }
            else if (c is '"' or '\'')
            {
                var start = at++;
                var closed = false;
                while (at < end)
                {
                    var inside = line[at++];
                    if (inside == '\\')
                    {
                        at++;
                    }
                    else if (inside == c)
                    {
                        closed = true;
                        break;
                    }
                }

                if (!closed)
                {
                    openText = true;
                    return pieces;
                }

                pieces.Add(new Piece(PieceKind.String, line[start..at]));
            }
            else if (IsWordStart(c))
            {
                var start = at;
                while (at < end && IsWordPart(line[at]))
                {
                    at++;
                }

                pieces.Add(new Piece(PieceKind.Word, line[start..at]));
            }
            else if (char.IsAsciiDigit(c))
            {
                var start = at;
                while (at < end && char.IsAsciiDigit(line[at]))
                {
                    at++;
                }

                if (at + 1 < end && line[at] == '.' && char.IsAsciiDigit(line[at + 1]))
                {
                    at++;
                    while (at < end && char.IsAsciiDigit(line[at]))
                    {
                        at++;
                    }
                }

                // Letters stuck to a number (1abc) belong to it: it is not a name either way.
                while (at < end && IsWordPart(line[at]))
                {
                    at++;
                }

                pieces.Add(new Piece(PieceKind.Number, line[start..at]));
            }
            else
            {
                var two = at + 1 < end && line[at + 1] == '=' && c is '=' or '!' or '<' or '>';
                pieces.Add(new Piece(PieceKind.Symbol, line.Substring(at, two ? 2 : 1)));
                at += two ? 2 : 1;
            }
        }

        return pieces;
    }
}
