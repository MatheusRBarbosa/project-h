namespace ProjectH.Scripting.Simulation;

/// <summary>
/// Spec 030: what a running program writes, printed lines (WriteLine) and Runtime errors (WriteError), in the order
/// they happen. Contract of spec 030, added by the qa-agent in RED.
/// </summary>
public interface IRunOutput : IScriptOutput
{
    void WriteError(ScriptError error);
}
