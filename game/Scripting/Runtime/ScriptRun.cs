using ProjectH.Scripting.API;
using ProjectH.Scripting.Parser;

namespace ProjectH.Scripting.Runtime;

/// <summary>
/// One run of a project, which may go on in several parts (spec 024): each <see cref="Continue"/> runs until
/// wait_month(), the end of main.ai or an error. Between parts the run is paused: a suspended iterator of the
/// <see cref="Interpreter"/> and the objects it refers to, and nothing else. No thread or task waits for it, it holds
/// no output or city of an earlier part, and once dropped it can never run again.
/// </summary>
internal sealed class ScriptRun
{
    private readonly ForwardingOutput _output;
    private readonly Interpreter _interpreter;
    private IEnumerator<object?>? _rest;

    private ScriptRun(ForwardingOutput output, Interpreter interpreter, IEnumerator<object?> rest)
    {
        _output = output;
        _interpreter = interpreter;
        _rest = rest;
    }

    /// <summary>True while the run is paused at wait_month(): <see cref="Continue"/> goes on from there.</summary>
    public bool IsWaiting { get; private set; }

    /// <summary>
    /// Reads the project (main.ai and what it imports) and prepares a run that has not started. Throws the
    /// <see cref="ScriptException"/> of a Lex or Parse error.
    /// </summary>
    public static ScriptRun Start(IReadOnlyDictionary<string, string> sources)
    {
        var output = new ForwardingOutput();
        var builtins = Builtins.Create(output);
        var reached = ProjectReader.Read(sources, builtins.Keys);
        var interpreter = new Interpreter(builtins, sources.Keys.ToHashSet(StringComparer.Ordinal));
        return new ScriptRun(output, interpreter, interpreter.Run(reached).GetEnumerator());
    }

    /// <summary>
    /// Runs the next part on <paramref name="city"/>, printing to <paramref name="output"/>, with its own step limit.
    /// Returns once the part has waited (Success, IsWaiting), ended (Success) or failed (the Runtime error).
    /// </summary>
    public ScriptResult Continue(IScriptOutput output, CityState city, int maxSteps)
    {
        if (_rest is null)
        {
            throw new InvalidOperationException("This run has ended.");
        }

        _output.Target = output;
        _interpreter.City = city;
        _interpreter.MaxSteps = maxSteps;
        _interpreter.ResetSteps();
        try
        {
            IsWaiting = _rest.MoveNext();
            if (!IsWaiting)
            {
                End();
            }

            return new ScriptResult(Success: true, Error: null, IsWaiting);
        }
        catch (ScriptException problem)
        {
            IsWaiting = false;
            End();
            return new ScriptResult(Success: false, problem.Error);
        }
        finally
        {
            // A paused run keeps nothing of this part's host objects.
            _output.Target = null;
            _interpreter.City = null;
        }
    }

    private void End()
    {
        _rest?.Dispose();
        _rest = null;
    }
}
