namespace ProjectH.Scripting;

/// <summary>
/// Outcome of a run: Success with a null Error, or a failure with its Error. Contract of spec 001.
/// Spec 024: IsWaiting is true when the run stopped at wait_month() (default false). Added by the qa-agent in RED as a
/// plain field: nothing sets it yet.
/// </summary>
public sealed record ScriptResult(bool Success, ScriptError? Error, bool IsWaiting = false);
