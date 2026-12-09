using ProjectH.Scripting.API;
using ProjectH.Scripting.Parser;
using ProjectH.Scripting.Runtime;

namespace ProjectH.Scripting.Simulation;

/// <summary>
/// Spec 030 P1: what the runner holds. None: nothing runs. Once: started by Run. Always: started by Apply.
/// Spec 070: RunOnceBlock: main.ai's run_once: block, started by the run_once button (added by the qa-agent in RED).
/// </summary>
public enum ProgramMode
{
    None,
    Once,
    Always,
    RunOnceBlock,
}

/// <summary>
/// Spec 030: runs main.ai line by line at a pace set by game-clock time, once (Run) or over and over (Apply), one
/// program at a time.
///
/// A program is a paced run of the <see cref="Interpreter"/>: a suspended iterator that yields a <see cref="SlotMark"/>
/// before each piece of work that takes a slot, and wait_month(). A slot resumes it up to the next mark, so it runs
/// exactly one piece of work, however much code that piece calls into. Everything happens on the caller's thread,
/// inside the public methods; a dropped program is plain objects that nothing refers to any more.
/// </summary>
public sealed class ProgramRunner
{
    /// <summary>Slots per game-clock second (P3).</summary>
    public const double LinesPerSecond = 5;

    /// <summary>How far below a whole slot the time may fall and still count as that slot (P3: Advance(0.6) is 3).</summary>
    private const double Tolerance = 1e-9;

    private Program? _program;

    /// <summary>Time not yet spent on a slot, in slots (P3).</summary>
    private double _pendingSlots;

    /// <summary>What ran in the latest slot (P5), or null.</summary>
    private SlotMark? _current;

    public ProgramRunner()
    {
    }

    public ProgramMode Mode => _program?.Mode ?? ProgramMode.None;

    /// <summary>Paused at wait_month() (P8).</summary>
    public bool IsWaiting => _program?.IsWaiting ?? false;

    /// <summary>File of the latest slot (P5).</summary>
    public string? CurrentFile => _current?.File;

    /// <summary>1-based line of the latest slot (P5).</summary>
    public int? CurrentLine => _current is null ? null : _current.Line;

    /// <summary>P2: check the project; on success drop the current program and start main.ai once.</summary>
    public ScriptResult Run(IReadOnlyDictionary<string, string> files) => Start(files, ProgramMode.Once);

    /// <summary>P2: check the project; on success drop the current program and start main.ai over and over.</summary>
    public ScriptResult Apply(IReadOnlyDictionary<string, string> files) => Start(files, ProgramMode.Always);

    /// <summary>
    /// Spec 070 rule 6: check the project as Run does; when it passes and main.ai has a run_once: block, drop the current
    /// program and start the block (Mode RunOnceBlock). Check fails: Success false, Error set; no block: Success false,
    /// Error null; in both cases nothing changes.
    /// </summary>
    public ScriptResult RunOnceBlock(IReadOnlyDictionary<string, string> files) => Start(files, ProgramMode.RunOnceBlock);

    /// <summary>P9.</summary>
    public void Stop() => Replace(null);

    /// <summary>P8: ends a wait_month(); nothing otherwise.</summary>
    public void MonthBegan()
    {
        if (_program is { IsWaiting: true } program)
        {
            program.IsWaiting = false;
            _pendingSlots = 0; // The next line runs a full slot after the month began.
        }
    }

    /// <summary>Run the slots due in clockSeconds of game-clock time (P3, P4) on the city.</summary>
    public void Advance(double clockSeconds, IRunOutput output, CityState city)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(city);
        if (!double.IsFinite(clockSeconds) || clockSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(clockSeconds), clockSeconds, "Game-clock time is a finite number of seconds, 0 or more.");
        }

        // Nothing running, or waiting for a month: time is not counted.
        if (_program is null || _program.IsWaiting)
        {
            return;
        }

        _pendingSlots += clockSeconds * LinesPerSecond;
        while (_pendingSlots + Tolerance >= 1 && _program is { IsWaiting: false } program)
        {
            _pendingSlots = Math.Max(0, _pendingSlots - 1);
            RunSlot(program, output, city);
        }

        // Time left when the program ended or began to wait is dropped.
        if (_program is null or { IsWaiting: true })
        {
            _pendingSlots = 0;
        }
    }

    private ScriptResult Start(IReadOnlyDictionary<string, string> files, ProgramMode mode)
    {
        ArgumentNullException.ThrowIfNull(files);

        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            copy[name] = text ?? throw new ArgumentException($"The text of the file '{name}' is null.", nameof(files));
        }

        if (!copy.ContainsKey(ProjectReader.MainFile))
        {
            throw new ArgumentException($"A project needs a file named {ProjectReader.MainFile}: it is the program that runs.", nameof(files));
        }

        var output = new ForwardingOutput();
        var builtins = Builtins.Create(output);
        IReadOnlyList<ScriptFile> reached;
        try
        {
            // Tokens, syntax and the import and class file rules; nothing runs.
            reached = ProjectReader.Read(copy, builtins.Keys);
        }
        catch (ScriptException problem)
        {
            return new ScriptResult(Success: false, problem.Error);
        }

        // Spec 070 rule 6: main.ai (read last) has no run_once: block, so the button has nothing to start.
        if (mode == ProgramMode.RunOnceBlock && reached[^1].RunOnce is null)
        {
            return new ScriptResult(Success: false, Error: null);
        }

        Replace(new Program(mode, output, builtins, reached, copy.Keys.ToHashSet(StringComparer.Ordinal)));
        return new ScriptResult(Success: true, Error: null);
    }

    /// <summary>Drops the program running so far, if any, and holds <paramref name="next"/> instead, from its top.</summary>
    private void Replace(Program? next)
    {
        _program?.EndPass();
        _program = next;
        _pendingSlots = 0;
        _current = null;
    }

    /// <summary>One slot (P4): resumes the program up to its next mark, then runs the piece of work that mark stands for.</summary>
    private void RunSlot(Program program, IRunOutput output, CityState city)
    {
        program.Output.Target = output;
        program.City = city;
        try
        {
            // At the start of a pass or right after a wait, the program is first brought to its next piece of work.
            // What it runs on the way is the rest of the line that waited.
            if (program.Next is null && !program.Resume())
            {
                EndOfPass(program);
                return;
            }

            if (program.IsWaiting)
            {
                return; // A second wait_month() on the line that waited.
            }

            var mark = program.Next!;
            program.Next = null;
            if (mark == SlotMark.End)
            {
                _current = null;
                EndOfPass(program);
                return;
            }

            _current = mark;
            if (!program.Resume())
            {
                EndOfPass(program);
            }
        }
        catch (ScriptException problem)
        {
            output.WriteError(problem.Error);
            EndOfPass(program);
        }
        finally
        {
            // Between slots the program holds nothing of the caller's.
            program.Output.Target = null;
            program.City = null;
        }
    }

    /// <summary>
    /// P6, P7: a Once program is over, and so is a RunOnceBlock program (spec 070); an Always program starts a new pass
    /// at its next slot.
    /// </summary>
    private void EndOfPass(Program program)
    {
        program.EndPass();
        if (program.Mode is ProgramMode.Once or ProgramMode.RunOnceBlock)
        {
            Replace(null);
        }
    }

    /// <summary>One program: the project as read when it started, and the pass going on now.</summary>
    private sealed class Program(
        ProgramMode mode,
        ForwardingOutput output,
        IReadOnlyDictionary<string, Builtin> builtins,
        IReadOnlyList<ScriptFile> files,
        IReadOnlySet<string> fileNames)
    {
        private Interpreter? _interpreter;
        private IEnumerator<object?>? _pass;

        public ProgramMode Mode { get; } = mode;

        public ForwardingOutput Output { get; } = output;

        public bool IsWaiting { get; set; }

        /// <summary>The piece of work the next slot runs, once the program has been brought to it; null otherwise.</summary>
        public SlotMark? Next { get; set; }

        /// <summary>The city of the slot going on now; null between slots.</summary>
        public CityState? City { get; set; }

        /// <summary>
        /// Runs the pass on up to its next mark (<see cref="Next"/>) or wait_month() (<see cref="IsWaiting"/>), starting
        /// a new pass, with fresh classes and variables, when none is going on. False when the pass has ended.
        /// </summary>
        public bool Resume()
        {
            if (_pass is null)
            {
                _interpreter = new Interpreter(builtins, fileNames) { Paced = true };
                _pass = _interpreter.Run(files, runOnceBlock: Mode == ProgramMode.RunOnceBlock).GetEnumerator();
            }

            var interpreter = _interpreter!;
            interpreter.City = City;
            interpreter.ResetSteps(); // P10: no step limit; a slot runs a bounded amount of work.
            try
            {
                if (!_pass.MoveNext())
                {
                    return false;
                }
            }
            finally
            {
                interpreter.City = null;
            }

            if (_pass.Current is SlotMark mark)
            {
                Next = mark;
            }
            else
            {
                IsWaiting = true;
            }

            return true;
        }

        /// <summary>Drops the pass going on now: nothing of it can run again.</summary>
        public void EndPass()
        {
            _pass?.Dispose();
            _pass = null;
            _interpreter = null;
            Next = null;
            IsWaiting = false;
        }
    }
}
