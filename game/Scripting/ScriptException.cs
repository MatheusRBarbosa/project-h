using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting;

/// <summary>
/// The first error of a run, on its way out of the lexer, the parser or the runtime.
/// <see cref="AiScript.RunProject"/> catches it and returns its <see cref="Error"/>; it never reaches the caller.
/// </summary>
internal sealed class ScriptException : Exception
{
    public ScriptException(ScriptErrorKind kind, string message, int line, int column, string file)
        : base(message)
    {
        Error = new ScriptError(kind, message, line, column, file);
    }

    /// <summary>An error that points at the first character of a token, in the file the token comes from.</summary>
    public ScriptException(ScriptErrorKind kind, string message, Token token)
        : this(kind, message, token.Line, token.Column, token.File)
    {
    }

    public ScriptError Error { get; }
}
