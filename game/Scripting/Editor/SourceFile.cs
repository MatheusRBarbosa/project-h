namespace ProjectH.Scripting.Editor;

/// <summary>
/// One file of the project as code assistance reads it (spec 009 S1, S4): its lines, each line's indentation,
/// whether it is blank or comment-only, and its first tokens, read only when asked for. Never fails.
/// </summary>
internal sealed class SourceFile
{
    /// <summary>Enough tokens to tell what a line is: [public|private] var NAME, function NAME (, for NAME in, import NAME.</summary>
    private const int HeadSize = 4;

    private readonly List<Piece>?[] _heads;
    private readonly List<Piece>?[] _all;

    public SourceFile(string name, string text)
    {
        Name = name;
        Lines = text.Split('\n');
        for (var index = 0; index < Lines.Length; index++)
        {
            if (Lines[index].EndsWith('\r') && index < Lines.Length - 1)
            {
                Lines[index] = Lines[index][..^1];
            }
        }

        Indents = new int[Lines.Length];
        Ignored = new bool[Lines.Length];
        for (var index = 0; index < Lines.Length; index++)
        {
            var line = Lines[index];
            var indent = 0;
            while (indent < line.Length && line[indent] is ' ' or '\t')
            {
                indent++;
            }

            Indents[index] = indent;
            Ignored[index] = indent == line.Length || line[indent] == '#';
        }

        _heads = new List<Piece>?[Lines.Length];
        _all = new List<Piece>?[Lines.Length];
    }

    public string Name { get; }

    public string[] Lines { get; }

    /// <summary>The number of spaces and tabs before the line's first other character (S4).</summary>
    public int[] Indents { get; }

    /// <summary>Blank and comment-only lines, which every rule of S4 to S12 skips.</summary>
    public bool[] Ignored { get; }

    /// <summary>The first few tokens of a line.</summary>
    public List<Piece> Head(int line) => _heads[line] ??= LineLexer.Read(Lines[line], Lines[line].Length, HeadSize, out _);

    /// <summary>Every token of a line.</summary>
    public List<Piece> All(int line) => _all[line] ??= LineLexer.Read(Lines[line], Lines[line].Length, 0, out _);

    /// <summary>Where a line's statement starts, after an optional public or private.</summary>
    public static int Lead(List<Piece> pieces) => pieces.Count > 0 && (pieces[0].Is("public") || pieces[0].Is("private")) ? 1 : 0;

    /// <summary>The line's statement keyword (after an optional public or private), or null.</summary>
    public string? Starts(int line)
    {
        var head = Head(line);
        var lead = Lead(head);
        return lead < head.Count && head[lead].IsKeyword ? head[lead].Text : null;
    }

    /// <summary>The NAME of an <c>import NAME</c> line, or null.</summary>
    public string? Imported(int line)
    {
        if (Ignored[line])
        {
            return null;
        }

        var head = Head(line);
        return head.Count >= 2 && head[0].Is("import") && head[1].IsName ? head[1].Text : null;
    }

    /// <summary>The NAME of a <c>[public|private] var NAME</c> line, or null.</summary>
    public string? VariableOf(int line) => NameAfter(line, "var");

    /// <summary>The NAME of a <c>[public|private] function NAME</c> line, or null.</summary>
    public string? FunctionOf(int line) => NameAfter(line, "function");

    /// <summary>The loop variable of a <c>for NAME</c> line, or null.</summary>
    public string? LoopVariableOf(int line)
    {
        if (Ignored[line])
        {
            return null;
        }

        var head = Head(line);
        return head.Count >= 2 && head[0].Is("for") && head[1].IsName ? head[1].Text : null;
    }

    /// <summary>The parameters of a <c>function NAME(a, b…</c> line, as far as they can be read; null when the line has no <c>(</c> after the name.</summary>
    public List<string>? ParametersOf(int line)
    {
        var pieces = All(line);
        var at = Lead(pieces) + 2;
        if (at >= pieces.Count || !pieces[at].Is("("))
        {
            return null;
        }

        var parameters = new List<string>();
        for (at++; at < pieces.Count; at++)
        {
            if (pieces[at].IsName)
            {
                parameters.Add(pieces[at].Text);
            }
            else if (!pieces[at].Is(","))
            {
                break;
            }
        }

        return parameters;
    }

    private string? NameAfter(int line, string keyword)
    {
        if (Ignored[line])
        {
            return null;
        }

        var head = Head(line);
        var lead = Lead(head);
        return lead + 1 < head.Count && head[lead].Is(keyword) && head[lead + 1].IsName ? head[lead + 1].Text : null;
    }
}
