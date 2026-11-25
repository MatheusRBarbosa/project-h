namespace ProjectH.Scripting.Runtime;

/// <summary>
/// A function the language provides. It gets the values of its arguments and returns its value
/// (null when it has nothing to return). To refuse its arguments it throws a <see cref="BuiltinException"/>.
/// </summary>
internal delegate object? Builtin(IReadOnlyList<object?> arguments);

/// <summary>
/// Thrown by a builtin function that cannot do its work. The message is for the player; the interpreter
/// turns it into a Runtime error at the call.
/// </summary>
internal sealed class BuiltinException(string message) : Exception(message);

/// <summary>
/// What wait_month() returns to the interpreter (spec 024): the run pauses there, and the call's value is null once
/// it goes on. Never a value of the language.
/// </summary>
internal sealed class WaitRequest
{
    public static readonly WaitRequest Instance = new();

    private WaitRequest()
    {
    }
}

/// <summary>What range(...) returns: the whole numbers from Start up to, not including, End.</summary>
internal sealed record RangeValue(double Start, double End);

/// <summary>The builtin functions of the language, by name. This is the registry the interpreter calls into.</summary>
internal static class Builtins
{
    public const string WaitMonth = "wait_month";

    /// <summary>What wait_month() does, for the editor (spec 025 K2). The only builtin function with a description.</summary>
    public const string WaitMonthDescription =
        "Pauses your code until next month, then goes on from here. Put it inside a loop to repeat once a month.";

    /// <summary>The builtin functions for one run, writing to <paramref name="output"/>.</summary>
    public static Dictionary<string, Builtin> Create(IScriptOutput output) => new(StringComparer.Ordinal)
    {
        ["print"] = arguments => Print(output, arguments),
        ["range"] = Range,
        [WaitMonth] = WaitForNextMonth,
    };

    /// <summary>wait_month(): ends this month's part of the routine; it goes on from here next month (spec 024 W2).</summary>
    private static object? WaitForNextMonth(IReadOnlyList<object?> arguments)
    {
        if (arguments.Count != 0)
        {
            throw new BuiltinException($"'wait_month' takes no values, like wait_month(), but it was given {arguments.Count}.");
        }

        return WaitRequest.Instance;
    }

    /// <summary>print(a, b, …): one line, the text forms of the arguments separated by one space.</summary>
    private static object? Print(IScriptOutput output, IReadOnlyList<object?> arguments)
    {
        output.WriteLine(string.Join(" ", arguments.Select(Values.Text)));
        return null;
    }

    /// <summary>range(n): 0 … n-1. range(a, b): a … b-1.</summary>
    private static object? Range(IReadOnlyList<object?> arguments)
    {
        if (arguments.Count is not (1 or 2))
        {
            throw new BuiltinException(
                $"'range' takes 1 or 2 values, like range(10) or range(1, 10), but it was given {arguments.Count}.");
        }

        foreach (var argument in arguments)
        {
            if (!Values.IsWholeNumber(argument))
            {
                var given = argument is double ? Values.Text(argument) : Values.Kind(argument);
                throw new BuiltinException($"'range' counts with whole numbers, but it was given {given}.");
            }
        }

        return arguments.Count == 1
            ? new RangeValue(0, (double)arguments[0]!)
            : new RangeValue((double)arguments[0]!, (double)arguments[1]!);
    }
}
