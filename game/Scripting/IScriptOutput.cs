namespace ProjectH.Scripting;

/// <summary>Where a running script writes its lines. Contract of spec 001.</summary>
public interface IScriptOutput
{
    void WriteLine(string text);
}
