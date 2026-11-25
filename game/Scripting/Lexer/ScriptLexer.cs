using System.Globalization;
using System.Text;

namespace ProjectH.Scripting.Lexer;

/// <summary>
/// Source text -> tokens. The whole text is tokenised before anything is parsed, so a text the language
/// cannot read is reported as a Lex error wherever it is.
///
/// The text is read line by line. Blank and comment-only lines produce nothing. Every other line produces
/// its indentation tokens (<see cref="TokenKind.Indent"/>, <see cref="TokenKind.Dedent"/>), its own tokens
/// and a <see cref="TokenKind.Newline"/>. Wrong indentation is a Parse error, not a Lex error, so it is not
/// thrown here: it becomes a <see cref="TokenKind.IndentationError"/> token that the parser reports when it
/// gets there, in order with the other Parse errors.
/// </summary>
internal sealed class ScriptLexer
{
    private readonly string _source;
    private readonly string _file;
    private readonly List<Token> _tokens = [];

    // The indentation widths of the blocks open at the current line. The top level, 0, is always there.
    private readonly Stack<int> _indents = new([0]);

    // ' ' or '\t': decided by the first indented line of the file.
    private char? _indentCharacter;

    private int _position;
    private int _line = 1;
    private int _lineStart;

    private ScriptLexer(string source, string file)
    {
        _source = source;
        _file = file;
    }

    /// <summary>
    /// Tokenises one file. <paramref name="file"/> is its name ("main.ai", "Traffic.ai"); every token and every
    /// Lex error carries it. Each file is tokenised on its own, so each decides its own indentation.
    /// </summary>
    public static IReadOnlyList<Token> Tokenize(string source, string file) => new ScriptLexer(source, file).Run();

    private bool AtEnd => _position >= _source.Length;

    /// <summary>The character at the current position, or '\0' after the end of the text.</summary>
    private char Current => _position < _source.Length ? _source[_position] : '\0';

    private char Next => _position + 1 < _source.Length ? _source[_position + 1] : '\0';

    /// <summary>Lines end with "\n" or "\r\n", or with the end of the text.</summary>
    private bool AtLineEnd => AtEnd || Current == '\n' || (Current == '\r' && Next == '\n');

    private IReadOnlyList<Token> Run()
    {
        while (!AtEnd)
        {
            LexLine();
        }

        // The end of the text closes every block that is still open.
        var column = ColumnOf(_position);
        while (_indents.Count > 1)
        {
            _indents.Pop();
            Add(TokenKind.Dedent, "", column);
        }

        Add(TokenKind.EndOfFile, "", column);
        return _tokens;
    }

    private void LexLine()
    {
        var indentationStart = _position;
        while (Current is ' ' or '\t')
        {
            _position++;
        }

        var indentation = _source.AsSpan(indentationStart, _position - indentationStart);
        SkipSpacesAndComment();

        // A blank or comment-only line is ignored, its indentation included.
        if (!AtLineEnd)
        {
            AddIndentationTokens(indentation);
            while (!AtLineEnd)
            {
                LexToken();
                SkipSpacesAndComment();
            }

            Add(TokenKind.Newline, "", ColumnOf(_position));
        }

        if (!AtEnd)
        {
            _position += Current == '\r' ? 2 : 1;
            _line++;
            _lineStart = _position;
        }
    }

    private void SkipSpacesAndComment()
    {
        while (Current is ' ' or '\t')
        {
            _position++;
        }

        if (Current == '#')
        {
            while (!AtLineEnd)
            {
                _position++;
            }
        }
    }

    // ---- Indentation ----

    private void AddIndentationTokens(ReadOnlySpan<char> indentation)
    {
        var mixed = MixedIndentationProblem(indentation);
        if (mixed is not null)
        {
            Add(TokenKind.IndentationError, mixed, column: 1);
            return;
        }

        // A file indents with one character only, so the number of characters is enough to compare lines.
        var width = indentation.Length;
        if (width > _indents.Peek())
        {
            _indents.Push(width);
            Add(TokenKind.Indent, "", column: 1);
            return;
        }

        while (width < _indents.Peek())
        {
            _indents.Pop();
            Add(TokenKind.Dedent, "", column: 1);
        }

        if (width != _indents.Peek())
        {
            Add(
                TokenKind.IndentationError,
                "The indentation of this line does not match any block above it. Line it up with the block it belongs to.",
                column: 1);
        }
    }

    /// <summary>The message if this line breaks "spaces or tabs, never both in one file"; otherwise null.</summary>
    private string? MixedIndentationProblem(ReadOnlySpan<char> indentation)
    {
        if (indentation.IsEmpty)
        {
            return null;
        }

        if (indentation.Contains(' ') && indentation.Contains('\t'))
        {
            return "This line is indented with both spaces and tabs. Use only one of them.";
        }

        var character = indentation[0];
        _indentCharacter ??= character;
        if (character == _indentCharacter)
        {
            return null;
        }

        return character == '\t'
            ? "This line is indented with tabs, but the lines above it are indented with spaces. Use only one of them in a file."
            : "This line is indented with spaces, but the lines above it are indented with tabs. Use only one of them in a file.";
    }

    // ---- Tokens ----

    private void LexToken()
    {
        var c = Current;
        if (IsNameStart(c))
        {
            LexWord();
        }
        else if (char.IsAsciiDigit(c))
        {
            LexNumber();
        }
        else if (c is '"' or '\'')
        {
            LexString();
        }
        else
        {
            LexSymbol();
        }
    }

    private static bool IsNameStart(char c) => c == '_' || char.IsLetter(c);

    private static bool IsNamePart(char c) => IsNameStart(c) || char.IsAsciiDigit(c);

    /// <summary>A name, a keyword or a reserved word.</summary>
    private void LexWord()
    {
        var start = _position;
        while (IsNamePart(Current))
        {
            _position++;
        }

        var word = _source[start.._position];
        Add(Keywords.TryGetKind(word, out var kind) ? kind : TokenKind.Name, word, ColumnOf(start));
    }

    /// <summary>Digits with an optional fraction: 0, 42, 3.14.</summary>
    private void LexNumber()
    {
        var start = _position;
        SkipDigits();
        if (Current == '.')
        {
            if (!char.IsAsciiDigit(Next))
            {
                throw Error(start, "A number needs digits after its '.', like 1.5.");
            }

            _position++;
            SkipDigits();
            if (Current == '.')
            {
                throw Error(start, "A number can have only one '.'.");
            }
        }

        if (IsNamePart(Current))
        {
            while (IsNamePart(Current))
            {
                _position++;
            }

            throw Error(start, $"'{_source[start.._position]}' is not a number and not a name. A name cannot start with a digit.");
        }

        var text = _source[start.._position];
        var value = double.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        if (double.IsInfinity(value))
        {
            throw Error(start, "This number is too large.");
        }

        Add(TokenKind.Number, text, ColumnOf(start), value);
    }

    private void SkipDigits()
    {
        while (char.IsAsciiDigit(Current))
        {
            _position++;
        }
    }

    /// <summary>Text between two ' or two ", on one line, with the escapes \n \t \\ \' \".</summary>
    private void LexString()
    {
        var start = _position;
        var quote = Current;
        _position++;

        var value = new StringBuilder();
        while (true)
        {
            if (AtEnd || Current is '\n' or '\r')
            {
                throw Error(start, $"This string is not closed. Add {quote} at its end, on the same line.");
            }

            var c = Current;
            _position++;
            if (c == quote)
            {
                break;
            }

            if (c != '\\')
            {
                value.Append(c);
                continue;
            }

            if (AtEnd || Current is '\n' or '\r')
            {
                continue; // The line ended inside the string: reported above as not closed.
            }

            value.Append(Current switch
            {
                'n' => '\n',
                't' => '\t',
                '\\' => '\\',
                '\'' => '\'',
                '"' => '"',
                _ => throw Error(
                    _position - 1,
                    $"'\\{CharacterAt(_position)}' is not something a string understands. " +
                    "After '\\' comes n (new line), t (tab), \\, ' or \". To get one backslash, write \\\\."),
            });
            _position++;
        }

        Add(TokenKind.String, _source[start.._position], ColumnOf(start), value.ToString());
    }

    private void LexSymbol()
    {
        var start = _position;
        var kind = Current switch
        {
            '(' => TokenKind.LeftParen,
            ')' => TokenKind.RightParen,
            ',' => TokenKind.Comma,
            ':' => TokenKind.Colon,
            '+' => TokenKind.Plus,
            '-' => TokenKind.Minus,
            '*' => TokenKind.Star,
            '/' => TokenKind.Slash,
            '%' => TokenKind.Percent,
            '=' => Next == '=' ? TokenKind.Equal : TokenKind.Assign,
            '!' when Next == '=' => TokenKind.NotEqual,
            '<' => Next == '=' ? TokenKind.LessEqual : TokenKind.Less,
            '>' => Next == '=' ? TokenKind.GreaterEqual : TokenKind.Greater,
            '.' when char.IsAsciiDigit(Next) => throw Error(start, "A number cannot start with '.'. Write a digit before it, like 0.5."),
            '.' => TokenKind.Dot,
            _ => throw Error(start, UnusedCharacterMessage()),
        };

        _position += kind is TokenKind.Equal or TokenKind.NotEqual or TokenKind.LessEqual or TokenKind.GreaterEqual ? 2 : 1;
        Add(kind, _source[start.._position], ColumnOf(start));
    }

    /// <summary>The message for the character at the current position, which the language does not use.</summary>
    private string UnusedCharacterMessage()
    {
        var c = Current;
        switch (c)
        {
            case ';':
                return "';' is not used in the ai language. A line simply ends; remove the ';'.";
            case '{' or '}':
                return $"'{c}' is not used in the ai language. A block starts with ':' at the end of a line, and its lines are indented.";
            case '&':
                return "'&' is not used in the ai language. To ask for two conditions at once, write 'and'.";
            case '|':
                return "'|' is not used in the ai language. To accept one condition or another, write 'or'.";
            case '!':
                return "'!' is only used in '!='. To turn a condition around, write 'not'.";
        }

        var invisible = char.IsControl(c) || char.IsWhiteSpace(c) || char.IsSurrogate(c)
            || char.GetUnicodeCategory(c) == UnicodeCategory.Format;
        if (invisible && !char.IsSurrogatePair(_source, _position))
        {
            var code = ((int)c).ToString("X4", CultureInfo.InvariantCulture);
            return $"There is an invisible character here that the ai language does not use (U+{code}). Delete it; between words, use a normal space.";
        }

        return $"'{CharacterAt(_position)}' is not used in the ai language.";
    }

    /// <summary>The character at the position as text; both halves when it is stored as a pair.</summary>
    private string CharacterAt(int position)
        => _source.Substring(position, char.IsSurrogatePair(_source, position) ? 2 : 1);

    // ---- Helpers ----

    private int ColumnOf(int position) => position - _lineStart + 1;

    private void Add(TokenKind kind, string text, int column, object? value = null)
        => _tokens.Add(new Token(kind, text, _line, column, _file, value));

    private ScriptException Error(int position, string message)
        => new(ScriptErrorKind.Lex, message, _line, ColumnOf(position), _file);
}
