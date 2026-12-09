using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Parser;

/// <summary>
/// A statement of the syntax tree: one line of the program, with its block when it has one.
/// <see cref="Start"/> is the first token of the line.
/// </summary>
internal abstract record Statement(Token Start);

/// <summary>var NAME = value</summary>
internal sealed record VarStatement(Token Start, Token Name, Expr Value) : Statement(Start);

/// <summary>NAME = value</summary>
internal sealed record AssignStatement(Token Start, Token Name, Expr Value) : Statement(Start);

/// <summary>Target.Member = value, or this.Member = value.</summary>
internal sealed record MemberAssignStatement(Token Start, MemberExpr Target, Expr Value) : Statement(Start);

/// <summary>A line that is only an expression, usually a call such as print(...).</summary>
internal sealed record ExpressionStatement(Token Start, Expr Expression) : Statement(Start);

/// <summary>if / elif ... / else. <see cref="Branches"/> holds the if and every elif, in order.</summary>
internal sealed record IfStatement(Token Start, IReadOnlyList<IfBranch> Branches, IReadOnlyList<Statement>? Else)
    : Statement(Start);

/// <summary>An if or elif line and its block. <see cref="Keyword"/> is the 'if' or 'elif'.</summary>
internal sealed record IfBranch(Token Keyword, Expr Condition, IReadOnlyList<Statement> Body);

/// <summary>while condition:</summary>
internal sealed record WhileStatement(Token Start, Expr Condition, IReadOnlyList<Statement> Body) : Statement(Start);

/// <summary>for NAME in range(...):</summary>
internal sealed record ForStatement(Token Start, Token Variable, CallExpr Range, IReadOnlyList<Statement> Body)
    : Statement(Start);

/// <summary>return, or return value. Only inside the body of a function or a method.</summary>
internal sealed record ReturnStatement(Token Start, Expr? Value) : Statement(Start);

/// <summary>
/// function NAME(PARAMETERS): and its body, for a function of main.ai and for a method of a class alike.
/// Not a statement: a definition runs nothing where it stands, so the parser keeps it apart from the lines
/// that run (see <see cref="ScriptFile"/>).
/// </summary>
internal sealed record FunctionDefinition(Token Start, Token Name, IReadOnlyList<Token> Parameters, IReadOnlyList<Statement> Body);

/// <summary>[public | private] var NAME = value, in a class.</summary>
internal sealed record AttributeDefinition(Token Name, bool IsPrivate, Expr Value);

/// <summary>[public | private] function NAME(...):, in a class.</summary>
internal sealed record MethodDefinition(FunctionDefinition Function, bool IsPrivate);

/// <summary>
/// class NAME: and its members. <see cref="Attributes"/> are in the order written, which is the order they get
/// their values in; no two members, attribute or method, share a name.
/// </summary>
internal sealed record ClassDefinition(
    Token Name,
    IReadOnlyList<AttributeDefinition> Attributes,
    IReadOnlyDictionary<string, MethodDefinition> Methods);

/// <summary>
/// One parsed file of a project. <see cref="Imports"/> are the names of its import lines, in order.
/// main.ai has <see cref="Statements"/> (the top-level lines that run, in order) and <see cref="Functions"/> (by
/// name, known in the whole file whatever line they are defined on), and no class. A class file has its
/// <see cref="Class"/> and nothing else.
/// Spec 070: <see cref="RunOnce"/> is the body of main.ai's run_once: block, or null when it has none. It is not part of
/// <see cref="Statements"/>: only the run_once button runs it.
/// </summary>
internal sealed record ScriptFile(
    string Name,
    IReadOnlyList<Token> Imports,
    IReadOnlyList<Statement> Statements,
    IReadOnlyDictionary<string, FunctionDefinition> Functions,
    ClassDefinition? Class,
    IReadOnlyList<Statement>? RunOnce = null);
