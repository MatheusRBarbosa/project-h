namespace ProjectH.Scripting;

/// <summary>Kind of a script error. Contract of spec 001.</summary>
public enum ScriptErrorKind
{
    Lex,
    Parse,
    Runtime,
}
