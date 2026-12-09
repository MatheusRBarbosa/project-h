using System.Runtime.CompilerServices;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Parser;

// The grammar of the ai language.
//
//   main file  := import* ( function | runonce | statement )* EndOfFile   (function and runonce only at the top level)
//   runonce    := 'run_once' block                                      (at most once; spec 070)
//   class file := import* 'class' Name ':' Newline Indent member+ Dedent EndOfFile
//   import     := 'import' Name Newline
//   member     := ( 'public' | 'private' )? ( attribute | function )
//   attribute  := 'var' Name '=' expression Newline
//   function   := 'function' Name '(' ( Name ( ',' Name )* )? ')' block
//   statement  := var | assignment | if | while | for | return | expression Newline
//   return     := 'return' expression? Newline                (only inside a function's or method's body)
//   var        := 'var' Name '=' expression Newline
//   assignment := ( Name | member ) '=' expression Newline
//   if         := 'if' expression block ( 'elif' expression block )* ( 'else' block )?
//   while      := 'while' expression block
//   for        := 'for' Name 'in' call block                  (the call must be range(...))
//   block      := ':' Newline Indent statement+ Dedent
//
//   expression := or
//   or         := and ( 'or' and )*
//   and        := not ( 'and' not )*
//   not        := 'not' not | comparison
//   comparison := additive ( ( '==' | '!=' | '<' | '<=' | '>' | '>=' ) additive )?
//   additive   := term ( ( '+' | '-' ) term )*
//   term       := unary ( ( '*' | '/' | '%' ) unary )*
//   unary      := '-' unary | primary
//   primary    := Number | String | 'true' | 'false' | 'null' | Name | call | member | '(' expression ')'
//   call       := Name arguments
//   member     := ( Name | 'this' ) '.' Name arguments?        ('this' only in a class file; one '.' only)
//   arguments  := '(' ( expression ( ',' expression )* )? ')'

/// <summary>
/// Tokens of one file -> syntax tree, by recursive descent: one method per rule of the grammar above.
/// The first thing that does not fit stops the parse with a Parse error.
/// </summary>
internal sealed class ScriptParser
{
    /// <summary>
    /// How deep blocks, parentheses, calls, '-' and 'not' may sit inside each other. The parser calls itself
    /// once per level, so without a limit a long enough "((((" would end the game with a stack overflow.
    /// </summary>
    private const int MaxNesting = 100;

    private readonly IReadOnlyList<Token> _tokens;
    private readonly IReadOnlyCollection<string> _builtinNames;

    /// <summary>A class file: 'this' and member lines exist. In main.ai they do not.</summary>
    private readonly bool _isClassFile;

    /// <summary>The functions of main.ai, by name.</summary>
    private readonly Dictionary<string, FunctionDefinition> _functions = new(StringComparer.Ordinal);

    /// <summary>The members of the class of a class file, by name: no two may share one.</summary>
    private readonly Dictionary<string, Token> _members = new(StringComparer.Ordinal);

    /// <summary>The names this file imports. Nothing else in the file may have one of them.</summary>
    private readonly Dictionary<string, Token> _imports = new(StringComparer.Ordinal);

    private int _position;
    private int _nesting;
    private bool _inFunction;

    private ScriptParser(IReadOnlyList<Token> tokens, IReadOnlyCollection<string> builtinNames, bool isClassFile)
    {
        _tokens = tokens;
        _builtinNames = builtinNames;
        _isClassFile = isClassFile;
    }

    /// <summary>
    /// Parses main.ai, the plain script. The list must end with an EndOfFile token.
    /// <paramref name="builtinNames"/> are the functions the language provides, which the player's functions cannot be named.
    /// </summary>
    public static ScriptFile ParseMain(IReadOnlyList<Token> tokens, string file, IReadOnlyCollection<string> builtinNames)
        => new ScriptParser(tokens, builtinNames, isClassFile: false).ParseMainFile(file);

    /// <summary>Parses a class file, whose class must be named <paramref name="className"/>.</summary>
    public static ScriptFile ParseClass(IReadOnlyList<Token> tokens, string file, string className, IReadOnlyCollection<string> builtinNames)
        => new ScriptParser(tokens, builtinNames, isClassFile: true).ParseClassFile(file, className);

    private Token Current => _tokens[_position];

    // ---- Files ----

    private ScriptFile ParseMainFile(string file)
    {
        var imports = ParseImports();
        var statements = new List<Statement>();
        IReadOnlyList<Statement>? runOnce = null;
        Token? runOnceHeader = null;
        while (Current.Kind != TokenKind.EndOfFile)
        {
            if (Current.Kind == TokenKind.Function)
            {
                var function = ParseFunction(CheckFunctionName);
                _functions.Add(function.Name.Text, function);
            }
            else if (Current.Kind == TokenKind.RunOnce)
            {
                if (runOnceHeader is { } first)
                {
                    throw Error(Current, $"main.ai can have only one 'run_once:' block, and it has one already (line {first.Line}). Put these lines in that block.");
                }

                var header = Advance();
                runOnceHeader = header;
                runOnce = ParseBlock(header);
            }
            else
            {
                statements.Add(ParseStatement());
            }
        }

        return new ScriptFile(file, imports, statements, _functions, Class: null, runOnce);
    }

    private void CheckFunctionName(Token name)
    {
        if (_functions.TryGetValue(name.Text, out var existing))
        {
            throw Error(name, $"There is already a function named '{name.Text}' (line {existing.Start.Line}). Give this one another name.");
        }
    }

    private ScriptFile ParseClassFile(string file, string className)
    {
        var imports = ParseImports();
        if (Current.Kind != TokenKind.Class)
        {
            throw Error(Current, Current.Kind switch
            {
                TokenKind.EndOfFile when imports.Count == 0 => $"This file is empty. A class file holds one class, starting with the line: class {className}:",
                TokenKind.RunOnce => RunOnceOutOfPlace,
                _ => $"A class file holds only its import lines and then its class, starting with the line: class {className}:",
            });
        }

        var header = Advance();
        var name = ExpectName("after 'class'");
        if (name.Text != className)
        {
            throw Error(name, $"The class in {file} must be named '{className}' like its file, with the same upper and lower case, not '{name.Text}'.");
        }

        OpenBlock(header);
        var attributes = new List<AttributeDefinition>();
        var methods = new Dictionary<string, MethodDefinition>(StringComparer.Ordinal);
        while (Current.Kind != TokenKind.Dedent)
        {
            ParseMember(attributes, methods, className);
        }

        CloseBlock();
        if (Current.Kind != TokenKind.EndOfFile)
        {
            throw Error(Current, Current.Kind switch
            {
                TokenKind.IndentationError => Current.Text,
                TokenKind.Import => "'import' lines go at the top of the file, before the class.",
                TokenKind.RunOnce => RunOnceOutOfPlace,
                _ => $"Nothing can come after the class. A file holds one class, and every line of it is indented under 'class {className}:'.",
            });
        }

        return new ScriptFile(file, imports, [], new Dictionary<string, FunctionDefinition>(), new ClassDefinition(name, attributes, methods));
    }

    // ---- Imports ----

    /// <summary>The import lines at the top of a file. Returns the imported names, in order.</summary>
    private List<Token> ParseImports()
    {
        var imports = new List<Token>();
        while (Current.Kind == TokenKind.Import)
        {
            Advance();
            if (Current.Kind == TokenKind.Newline)
            {
                throw Error(Current, "Write the name of a class after 'import', like: import Traffic");
            }

            if (Current.Kind is TokenKind.String or TokenKind.Number)
            {
                throw Error(Current, "After 'import' comes the name of a class, without quotes, like: import Traffic");
            }

            var name = ExpectName("after 'import'");
            if (BuiltinEnums.IsEnum(name.Text))
            {
                throw Error(name, $"{name.Text} is a built-in enum and needs no import: {BuiltinEnums.Options(name.Text)} can be used in every file. Remove this line.");
            }

            switch (Current.Kind)
            {
                case TokenKind.Newline:
                    break;
                case TokenKind.Comma:
                    throw Error(Current, "Import one class per line: write 'import' again on the next line for the next class.");
                case TokenKind.Dot:
                    throw Error(Current, $"Import a class by its name, without '.ai' or anything after it, like: import {name.Text}");
                default:
                    throw Unexpected($"Expected the line to end after the name of the class, but found {Describe(Current)}.");
            }

            Advance();
            if (_imports.TryGetValue(name.Text, out var first))
            {
                throw Error(name, $"'{name.Text}' is imported already (line {first.Line}). Import each class once.");
            }

            _imports.Add(name.Text, name);
            imports.Add(name);
        }

        return imports;
    }

    /// <summary>
    /// A name the file imports cannot be given to anything else in that file, and the name of a built-in enum
    /// cannot be given to anything at all.
    /// </summary>
    private void CheckNotImported(Token name)
    {
        CheckNotEnum(name);
        if (_imports.ContainsKey(name.Text))
        {
            var what = CityModules.IsModule(name.Text) ? "a built-in module" : "a class";
            throw Error(name, $"'{name.Text}' is {what} this file imports, so nothing else in this file can be named '{name.Text}'. Choose another name.");
        }
    }

    /// <summary>The names of the built-in enums are reserved (spec 020 N4): TaxType. always means the enum.</summary>
    private static void CheckNotEnum(Token name)
    {
        if (BuiltinEnums.IsEnum(name.Text))
        {
            throw Error(name, $"'{name.Text}' is a built-in enum, so it cannot be used as a name. Choose another name.");
        }
    }

    // ---- Class members ----

    private void ParseMember(List<AttributeDefinition> attributes, Dictionary<string, MethodDefinition> methods, string className)
    {
        var modifier = Current.Kind is TokenKind.Public or TokenKind.Private ? Advance() : (Token?)null;
        var isPrivate = modifier?.Kind == TokenKind.Private;
        switch (Current.Kind)
        {
            case TokenKind.Var:
                attributes.Add(ParseAttribute(isPrivate, className));
                return;
            case TokenKind.Function:
                var method = ParseFunction(name => CheckMemberName(name, className));
                methods.Add(method.Name.Text, new MethodDefinition(method, isPrivate));
                return;
        }

        if (modifier is { } word)
        {
            throw Error(Current, $"'{word.Text}' goes right before 'var' or 'function', once, like: {word.Text} var count = 0");
        }

        throw Current.Kind switch
        {
            TokenKind.Indent => Error(Current, "This line is indented too far: no block starts here. Only the lines right under a line that ends with ':' are indented further."),
            TokenKind.IndentationError => Error(Current, Current.Text),
            TokenKind.Import => Error(Current, "'import' lines go at the top of the file, before the class."),
            TokenKind.RunOnce => Error(Current, RunOnceOutOfPlace),
            _ => Error(Current, "A class holds only attributes (var name = value) and methods (function name():). Code that runs on its own goes in a method, or in main.ai."),
        };
    }

    private AttributeDefinition ParseAttribute(bool isPrivate, string className)
    {
        Advance(); // var
        var name = ExpectName("after 'var'");
        CheckMemberName(name, className);
        if (Current.Kind != TokenKind.Assign)
        {
            throw Unexpected($"An attribute needs a first value. Write: var {name.Text} = ...");
        }

        Advance();
        var value = ParseExpression();
        ExpectEndOfLine();
        return new AttributeDefinition(name, isPrivate, value);
    }

    private void CheckMemberName(Token name, string className)
    {
        if (_builtinNames.Contains(name.Text))
        {
            throw Error(name, $"'{name.Text}' is a function of the ai language already. Give this member another name.");
        }

        CheckNotImported(name);
        if (!_members.TryAdd(name.Text, name))
        {
            throw Error(name, $"{className} already has a member named '{name.Text}' (line {_members[name.Text].Line}). Every attribute and method needs its own name.");
        }
    }

    // ---- Functions and methods ----

    /// <summary>A function of main.ai or a method of a class. <paramref name="checkName"/> refuses a name already taken.</summary>
    private FunctionDefinition ParseFunction(Action<Token> checkName)
    {
        var start = Advance();
        var name = ExpectName("after 'function'");
        if (_builtinNames.Contains(name.Text))
        {
            throw Error(name, $"'{name.Text}' is a function of the ai language already. Give your function another name.");
        }

        CheckNotImported(name);
        checkName(name);
        if (Current.Kind != TokenKind.LeftParen)
        {
            throw Unexpected($"Expected '(' after the name of the function, like: function {name.Text}(a, b):");
        }

        Advance();
        var parameters = new List<Token>();
        var parameterNames = new HashSet<string>(StringComparer.Ordinal);
        if (Current.Kind != TokenKind.RightParen)
        {
            while (true)
            {
                var parameter = ExpectName($"for a value of '{name.Text}'");
                CheckNotImported(parameter);
                if (!parameterNames.Add(parameter.Text))
                {
                    throw Error(parameter, $"'{name.Text}' already has a value named '{parameter.Text}'. Every value needs its own name.");
                }

                parameters.Add(parameter);
                if (Current.Kind != TokenKind.Comma)
                {
                    break;
                }

                Advance();
            }
        }

        if (Current.Kind != TokenKind.RightParen)
        {
            throw Unexpected($"Expected ',' or ')' after a value name of '{name.Text}', but found {Describe(Current)}.");
        }

        Advance();
        _inFunction = true;
        var body = ParseBlock(start);
        _inFunction = false;
        return new FunctionDefinition(start, name, parameters, body);
    }

    // ---- Statements ----

    private Statement ParseStatement()
    {
        var start = Current;
        switch (start.Kind)
        {
            case TokenKind.Function:
                throw Error(start, _inFunction
                    ? "A function cannot be defined inside another function. Define it at the top level, with no indentation."
                    : "A function can only be defined at the top level, with no indentation, not inside a block.");
            case TokenKind.Return when !_inFunction:
                throw Error(start, "'return' can only be used inside a function.");
            case TokenKind.Return:
                return ParseReturn();
            case TokenKind.Var:
                return ParseVar();
            case TokenKind.If:
                return ParseIf();
            case TokenKind.While:
                return ParseWhile();
            case TokenKind.For:
                return ParseFor();
            case TokenKind.Name when Peek(1).Kind == TokenKind.Assign:
                return ParseAssignment();

            case TokenKind.Elif or TokenKind.Else:
                throw Error(start, $"'{start.Text}' has no 'if' to go with. It comes right after the block of an 'if', at the same indentation as that 'if'.");
            case TokenKind.Indent:
                throw Error(start, "This line is indented too far: no block starts here. Only the lines right under a line that ends with ':' are indented further.");
            case TokenKind.IndentationError:
                throw Error(start, start.Text);
            case TokenKind.Class:
                throw Error(start, ClassOutOfPlace);
            case TokenKind.Import:
                throw Error(start, ImportOutOfPlace);
            case TokenKind.RunOnce:
                throw Error(start, _isClassFile ? RunOnceOutOfPlace : "'run_once:' can only start a line at the top level of main.ai, with no indentation, not inside a block or a function.");
            case TokenKind.Public or TokenKind.Private:
                throw Error(start, ModifierOutOfPlace(start));

            default:
                return ParseExpressionStatement();
        }
    }

    /// <summary>
    /// A line that is only an expression, usually a call such as print(...), or a change of a member:
    /// Traffic.speed = 3, this.count = 0.
    /// </summary>
    private Statement ParseExpressionStatement()
    {
        var start = Current;
        RejectShortAssignment();

        var expression = ParseExpression();
        if (expression is MemberExpr member && Current.Kind == TokenKind.Assign)
        {
            Advance();
            var value = ParseExpression();
            ExpectEndOfLine();
            return new MemberAssignStatement(start, member, value);
        }

        if (Current.Kind != TokenKind.Newline)
        {
            throw Unexpected(expression is NameExpr
                ? $"'{start.Text}' followed by {Describe(Current)} is not something the ai language understands. To call a function, write its values in parentheses: {start.Text}(...)"
                : $"Expected the line to end here, but found {Describe(Current)}.");
        }

        Advance();
        return new ExpressionStatement(start, expression);
    }

    /// <summary>"x += 1" and "x++" are not part of the language: say so, and what to write instead.</summary>
    private void RejectShortAssignment()
    {
        var (name, operation, next) = (Current, Peek(1), Peek(2));
        if (name.Kind != TokenKind.Name || !IsArithmetic(operation.Kind))
        {
            return;
        }

        if (next.Kind == TokenKind.Assign)
        {
            throw Error(operation, $"'{operation.Text}=' is not part of the ai language. Write: {name.Text} = {name.Text} {operation.Text} ...");
        }

        var doubled = operation.Kind is TokenKind.Plus or TokenKind.Minus && next.Kind == operation.Kind;
        if (doubled && Peek(3).Kind == TokenKind.Newline)
        {
            throw Error(operation, $"'{operation.Text}{operation.Text}' is not part of the ai language. Write: {name.Text} = {name.Text} {operation.Text} 1");
        }
    }

    private ReturnStatement ParseReturn()
    {
        var start = Advance();
        if (Current.Kind == TokenKind.Newline)
        {
            Advance();
            return new ReturnStatement(start, Value: null);
        }

        var value = ParseExpression();
        ExpectEndOfLine();
        return new ReturnStatement(start, value);
    }

    private VarStatement ParseVar()
    {
        var start = Advance();
        var name = ExpectName("after 'var'");
        CheckNotImported(name);
        if (Current.Kind != TokenKind.Assign)
        {
            throw Unexpected($"A new variable needs a first value. Write: var {name.Text} = ...");
        }

        Advance();
        var value = ParseExpression();
        ExpectEndOfLine();
        return new VarStatement(start, name, value);
    }

    private AssignStatement ParseAssignment()
    {
        var name = Advance();
        if (BuiltinEnums.IsEnum(name.Text))
        {
            throw Error(name, $"'{name.Text}' is a built-in enum, so it cannot be given a value. Its members are fixed: {BuiltinEnums.Options(name.Text)}.");
        }

        Advance(); // =
        var value = ParseExpression();
        ExpectEndOfLine();
        return new AssignStatement(name, name, value);
    }

    private IfStatement ParseIf()
    {
        var start = Current;
        var branches = new List<IfBranch>();
        IReadOnlyList<Statement>? elseBody = null;

        // The first time around Current is the 'if'; after that, each 'elif' that follows a block.
        do
        {
            var keyword = Advance();
            var condition = ParseCondition(keyword);
            branches.Add(new IfBranch(keyword, condition, ParseBlock(keyword)));
        }
        while (Current.Kind == TokenKind.Elif);

        if (Current.Kind == TokenKind.Else)
        {
            var keyword = Advance();
            if (Current.Kind == TokenKind.If)
            {
                throw Error(keyword, "'else if' is written 'elif' in the ai language.");
            }

            elseBody = ParseBlock(keyword);
        }

        return new IfStatement(start, branches, elseBody);
    }

    private WhileStatement ParseWhile()
    {
        var start = Advance();
        var condition = ParseCondition(start);
        return new WhileStatement(start, condition, ParseBlock(start));
    }

    private ForStatement ParseFor()
    {
        var start = Advance();
        var variable = ExpectName("after 'for'");
        CheckNotImported(variable);
        var example = $"for {variable.Text} in range(10):";
        if (Current.Kind != TokenKind.In)
        {
            throw Unexpected($"Expected 'in' after the name, like: {example}");
        }

        Advance();
        if (Current is not { Kind: TokenKind.Name, Text: "range" } || Peek(1).Kind != TokenKind.LeftParen)
        {
            throw Unexpected($"After 'in' comes range(...), like: {example}");
        }

        var range = ParseCall();
        return new ForStatement(start, variable, range, ParseBlock(start));
    }

    /// <summary>The condition of an 'if', 'elif' or 'while' line.</summary>
    private Expr ParseCondition(Token keyword)
    {
        if (Current.Kind == TokenKind.Colon)
        {
            throw Error(Current, $"'{keyword.Text}' needs a condition before the ':', like: {keyword.Text} count < 10:");
        }

        return ParseExpression();
    }

    /// <summary>The ':' that ends a header line, and the indented lines under it.</summary>
    private IReadOnlyList<Statement> ParseBlock(Token header)
    {
        OpenBlock(header);
        var statements = new List<Statement>();
        while (Current.Kind != TokenKind.Dedent)
        {
            statements.Add(ParseStatement());
        }

        CloseBlock();
        return statements;
    }

    /// <summary>The ':' that ends a header line, its end of line, and the indentation of the first line under it.</summary>
    private void OpenBlock(Token header)
    {
        if (Current.Kind != TokenKind.Colon)
        {
            throw Unexpected($"Expected ':' at the end of the '{header.Text}' line, but found {Describe(Current)}.");
        }

        Advance();
        if (Current.Kind != TokenKind.Newline)
        {
            throw Unexpected($"Nothing can follow the ':' of the '{header.Text}' line. Put the block on the next lines, indented.");
        }

        Advance();
        if (Current.Kind == TokenKind.IndentationError)
        {
            throw Error(Current, Current.Text);
        }

        if (Current.Kind != TokenKind.Indent)
        {
            throw Error(header, $"'{header.Text}' needs a block: at least one line under it, indented further than the '{header.Text}' line.");
        }

        Enter(Current);
        Advance();
    }

    /// <summary>The end of a block opened by <see cref="OpenBlock"/>: Current is its Dedent.</summary>
    private void CloseBlock()
    {
        Advance();
        Leave();
    }

    private void ExpectEndOfLine()
    {
        if (Current.Kind != TokenKind.Newline)
        {
            throw Unexpected($"Expected the line to end here, but found {Describe(Current)}.");
        }

        Advance();
    }

    private Token ExpectName(string where)
    {
        var token = Current;
        if (token.Kind == TokenKind.Name)
        {
            return Advance();
        }

        if (IsNotSupportedYet(token.Kind))
        {
            throw Error(token, $"'{token.Text}' is a reserved word (it is not supported yet), so it cannot be used as a name.");
        }

        if (Keywords.Contains(token.Kind))
        {
            throw Error(token, $"'{token.Text}' is a keyword of the ai language, so it cannot be used as a name.");
        }

        throw Error(token, $"Expected a name {where}, but found {Describe(token)}.");
    }

    // ---- Expressions, lowest precedence first ----

    private Expr ParseExpression() => ParseOr();

    private Expr ParseOr()
    {
        var left = ParseAnd();
        while (Current.Kind == TokenKind.Or)
        {
            var operation = Advance();
            left = new LogicalExpr(left, operation, ParseAnd());
        }

        return left;
    }

    private Expr ParseAnd()
    {
        var left = ParseNot();
        while (Current.Kind == TokenKind.And)
        {
            var operation = Advance();
            left = new LogicalExpr(left, operation, ParseNot());
        }

        return left;
    }

    private Expr ParseNot()
    {
        if (Current.Kind != TokenKind.Not)
        {
            return ParseComparison();
        }

        var operation = Advance();
        Enter(operation);
        var operand = ParseNot();
        Leave();
        return new UnaryExpr(operation, operand);
    }

    private Expr ParseComparison()
    {
        var left = ParseAdditive();
        if (!IsComparison(Current.Kind))
        {
            return left;
        }

        var operation = Advance();
        var right = ParseAdditive();
        if (IsComparison(Current.Kind))
        {
            throw Error(Current, "Comparisons cannot be chained. Join them with 'and', like: 1 < x and x < 5");
        }

        return new BinaryExpr(left, operation, right);
    }

    private Expr ParseAdditive()
    {
        var left = ParseTerm();
        while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            var operation = Advance();
            left = new BinaryExpr(left, operation, ParseTerm());
        }

        return left;
    }

    private Expr ParseTerm()
    {
        var left = ParseUnary();
        while (Current.Kind is TokenKind.Star or TokenKind.Slash or TokenKind.Percent)
        {
            var operation = Advance();
            left = new BinaryExpr(left, operation, ParseUnary());
        }

        return left;
    }

    private Expr ParseUnary()
    {
        if (Current.Kind != TokenKind.Minus)
        {
            return ParsePrimary();
        }

        var operation = Advance();
        Enter(operation);
        var operand = ParseUnary();
        Leave();
        return new UnaryExpr(operation, operand);
    }

    /// <summary>A value, which nothing can follow with a '.': only a class name or 'this' comes before a '.', once.</summary>
    private Expr ParsePrimary()
    {
        var value = ParseValue();
        if (Current.Kind == TokenKind.Dot)
        {
            throw Error(Current, "Only a class name or 'this' can come before a '.', with one member after it, like Traffic.speed or this.speed.");
        }

        return value;
    }

    private Expr ParseValue()
    {
        var token = Current;
        switch (token.Kind)
        {
            case TokenKind.Number or TokenKind.String:
                return new LiteralExpr(Advance(), token.Value);
            case TokenKind.True:
                return new LiteralExpr(Advance(), true);
            case TokenKind.False:
                return new LiteralExpr(Advance(), false);
            case TokenKind.Null:
                return new LiteralExpr(Advance(), null);
            case TokenKind.Name when Peek(1).Kind == TokenKind.Dot:
                return ParseMember();
            case TokenKind.Name:
                return Peek(1).Kind == TokenKind.LeftParen ? ParseCall() : new NameExpr(Advance());

            case TokenKind.This when !_isClassFile:
                throw Error(token, "'this' only exists inside a class, in its methods and attribute values.");
            case TokenKind.This when Peek(1).Kind != TokenKind.Dot:
                throw Error(token, "'this' is always followed by '.' and the name of a member of the class, like: this.speed");
            case TokenKind.This:
                return ParseMember();

            case TokenKind.LeftParen:
                Advance();
                Enter(token);
                var inner = ParseExpression();
                if (Current.Kind != TokenKind.RightParen)
                {
                    throw Unexpected($"Expected ')' to close the '(', but found {Describe(Current)}.");
                }

                Advance();
                Leave();
                return inner;

            default:
                throw Unexpected($"Expected a value here, but found {Describe(token)}.");
        }
    }

    /// <summary>Name.member, this.member, and the same with (arguments). Current is the name or 'this'.</summary>
    private Expr ParseMember()
    {
        var target = Advance();
        Advance(); // .
        if (Current.Kind != TokenKind.Name)
        {
            throw Error(Current, $"Expected the name of a member after '{target.Text}.', like: {target.Text}.speed, but found {Describe(Current)}.");
        }

        var member = Advance();
        return Current.Kind == TokenKind.LeftParen
            ? new MemberCallExpr(target, member, ParseArguments(member))
            : new MemberExpr(target, member);
    }

    private CallExpr ParseCall()
    {
        var name = Advance();
        return new CallExpr(name, ParseArguments(name));
    }

    /// <summary>'(' values ')' after the name of a function or method. Current is the '('.</summary>
    private List<Expr> ParseArguments(Token name)
    {
        var open = Advance(); // (
        Enter(open);

        var arguments = new List<Expr>();
        if (Current.Kind != TokenKind.RightParen)
        {
            arguments.Add(ParseExpression());
            while (Current.Kind == TokenKind.Comma)
            {
                Advance();
                arguments.Add(ParseExpression());
            }
        }

        if (Current.Kind != TokenKind.RightParen)
        {
            throw Unexpected($"Expected ',' or ')' after a value given to '{name.Text}', but found {Describe(Current)}.");
        }

        Advance();
        Leave();
        return arguments;
    }

    private static bool IsComparison(TokenKind kind) => kind
        is TokenKind.Equal or TokenKind.NotEqual
        or TokenKind.Less or TokenKind.LessEqual or TokenKind.Greater or TokenKind.GreaterEqual;

    private static bool IsArithmetic(TokenKind kind) => kind
        is TokenKind.Plus or TokenKind.Minus or TokenKind.Star or TokenKind.Slash or TokenKind.Percent;

    /// <summary>The reserved words. Remove one from here when the parser learns it.</summary>
    private static bool IsNotSupportedYet(TokenKind kind) => kind
        is TokenKind.Break or TokenKind.Continue;

    // ---- Tokens ----

    /// <summary>The token <paramref name="offset"/> places after the current one; the EndOfFile token past the end.</summary>
    private Token Peek(int offset) => _tokens[Math.Min(_position + offset, _tokens.Count - 1)];

    /// <summary>Moves to the next token and returns the one that was current. Never moves past EndOfFile.</summary>
    private Token Advance()
    {
        var token = Current;
        if (_position < _tokens.Count - 1)
        {
            _position++;
        }

        return token;
    }

    /// <summary>
    /// One level deeper. The limit is the same on every computer; the stack check is there for a thread
    /// whose stack is too small even for that.
    /// </summary>
    private void Enter(Token token)
    {
        _nesting++;
        if (_nesting > MaxNesting || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw Error(token, "Too many things are inside each other here. Split this into smaller steps.");
        }
    }

    private void Leave() => _nesting--;

    // ---- Errors ----

    private const string ClassOutOfPlace =
        "'class' can only start a class file: every class lives in a file of its own, named after it, like class Traffic: in Traffic.ai.";

    private const string RunOnceOutOfPlace =
        "'run_once:' can only be used in main.ai, at the top level with no indentation. A class file holds only its import lines and its class.";

    private const string ImportOutOfPlace =
        "'import' lines go at the top of the file, before everything else, like: import Traffic";

    private static string ModifierOutOfPlace(Token word)
        => $"'{word.Text}' can only start an attribute or method line of a class, like: {word.Text} var count = 0. It cannot be used outside a class or inside a method.";

    private static ScriptException Error(Token token, string message) => new(ScriptErrorKind.Parse, message, token);

    /// <summary>
    /// The error for the current token, which does not fit where it is. <paramref name="message"/> says what
    /// was expected; some tokens have a more useful message of their own, wherever they turn up.
    /// </summary>
    private ScriptException Unexpected(string message)
    {
        var token = Current;
        if (IsNotSupportedYet(token.Kind))
        {
            return Error(token, $"'{token.Text}' is not supported yet.");
        }

        return token.Kind switch
        {
            TokenKind.Function => Error(token, "'function' can only start a line at the top level, to define a function, like: function name(a, b):"),
            TokenKind.Return => Error(token, "'return' can only start a line inside a function, like: return a + b"),
            TokenKind.Assign => Error(token, "'=' gives a value to a variable and cannot be used here. To compare two values, write '=='."),
            TokenKind.Class => Error(token, ClassOutOfPlace),
            TokenKind.Import => Error(token, ImportOutOfPlace),
            TokenKind.Public or TokenKind.Private => Error(token, ModifierOutOfPlace(token)),
            _ => Error(token, message),
        };
    }

    private static string Describe(Token token) => token.Kind switch
    {
        TokenKind.Newline => "the end of the line",
        TokenKind.EndOfFile => "the end of the file",
        TokenKind.Indent or TokenKind.Dedent or TokenKind.IndentationError => "a change of indentation",
        TokenKind.Number => $"the number {token.Text}",
        TokenKind.String => "a string",
        TokenKind.Name => $"the name '{token.Text}'",
        _ => $"'{token.Text}'",
    };
}
