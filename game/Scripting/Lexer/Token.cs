namespace ProjectH.Scripting.Lexer;

/// <summary>
/// One piece of the source text.
/// <see cref="Text"/> is the piece as it was typed; <see cref="Line"/> and <see cref="Column"/> are 1-based
/// and point at its first character (a tab is one column). <see cref="File"/> is the file it comes from, so an
/// error at a token is always reported in the right file, wherever the run is when it happens.
/// <see cref="Value"/> is set for <see cref="TokenKind.Number"/> and <see cref="TokenKind.String"/> only.
/// </summary>
internal readonly record struct Token(TokenKind Kind, string Text, int Line, int Column, string File, object? Value = null);
