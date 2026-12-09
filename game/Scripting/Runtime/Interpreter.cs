using System.Globalization;
using System.Runtime.CompilerServices;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Lexer;
using ProjectH.Scripting.Parser;

namespace ProjectH.Scripting.Runtime;

/// <summary>
/// Runs a project by walking its syntax trees: first the set-up of every class, then main.ai. Statements are
/// executed, expressions are evaluated. The first thing that cannot be carried out stops the run with a
/// Runtime error.
///
/// Spec 024: a run can pause at wait_month() and go on later from that very point. Everything that can reach a call
/// (blocks, statements and expressions holding a call, calls themselves) is written as an iterator: wait_month()
/// yields, every iterator above it yields in turn, and the chain of suspended iterators is the paused routine, with
/// every variable, loop position and call in progress. Resuming is the next MoveNext. No thread or task is involved:
/// a paused run is plain objects, and dropping it drops everything. Code that holds no call (most expressions) is
/// evaluated directly, as before, since nothing in it can wait. Iterators report their result through
/// <see cref="_value"/> (expressions) and <see cref="_flow"/> (statements and blocks), read right after they finish.
///
/// One interpreter is one run. Between parts of a run (months) the host changes <see cref="City"/> and
/// <see cref="MaxSteps"/> and calls <see cref="ResetSteps"/>.
/// </summary>
/// <param name="projectFiles">The names of every file of the project, to tell a class that is not imported from one that does not exist.</param>
internal sealed class Interpreter(
    IReadOnlyDictionary<string, Builtin> builtins,
    IReadOnlySet<string> projectFiles)
{
    /// <summary>
    /// How deep the operations of one expression may sit inside each other. A line of thousands of "+ 1"
    /// is one very deep expression, and evaluating it without a limit would end the game with a stack overflow.
    /// Counted within one call: every call starts again from zero.
    /// </summary>
    private const int MaxExpressionDepth = 200;

    /// <summary>
    /// How many calls of the player's functions and methods, together, may be in progress at once. It stops a
    /// function or method that calls itself without end long before the stack runs out.
    /// </summary>
    private const int MaxCallDepth = 200;

    /// <summary>
    /// When the stack runs short while calls are in progress, which can happen before <see cref="MaxCallDepth"/>
    /// on a thread with a small stack or with long lines. It must not claim that the limit of 200 was reached.
    /// </summary>
    private const string CallsTooDeep =
        "The function calls went too deep: too many calls of functions and methods are waiting for each other. " +
        "Look for a function or method that keeps calling itself, or make the calls fewer or their lines shorter.";

    /// <summary>The longest string + may build. Without it a short loop could fill the memory.</summary>
    private const int MaxStringLength = 10_000;

    /// <summary>How a statement ended: the run goes on with the next one, or a 'return' ends the call.</summary>
    private enum Flow
    {
        Next,
        Return,
    }

    /// <summary>What the code running now can reach: main.ai's, or that of the class whose method is running.</summary>
    private CodeContext _context = new(
        new Dictionary<string, FunctionDefinition>(),
        new Dictionary<string, ClassObject>(),
        new Dictionary<string, CityModule>(),
        self: null,
        topLevel: null);

    private int _steps;
    private int _expressionDepth;
    private int _callDepth;

    /// <summary>The value of the last 'return', read by the call it ended.</summary>
    private object? _returnValue;

    /// <summary>The value of the last expression evaluated by an iterator (<see cref="EvaluateSteps"/> and the calls).</summary>
    private object? _value;

    /// <summary>How the last statement or block run by an iterator ended.</summary>
    private Flow _flow;

    /// <summary>The city the built-in modules read and change in the part of the run going on now.</summary>
    public CityState? City { get; set; }

    /// <summary>The step limit of the part of the run going on now (spec 024 W6).</summary>
    public int MaxSteps { get; set; } = 1_000_000;

    /// <summary>
    /// Spec 030: a paced run also yields a <see cref="SlotMark"/> before each piece of work that takes a slot, and
    /// <see cref="SlotMark.End"/> once main.ai has ended. An unpaced run yields only wait_month().
    /// </summary>
    public bool Paced { get; init; }

    /// <summary>Spec 024 W6: every part of a run (every month) counts its steps from 0.</summary>
    public void ResetSteps() => _steps = 0;

    /// <summary>
    /// Runs the files in the order given, which is set-up order (see <see cref="ProjectReader.Read"/>): every class
    /// is set up after the classes it imports, and main.ai, the last file, runs once all of them are set up.
    /// Each item yielded is a wait_month(): the run is paused until the next MoveNext.
    /// </summary>
    /// <param name="runOnceBlock">
    /// Spec 070: run main.ai's run_once: block instead of its top-level lines, in a block of its own whose enclosing
    /// scope holds none of main.ai's top-level variables. The classes are set up first, as for any run.
    /// </param>
    public IEnumerable<object?> Run(IReadOnlyList<ScriptFile> files, bool runOnceBlock = false)
    {
        var classes = new Dictionary<string, ClassObject>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            var imports = new Dictionary<string, ClassObject>(StringComparer.Ordinal);
            var modules = new Dictionary<string, CityModule>(StringComparer.Ordinal);
            foreach (var import in file.Imports)
            {
                var name = import.Text;
                if (CityModules.ByName.TryGetValue(name, out var module))
                {
                    modules.Add(name, module);
                }
                else
                {
                    imports.Add(name, classes[name]);
                }
            }

            if (file.Class is { } definition)
            {
                var created = new ClassObject(definition, imports, modules);
                classes.Add(created.Name, created);
                foreach (var pause in SetUp(created))
                {
                    yield return pause;
                }
            }
            else
            {
                var topLevel = new Scope(parent: null);
                _context = new CodeContext(file.Functions, imports, modules, self: null, topLevel);
                var statements = runOnceBlock ? file.RunOnce ?? [] : file.Statements;
                var scope = runOnceBlock ? new Scope(topLevel) : topLevel;
                foreach (var pause in ExecuteBlock(statements, scope))
                {
                    yield return pause;
                }

                if (Paced)
                {
                    yield return SlotMark.End;
                }
            }
        }
    }

    /// <summary>Gives the attributes of a class their first values, top to bottom.</summary>
    private IEnumerable<object?> SetUp(ClassObject created)
    {
        _context = created.Context;
        foreach (var attribute in created.Definition.Attributes)
        {
            if (Paced)
            {
                yield return SlotMark.At(attribute.Name);
            }

            CountStep(attribute.Name);
            foreach (var pause in EvaluateSteps(attribute.Value, new Scope(parent: null)))
            {
                yield return pause;
            }

            created.SetValue(attribute.Name.Text, _value);
        }
    }

    // ---- Statements ----

    /// <summary>Runs a block; <see cref="_flow"/> then tells whether a 'return' ended it.</summary>
    private IEnumerable<object?> ExecuteBlock(IReadOnlyList<Statement> statements, Scope scope)
    {
        foreach (var statement in statements)
        {
            // An if, while or for takes its slots at each condition it checks, not as a whole.
            if (Paced && statement is not (IfStatement or WhileStatement or ForStatement))
            {
                yield return SlotMark.At(statement.Start);
            }

            Flow flow;
            if (IsDirect(statement))
            {
                flow = ExecuteDirect(statement, scope);
            }
            else
            {
                foreach (var pause in ExecuteSteps(statement, scope))
                {
                    yield return pause;
                }

                flow = _flow;
            }

            if (flow == Flow.Return)
            {
                _flow = Flow.Return;
                yield break;
            }
        }

        _flow = Flow.Next;
    }

    /// <summary>A line with no block and no call: nothing in it can wait, so it runs directly.</summary>
    private static bool IsDirect(Statement statement) => statement switch
    {
        VarStatement declaration => !declaration.Value.HasCall,
        AssignStatement assignment => !assignment.Value.HasCall,
        MemberAssignStatement assignment => !assignment.Value.HasCall,
        ExpressionStatement expression => !expression.Expression.HasCall,
        ReturnStatement exit => exit.Value is null || !exit.Value.HasCall,
        _ => false,
    };

    /// <summary>A statement <see cref="IsDirect"/> accepts.</summary>
    private Flow ExecuteDirect(Statement statement, Scope scope)
    {
        CountStep(statement.Start);
        switch (statement)
        {
            case VarStatement declaration:
                Declare(declaration, Evaluate(declaration.Value, scope), scope);
                return Flow.Next;
            case AssignStatement assignment:
                Assign(assignment, Evaluate(assignment.Value, scope), scope);
                return Flow.Next;
            case MemberAssignStatement assignment:
                SetMember(assignment.Target, Evaluate(assignment.Value, scope), scope);
                return Flow.Next;
            case ExpressionStatement expression:
                Evaluate(expression.Expression, scope);
                return Flow.Next;
            case ReturnStatement exit:
                _returnValue = exit.Value is null ? null : Evaluate(exit.Value, scope);
                return Flow.Return;
            default:
                throw new InvalidOperationException($"The statement {statement.GetType().Name} cannot run directly.");
        }
    }

    /// <summary>Any statement; <see cref="_flow"/> then tells how it ended.</summary>
    private IEnumerable<object?> ExecuteSteps(Statement statement, Scope scope)
    {
        CountStep(statement.Start);
        switch (statement)
        {
            case VarStatement declaration:
                foreach (var pause in EvaluateSteps(declaration.Value, scope))
                {
                    yield return pause;
                }

                Declare(declaration, _value, scope);
                break;

            case AssignStatement assignment:
                foreach (var pause in EvaluateSteps(assignment.Value, scope))
                {
                    yield return pause;
                }

                Assign(assignment, _value, scope);
                break;

            case MemberAssignStatement assignment:
                foreach (var pause in EvaluateSteps(assignment.Value, scope))
                {
                    yield return pause;
                }

                SetMember(assignment.Target, _value, scope);
                break;

            case ExpressionStatement expression:
                foreach (var pause in EvaluateSteps(expression.Expression, scope))
                {
                    yield return pause;
                }

                break;

            case IfStatement branching:
                foreach (var pause in ExecuteIf(branching, scope))
                {
                    yield return pause;
                }

                yield break; // _flow is the branch's.

            case WhileStatement loop:
                foreach (var pause in ExecuteWhile(loop, scope))
                {
                    yield return pause;
                }

                yield break;

            case ForStatement loop:
                foreach (var pause in ExecuteFor(loop, scope))
                {
                    yield return pause;
                }

                yield break;

            case ReturnStatement exit:
                object? value = null;
                if (exit.Value is not null)
                {
                    foreach (var pause in EvaluateSteps(exit.Value, scope))
                    {
                        yield return pause;
                    }

                    value = _value;
                }

                _returnValue = value;
                _flow = Flow.Return;
                yield break;

            default:
                throw new InvalidOperationException($"The interpreter does not know the statement {statement.GetType().Name}.");
        }

        _flow = Flow.Next;
    }

    private static void Declare(VarStatement declaration, object? value, Scope scope)
    {
        var name = declaration.Name.Text;
        if (!scope.TryDeclare(name, value))
        {
            throw Error(declaration.Name, $"A variable named '{name}' already exists in this block. To change it, write '{name} = ...' without 'var'.");
        }
    }

    private void Assign(AssignStatement assignment, object? value, Scope scope)
    {
        var name = assignment.Name.Text;
        if (!scope.TryAssign(name, value))
        {
            throw Error(assignment.Name, $"There is no variable named '{name}' to change. To create it, write: var {name} = ...{MemberHint(name)}");
        }
    }

    private IEnumerable<object?> ExecuteIf(IfStatement statement, Scope scope)
    {
        foreach (var branch in statement.Branches)
        {
            if (Paced)
            {
                yield return SlotMark.At(branch.Keyword);
            }

            // A condition with no call is evaluated directly, without an iterator.
            if (branch.Condition.HasCall)
            {
                foreach (var pause in EvaluateSteps(branch.Condition, scope))
                {
                    yield return pause;
                }
            }
            else
            {
                _value = Evaluate(branch.Condition, scope);
            }

            if (Values.IsTruthy(_value))
            {
                foreach (var pause in ExecuteBlock(branch.Body, new Scope(scope)))
                {
                    yield return pause;
                }

                yield break;
            }
        }

        if (statement.Else is null)
        {
            _flow = Flow.Next;
            yield break;
        }

        foreach (var pause in ExecuteBlock(statement.Else, new Scope(scope)))
        {
            yield return pause;
        }
    }

    private IEnumerable<object?> ExecuteWhile(WhileStatement statement, Scope scope)
    {
        while (true)
        {
            if (Paced)
            {
                yield return SlotMark.At(statement.Start);
            }

            // A condition with no call is evaluated directly, without an iterator.
            if (statement.Condition.HasCall)
            {
                foreach (var pause in EvaluateSteps(statement.Condition, scope))
                {
                    yield return pause;
                }
            }
            else
            {
                _value = Evaluate(statement.Condition, scope);
            }

            if (!Values.IsTruthy(_value))
            {
                break;
            }

            CountStep(statement.Start);
            foreach (var pause in ExecuteBlock(statement.Body, new Scope(scope))) // A fresh scope on every iteration.
            {
                yield return pause;
            }

            if (_flow == Flow.Return)
            {
                yield break;
            }
        }

        _flow = Flow.Next;
    }

    private IEnumerable<object?> ExecuteFor(ForStatement statement, Scope scope)
    {
        // Paced, every check for another round takes a slot; the first one also reads the bounds.
        if (Paced)
        {
            yield return SlotMark.At(statement.Start);
        }

        // The bounds are read once, before the first iteration.
        foreach (var pause in Invoke(statement.Range, scope))
        {
            yield return pause;
        }

        if (_value is not RangeValue range)
        {
            throw Error(statement.Range.Name, "'for' needs range(...) after 'in'.");
        }

        var first = true;
        for (var number = range.Start; ; number++)
        {
            if (Paced && !first)
            {
                yield return SlotMark.At(statement.Start);
            }

            first = false;

            if (!(number < range.End))
            {
                break;
            }

            CountStep(statement.Start);

            // A fresh scope on every iteration; the loop variable lives in it, next to the variables of the body.
            var iteration = new Scope(scope);
            iteration.TryDeclare(statement.Variable.Text, number);
            foreach (var pause in ExecuteBlock(statement.Body, iteration))
            {
                yield return pause;
            }

            if (_flow == Flow.Return)
            {
                yield break;
            }
        }

        _flow = Flow.Next;
    }

    /// <summary>One step for every statement executed, every loop iteration started and every attribute set up.</summary>
    private void CountStep(Token at)
    {
        if (_steps >= MaxSteps)
        {
            throw Error(at, string.Create(
                CultureInfo.InvariantCulture,
                $"The program was stopped because it ran for too long: it reached the step limit of {MaxSteps} steps. Look for a loop that never ends. To repeat something once a month, call wait_month() inside the loop."));
        }

        _steps++;
    }

    // ---- Expressions ----

    /// <summary>One level deeper in an expression, with its limit.</summary>
    private void EnterExpression(Expr expression)
    {
        // The limit is the same on every computer; the stack check is there for a thread whose stack is
        // too small even for that.
        _expressionDepth++;
        if (_expressionDepth > MaxExpressionDepth)
        {
            throw Error(expression.Token, "This line does too much at once. Split it into smaller steps, keeping the results in variables.");
        }

        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw Error(expression.Token, _callDepth > 0
                ? CallsTooDeep
                : "This line does too much at once. Split it into smaller steps, keeping the results in variables.");
        }
    }

    /// <summary>An expression that holds no call: nothing in it can wait.</summary>
    private object? Evaluate(Expr expression, Scope scope)
    {
        EnterExpression(expression);
        var value = expression switch
        {
            LiteralExpr literal => literal.Value,
            NameExpr name => Lookup(name, scope),
            UnaryExpr unary => ApplyUnary(unary, Evaluate(unary.Operand, scope)),
            BinaryExpr binary => EvaluateBinary(binary, scope),
            LogicalExpr logical => EvaluateLogical(logical, scope),
            MemberExpr member => GetMember(member, scope),
            _ => throw new InvalidOperationException($"The expression {expression.GetType().Name} holds a call and cannot be evaluated directly."),
        };

        _expressionDepth--;
        return value;
    }

    /// <summary>Any expression; its value is then in <see cref="_value"/>.</summary>
    private IEnumerable<object?> EvaluateSteps(Expr expression, Scope scope)
    {
        if (!expression.HasCall)
        {
            _value = Evaluate(expression, scope);
            yield break;
        }

        EnterExpression(expression);
        switch (expression)
        {
            case UnaryExpr unary:
                foreach (var pause in EvaluateSteps(unary.Operand, scope))
                {
                    yield return pause;
                }

                _value = ApplyUnary(unary, _value);
                break;

            case BinaryExpr binary:
                foreach (var pause in EvaluateSteps(binary.Left, scope))
                {
                    yield return pause;
                }

                var left = _value;
                foreach (var pause in EvaluateSteps(binary.Right, scope))
                {
                    yield return pause;
                }

                _value = ApplyBinary(binary.Operator, left, _value);
                break;

            case LogicalExpr logical:
                foreach (var pause in EvaluateSteps(logical.Left, scope))
                {
                    yield return pause;
                }

                if (!LeftDecides(logical, _value))
                {
                    foreach (var pause in EvaluateSteps(logical.Right, scope))
                    {
                        yield return pause;
                    }
                }

                break;

            case CallExpr call:
                foreach (var pause in Invoke(call, scope))
                {
                    yield return pause;
                }

                if (_value is RangeValue)
                {
                    throw Error(call.Name, "range(...) only works in a 'for' line, like: for i in range(10):");
                }

                break;

            case MemberCallExpr call:
                foreach (var pause in CallMethod(call, scope))
                {
                    yield return pause;
                }

                break;

            default:
                throw new InvalidOperationException($"The interpreter does not know the expression {expression.GetType().Name}.");
        }

        _expressionDepth--;
    }

    private object? Lookup(NameExpr expression, Scope scope)
    {
        var name = expression.Name.Text;
        if (scope.TryGet(name, out var value))
        {
            return value;
        }

        if (BuiltinEnums.IsEnum(name))
        {
            throw Error(expression.Name, $"'{name}' is a built-in enum, not a value. Use one of its members: {BuiltinEnums.Options(name)}.");
        }

        if (_context.Imports.ContainsKey(name))
        {
            throw Error(expression.Name, $"'{name}' is a class, not a value. Use its members, like: {name}.name");
        }

        if (_context.Modules.TryGetValue(name, out var module))
        {
            throw Error(expression.Name, $"'{name}' is a built-in module, not a value. Use its members, like: {name}.{module.Info.Variables[0]}");
        }

        if (_context.Functions.ContainsKey(name) || builtins.ContainsKey(name))
        {
            throw Error(expression.Name, $"'{name}' is a function, not a variable. To call it, write: {name}(...)");
        }

        var hint = MemberHint(name)
            ?? DidYouMean(name, Keywords.Words)
            ?? " A variable is created with 'var' and lives until the end of its block.";
        throw Error(expression.Name, $"There is no variable named '{name}' here.{hint}");
    }

    private static object? ApplyUnary(UnaryExpr expression, object? operand)
    {
        if (expression.Operator.Kind == TokenKind.Not)
        {
            return !Values.IsTruthy(operand);
        }

        if (operand is not double number)
        {
            throw Error(expression.Operator, $"'-' needs a number, but it was given {Values.Kind(operand)}.");
        }

        return -number;
    }

    /// <summary>Whether the left side of and / or is the value of the whole; <see cref="_value"/> is then that value.</summary>
    private static bool LeftDecides(LogicalExpr expression, object? left)
        => expression.Operator.Kind == TokenKind.Or ? Values.IsTruthy(left) : !Values.IsTruthy(left);

    private object? EvaluateLogical(LogicalExpr expression, Scope scope)
    {
        var left = Evaluate(expression.Left, scope);
        return LeftDecides(expression, left) ? left : Evaluate(expression.Right, scope);
    }

    private object? EvaluateBinary(BinaryExpr expression, Scope scope)
    {
        var left = Evaluate(expression.Left, scope);
        var right = Evaluate(expression.Right, scope);
        return ApplyBinary(expression.Operator, left, right);
    }

    private static object? ApplyBinary(Token operation, object? left, object? right)
    {
        switch (operation.Kind)
        {
            case TokenKind.Equal:
                return Values.AreEqual(left, right);
            case TokenKind.NotEqual:
                return !Values.AreEqual(left, right);
            case TokenKind.Plus when left is string || right is string:
                return Join(operation, Values.Text(left), Values.Text(right));
        }

        if (left is not double a || right is not double b)
        {
            var needs = operation.Kind == TokenKind.Plus ? "two numbers, or a string on at least one side" : "two numbers";
            throw Error(operation, $"'{operation.Text}' needs {needs}, but it was given {Values.Kind(left)} and {Values.Kind(right)}.");
        }

        return operation.Kind switch
        {
            TokenKind.Less => a < b,
            TokenKind.LessEqual => a <= b,
            TokenKind.Greater => a > b,
            TokenKind.GreaterEqual => a >= b,
            _ => Arithmetic(operation, a, b),
        };
    }

    private static string Join(Token operation, string left, string right)
    {
        if (left.Length + right.Length > MaxStringLength)
        {
            throw Error(operation, $"This string is getting too long: a string can have at most {MaxStringLength} characters.");
        }

        return left + right;
    }

    private static object Arithmetic(Token operation, double left, double right)
    {
        if (right == 0 && operation.Kind is TokenKind.Slash or TokenKind.Percent)
        {
            throw Error(operation, operation.Kind == TokenKind.Slash
                ? "Cannot divide by zero."
                : "Cannot take the remainder of a division by zero.");
        }

        var result = operation.Kind switch
        {
            TokenKind.Plus => left + right,
            TokenKind.Minus => left - right,
            TokenKind.Star => left * right,
            TokenKind.Slash => left / right,
            TokenKind.Percent => Remainder(left, right),
            _ => throw new InvalidOperationException($"The interpreter does not know the operator '{operation.Text}'."),
        };

        if (!double.IsFinite(result))
        {
            throw Error(operation, "The result is too large to be a number.");
        }

        return result;
    }

    /// <summary>The remainder with the sign of the right side: -7 % 3 is 2.</summary>
    private static double Remainder(double left, double right)
    {
        var remainder = left % right; // In C# it has the sign of the left side.
        return remainder != 0 && (remainder < 0) != (right < 0) ? remainder + right : remainder;
    }

    // ---- Calls ----

    /// <summary>
    /// Calls one of the player's functions or a builtin function with the values of the arguments; the result is in
    /// <see cref="_value"/>. The arguments are evaluated first, left to right, whatever the function turns out to
    /// accept. wait_month() pauses here (spec 024 W2) and gives null once the run goes on.
    /// </summary>
    private IEnumerable<object?> Invoke(CallExpr call, Scope scope)
    {
        var name = call.Name.Text;
        var functions = _context.Functions;
        functions.TryGetValue(name, out var definition);
        Builtin? builtin = null;
        if (definition is null && !builtins.TryGetValue(name, out builtin))
        {
            var hint = MemberHint(name) ?? DidYouMean(name, functions.Keys) ?? DidYouMean(name, builtins.Keys);
            throw Error(call.Name, $"There is no function named '{name}'.{hint}");
        }

        var arguments = new object?[call.Arguments.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            foreach (var pause in EvaluateSteps(call.Arguments[i], scope))
            {
                yield return pause;
            }

            arguments[i] = _value;
        }

        if (definition is not null)
        {
            foreach (var pause in Call(definition, call.Name, arguments, _context))
            {
                yield return pause;
            }

            yield break;
        }

        object? result;
        try
        {
            result = builtin!(arguments);
        }
        catch (BuiltinException problem)
        {
            throw Error(call.Name, problem.Message);
        }

        if (result is WaitRequest)
        {
            yield return result;
            result = null;
        }

        _value = result;
    }

    /// <summary>
    /// Runs the body of a function or method in a fresh scope whose parent is the top level of
    /// <paramref name="context"/>: main.ai's top-level variables for its functions, nothing for methods. The
    /// body never sees the variables of its caller. While it runs, it reaches what <paramref name="context"/> reaches.
    /// The value it returns is in <see cref="_value"/>.
    /// </summary>
    private IEnumerable<object?> Call(FunctionDefinition function, Token at, object?[] arguments, CodeContext context)
    {
        var parameters = function.Parameters;
        if (arguments.Length != parameters.Count)
        {
            throw WrongArgumentCount(at, function.Name.Text, parameters.Select(parameter => parameter.Text).ToList(), arguments.Length);
        }

        if (_callDepth >= MaxCallDepth)
        {
            throw Error(at, string.Create(
                CultureInfo.InvariantCulture,
                $"Too many function calls in progress at once: at most {MaxCallDepth} calls of functions and methods can wait for each other. Look for a function or method that keeps calling itself and never stops."));
        }

        // For a thread whose stack is too small even for the limit.
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw Error(at, CallsTooDeep);
        }

        var scope = new Scope(context.TopLevel);
        for (var i = 0; i < arguments.Length; i++)
        {
            scope.TryDeclare(parameters[i].Text, arguments[i]);
        }

        var callerContext = _context;
        var callerExpressionDepth = _expressionDepth;
        _context = context;
        _expressionDepth = 0;
        _callDepth++;

        foreach (var pause in ExecuteBlock(function.Body, scope))
        {
            yield return pause;
        }

        var value = _flow == Flow.Return ? _returnValue : null;
        _returnValue = null;

        _callDepth--;
        _expressionDepth = callerExpressionDepth;
        _context = callerContext;
        _value = value;
    }

    /// <summary>A call whose number of arguments does not match the parameters of the function or method.</summary>
    private static ScriptException WrongArgumentCount(Token at, string name, IReadOnlyList<string> parameters, int given)
    {
        var values = parameters.Count == 1 ? "1 value" : $"{parameters.Count} values";
        var listed = parameters.Count == 0 ? "" : $" ({string.Join(", ", parameters)})";
        return Error(at, $"'{name}' takes {values}{listed}, but it was given {given}.");
    }

    /// <summary>Spec 033 A5: "'set_zones' takes 1 value and then one or more zones (name, ...zones), but it was given 0."</summary>
    private static ScriptException WrongVariadicArgumentCount(Token at, string name, CityMethod method, int given)
    {
        var values = method.FixedCount == 1 ? "1 value" : $"{method.FixedCount} values";
        var rest = method.Parameters[^1][CityMethod.VariadicMark.Length..];
        return Error(at, $"'{name}' takes {values} and then one or more {rest} ({string.Join(", ", method.Parameters)}), but it was given {given}.");
    }

    /// <summary>
    /// Spec 050 G3: a wrong number of values given to a method taking an IndustryTier also lists the three tiers: "... but it
    /// was given 0. The first value is IndustryTier.BASIC, IndustryTier.INTERMEDIATE or IndustryTier.HIGH_TECH." Other
    /// methods keep their message as earlier specs wrote it.
    /// </summary>
    private static ScriptException WithOptions(ScriptException error, Token at, CityMethod method)
        => method.FirstArgumentEnum == BuiltinEnums.IndustryTier
            ? Error(at, $"{error.Message} The first value is {BuiltinEnums.Options(BuiltinEnums.IndustryTier)}.")
            : error;

    /// <summary>Spec 056 A3: "'build_school' takes 1 or 3 values (level, x?, z?), but it was given 2."</summary>
    private static ScriptException WrongOptionalArgumentCount(Token at, string name, CityMethod method, int given)
        => Error(at, $"'{name}' takes {method.RequiredCount} or {method.Parameters.Count} values ({string.Join(", ", method.Parameters)}), but it was given {given}.");

    // ---- Members ----

    /// <summary>The built-in module before the '.', when the running file imports one of that name. Null otherwise.</summary>
    private CityModule? ModuleBefore(Token target)
        => target.Kind == TokenKind.Name && _context.Modules.TryGetValue(target.Text, out var module) ? module : null;

    /// <summary>The class before the '.': 'this', or a class the running file imports.</summary>
    private ClassObject ClassBefore(Token target, Token member, Scope scope)
    {
        if (target.Kind == TokenKind.This)
        {
            return _context.Self ?? throw new InvalidOperationException("'this' outside a class should have been a Parse error.");
        }

        var name = target.Text;
        if (_context.Imports.TryGetValue(name, out var imported))
        {
            return imported;
        }

        if (scope.TryGet(name, out _))
        {
            throw Error(target, $"'{name}' is a variable, not a class. Only a class name or 'this' can come before a '.'.");
        }

        if (_context.Functions.ContainsKey(name) || builtins.ContainsKey(name))
        {
            throw Error(target, $"'{name}' is a function, not a class. Only a class name or 'this' can come before a '.'.");
        }

        // A class cannot import itself, so pointing to 'import' would lead nowhere.
        if (_context.Self?.Name == name)
        {
            throw Error(target, $"Inside {name}, its own members are written with 'this.' instead of '{name}.', like: this.{member.Text}");
        }

        if (CityModules.IsModule(name))
        {
            throw Error(target, $"'{name}' is a built-in module that this file does not import. To use it here, add this line at the top of the file: import {name}");
        }

        if (name + ProjectReader.Extension != ProjectReader.MainFile && projectFiles.Contains(name + ProjectReader.Extension))
        {
            throw Error(target, $"'{name}' is not imported in this file. To use it here, add this line at the top of the file: import {name}");
        }

        throw Error(target, $"There is no class named '{name}' here. A class is used after an import line at the top of the file, like: import {name}");
    }

    /// <summary>How the player writes the owner of a member: "this" inside its class, its name elsewhere.</summary>
    private static string Owner(Token target, ClassObject owner) => target.Kind == TokenKind.This ? "this" : owner.Name;

    /// <summary>Private members are reached only through 'this', from inside their own class.</summary>
    private static void CheckAccess(Token target, Token member, ClassObject owner, bool isPrivate)
    {
        if (isPrivate && target.Kind != TokenKind.This)
        {
            throw Error(member, $"'{member.Text}' is private in {owner.Name}: only the methods of {owner.Name} can reach it, as this.{member.Text}.");
        }
    }

    private static ScriptException NoMember(Token member, ClassObject owner)
        => Error(member, $"{owner.Name} has no member named '{member.Text}'. Attributes and methods are defined in the class, in {owner.Definition.Name.File}.");

    private object? GetMember(MemberExpr expression, Scope scope)
    {
        var (target, member) = (expression.Target, expression.Member);
        if (IsEnumBefore(target))
        {
            return EnumMember(target, member);
        }

        if (ModuleBefore(target) is { } module)
        {
            return GetModuleVariable(module, member);
        }

        var owner = ClassBefore(target, member, scope);
        var name = member.Text;
        if (owner.TryGetMethod(name, out var method))
        {
            CheckAccess(target, member, owner, method.IsPrivate);
            throw Error(member, $"'{name}' is a method, not a value. To call it, write: {Owner(target, owner)}.{name}(...)");
        }

        if (!owner.TryGetAttribute(name, out var attribute))
        {
            throw NoMember(member, owner);
        }

        CheckAccess(target, member, owner, attribute.IsPrivate);
        if (!owner.TryGetValue(name, out var value))
        {
            throw Error(member, $"'{name}' has no value yet: the attributes of {owner.Name} get their values top to bottom, and '{name}' comes later.");
        }

        return value;
    }

    /// <summary>
    /// Changes an attribute to <paramref name="value"/>, which the caller has already evaluated: the right-hand
    /// side runs first, and what it did stays even when the change is refused.
    /// </summary>
    private void SetMember(MemberExpr expression, object? value, Scope scope)
    {
        var (target, member) = (expression.Target, expression.Member);
        var name = member.Text;
        if (IsEnumBefore(target))
        {
            var fixedValue = EnumMember(target, member);
            throw Error(member, $"{fixedValue} cannot be changed: the members of a built-in enum are fixed.");
        }

        if (ModuleBefore(target) is { } module)
        {
            if (module.Methods.ContainsKey(name))
            {
                throw Error(member, $"'{name}' is a method, so it cannot be given a value.");
            }

            if (!module.Variables.ContainsKey(name))
            {
                throw NoModuleMember(member, module);
            }

            throw Error(member, $"'{name}' is read-only: a script cannot change the variables of {module.Name}. Its methods are how the city changes.");
        }

        var owner = ClassBefore(target, member, scope);
        if (owner.TryGetMethod(name, out var method))
        {
            CheckAccess(target, member, owner, method.IsPrivate);
            throw Error(member, $"'{name}' is a method, so it cannot be given a value. Only attributes can be changed.");
        }

        if (!owner.TryGetAttribute(name, out var attribute))
        {
            throw Error(member, $"{owner.Name} has no attribute named '{name}' to change. Attributes are created in the class with var, not from outside.");
        }

        CheckAccess(target, member, owner, attribute.IsPrivate);

        // During set-up an attribute exists from its var line on, for writing as for reading.
        if (!owner.TryGetValue(name, out _))
        {
            throw Error(member, $"'{name}' does not exist yet: the attributes of {owner.Name} are created top to bottom, and '{name}' comes later. It can be changed once its var line has run.");
        }

        owner.SetValue(name, value);
    }

    /// <summary>
    /// Calls a method; the result is in <see cref="_value"/>. The class and the member are checked first; then the
    /// arguments are evaluated, left to right; then their number is checked. The method runs with what its own class reaches.
    /// </summary>
    private IEnumerable<object?> CallMethod(MemberCallExpr call, Scope scope)
    {
        var (target, member) = (call.Target, call.Member);
        if (IsEnumBefore(target))
        {
            var option = EnumMember(target, member);
            throw Error(member, $"{option} cannot be called: it is a member of a built-in enum, used as a value without ().");
        }

        if (ModuleBefore(target) is { } module)
        {
            foreach (var pause in CallModuleMethod(module, member, call.Arguments, scope))
            {
                yield return pause;
            }

            yield break;
        }

        var owner = ClassBefore(target, member, scope);
        var name = member.Text;
        if (!owner.TryGetMethod(name, out var method))
        {
            if (owner.TryGetAttribute(name, out var attribute))
            {
                CheckAccess(target, member, owner, attribute.IsPrivate);
                throw Error(member, $"'{name}' is an attribute, not a method, so it cannot be called. To read it, write {Owner(target, owner)}.{name} without ().");
            }

            throw NoMember(member, owner);
        }

        CheckAccess(target, member, owner, method.IsPrivate);
        var arguments = new object?[call.Arguments.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            foreach (var pause in EvaluateSteps(call.Arguments[i], scope))
            {
                yield return pause;
            }

            arguments[i] = _value;
        }

        foreach (var pause in Call(method.Function, member, arguments, owner.Context))
        {
            yield return pause;
        }
    }

    // ---- Built-in enums ----

    /// <summary>Whether the name before the '.' is a built-in enum. Its name is reserved, so nothing else can hold it.</summary>
    private static bool IsEnumBefore(Token target) => target.Kind == TokenKind.Name && BuiltinEnums.IsEnum(target.Text);

    /// <summary>Enum.MEMBER as a value, or a Runtime error at the member that names every member of the enum.</summary>
    private static EnumValue EnumMember(Token target, Token member)
        => BuiltinEnums.Value(target.Text, member.Text)
            ?? throw Error(member, $"{target.Text} has no member named '{member.Text}'. Its members are: {BuiltinEnums.Options(target.Text)}. Upper and lower case matter.");

    // ---- Built-in city modules ----

    private CityState CurrentCity => City ?? throw new InvalidOperationException("The interpreter runs with no city.");

    private object? GetModuleVariable(CityModule module, Token member)
    {
        var name = member.Text;
        if (module.Variables.TryGetValue(name, out var read))
        {
            return read(CurrentCity);
        }

        if (module.Methods.ContainsKey(name))
        {
            throw Error(member, $"'{name}' is a method, not a value. To call it, write: {module.Name}.{name}(...)");
        }

        throw NoModuleMember(member, module);
    }

    /// <summary>
    /// Calls a method of a built-in module, in the order of a class's: the member is checked, the arguments are
    /// evaluated left to right, their number is checked, and then the method checks their values and acts on the city.
    /// </summary>
    private IEnumerable<object?> CallModuleMethod(CityModule module, Token member, IReadOnlyList<Expr> argumentExpressions, Scope scope)
    {
        var name = member.Text;
        if (!module.Methods.TryGetValue(name, out var method))
        {
            if (module.Variables.ContainsKey(name))
            {
                throw Error(member, $"'{name}' is a variable, not a method, so it cannot be called. To read it, write {module.Name}.{name} without ().");
            }

            throw NoModuleMember(member, module);
        }

        var arguments = new object?[argumentExpressions.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            foreach (var pause in EvaluateSteps(argumentExpressions[i], scope))
            {
                yield return pause;
            }

            arguments[i] = _value;
        }

        if (method.HasOptional)
        {
            if (arguments.Length != method.RequiredCount && arguments.Length != method.Parameters.Count)
            {
                throw WithOptions(WrongOptionalArgumentCount(member, name, method, arguments.Length), member, method);
            }
        }
        else if (method.IsVariadic ? arguments.Length < method.FixedCount : arguments.Length != method.Parameters.Count)
        {
            throw WithOptions(
                method.IsVariadic
                    ? WrongVariadicArgumentCount(member, name, method, arguments.Length)
                    : WrongArgumentCount(member, name, method.Parameters, arguments.Length),
                member,
                method);
        }

        try
        {
            _value = method.Run(CurrentCity, arguments);
        }
        catch (BuiltinException problem)
        {
            throw Error(member, problem.Message);
        }
    }

    private static ScriptException NoModuleMember(Token member, CityModule module)
    {
        var members = module.Info.Variables.Concat(module.Info.Methods.Select(method => method.Name + "()"));
        return Error(member, $"{module.Name} has no member named '{member.Text}'. Its members are: {string.Join(", ", members)}.");
    }

    // ---- Errors ----

    private static ScriptException Error(Token token, string message) => new(ScriptErrorKind.Runtime, message, token);

    /// <summary>Inside a class, a hint for a bare name that is one of the class's own members. Null otherwise.</summary>
    private string? MemberHint(string name)
    {
        var self = _context.Self;
        if (self is null || (!self.TryGetAttribute(name, out _) && !self.TryGetMethod(name, out _)))
        {
            return null;
        }

        return $" Inside a class, its own members are written with 'this.', like: this.{name}";
    }

    /// <summary>
    /// A hint for a name that is a known word written with other upper and lower case, like True for true.
    /// Null when it is not.
    /// </summary>
    private static string? DidYouMean(string name, IEnumerable<string> known)
    {
        var word = known.FirstOrDefault(word => string.Equals(word, name, StringComparison.OrdinalIgnoreCase));
        return word is null ? null : $" Did you mean '{word}'? Upper and lower case matter.";
    }
}
