namespace ProjectH.Scripting;

/// <summary>
/// The first error of a run. Line and Column are 1-based. Contract of spec 001.
/// Spec 005: File is the name of the file the error is in, as given to <see cref="AiScript.RunProject"/>.
/// </summary>
public sealed record ScriptError(ScriptErrorKind Kind, string Message, int Line, int Column, string File = "main.ai");
