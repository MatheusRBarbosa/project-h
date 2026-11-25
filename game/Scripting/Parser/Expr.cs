using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Parser;

/// <summary>
/// An expression of the syntax tree: something that has a value.
/// <see cref="Token"/> is where an error in this expression points.
/// </summary>
internal abstract record Expr(Token Token)
{
    /// <summary>Whether a call sits anywhere in this expression: only then can evaluating it reach wait_month() (spec 024).</summary>
    public abstract bool HasCall { get; }
}

/// <summary>A number, a string, true, false or null written in the source.</summary>
internal sealed record LiteralExpr(Token Literal, object? Value) : Expr(Literal)
{
    public override bool HasCall => false;
}

/// <summary>The value of a variable.</summary>
internal sealed record NameExpr(Token Name) : Expr(Name)
{
    public override bool HasCall => false;
}

/// <summary>-x or not x.</summary>
internal sealed record UnaryExpr(Token Operator, Expr Operand) : Expr(Operator)
{
    public override bool HasCall { get; } = Operand.HasCall;
}

/// <summary>Arithmetic, comparison and equality: both sides are always evaluated.</summary>
internal sealed record BinaryExpr(Expr Left, Token Operator, Expr Right) : Expr(Operator)
{
    public override bool HasCall { get; } = Left.HasCall || Right.HasCall;
}

/// <summary>and / or: the right side is evaluated only when the left side does not decide.</summary>
internal sealed record LogicalExpr(Expr Left, Token Operator, Expr Right) : Expr(Operator)
{
    public override bool HasCall { get; } = Left.HasCall || Right.HasCall;
}

/// <summary>name(arguments).</summary>
internal sealed record CallExpr(Token Name, IReadOnlyList<Expr> Arguments) : Expr(Name)
{
    public override bool HasCall => true;
}

/// <summary>
/// Target.Member, read as a value. <see cref="Target"/> is a class name or 'this'. Errors about the class point
/// at <see cref="Target"/>, errors about the member at <see cref="Member"/>.
/// </summary>
internal sealed record MemberExpr(Token Target, Token Member) : Expr(Target)
{
    public override bool HasCall => false;
}

/// <summary>Target.Member(arguments): a call of a method.</summary>
internal sealed record MemberCallExpr(Token Target, Token Member, IReadOnlyList<Expr> Arguments) : Expr(Target)
{
    public override bool HasCall => true;
}
