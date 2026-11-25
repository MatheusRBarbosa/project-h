namespace ProjectH.Scripting.Runtime;

/// <summary>
/// print's output for a run that goes on in parts: it writes to the output of the part going on now
/// (<see cref="Target"/>), and to nothing in between.
/// </summary>
internal sealed class ForwardingOutput : IScriptOutput
{
    public IScriptOutput? Target { get; set; }

    public void WriteLine(string text) => Target?.WriteLine(text);
}
