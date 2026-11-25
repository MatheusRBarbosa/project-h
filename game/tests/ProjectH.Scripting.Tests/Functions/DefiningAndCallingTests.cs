namespace ProjectH.Scripting.Tests;

/// <summary>Spec 004 (functions), "Defining and calling": AC-1 to AC-9.</summary>
public class FunctionsDefiningAndCallingTests
{
    [Fact]
    public void AC1_define_and_call()
    {
        var source = Script.Listing(
            "function greet(name):",
            """    print("Hello, " + name + "!")""",
            """greet("Ana")""",
            """greet("Rui")""");

        Script.Run(source).ShouldSucceedPrinting("Hello, Ana!", "Hello, Rui!");
    }

    [Fact]
    public void AC2_a_definition_runs_nothing()
    {
        var source = Script.Listing(
            """print("start")""",
            "function noisy():",
            """    print("inside")""",
            """print("end")""");

        Script.Run(source).ShouldSucceedPrinting("start", "end");
    }

    [Fact]
    public void AC3_return_values_are_used_in_expressions()
    {
        var source = Script.Listing(
            "function add(a, b):",
            "    return a + b",
            "function zero():",
            "    return 0",
            "var total = add(2, 3) * 2",
            """print(total, add("a", 1), zero())""",
            "print(add(add(1, 2), add(3, 4)))",
            "if add(1, 1) == 2:",
            """    print("two")""");

        Script.Run(source).ShouldSucceedPrinting("10 a1 0", "10", "two");
    }

    [Fact]
    public void AC4_no_return_or_return_alone_gives_null()
    {
        var source = Script.Listing(
            "function nothing():",
            "    var x = 1",
            "function early(n):",
            "    if n > 0:",
            "        return",
            """    print("not positive")""",
            "print(nothing(), early(5))",
            "print(early(0))");

        Script.Run(source).ShouldSucceedPrinting("null null", "not positive", "null");
    }

    [Fact]
    public void AC5_return_ends_the_call_from_inside_loops()
    {
        var source = Script.Listing(
            "function first_even_from(start):",
            "    var n = start",
            "    while true:",
            "        if n % 2 == 0:",
            "            return n",
            "        n = n + 1",
            "function find(limit):",
            "    for i in range(limit):",
            "        if i * i > 10:",
            "            return i",
            "    return -1",
            "print(first_even_from(7), find(10), find(3))");

        Script.Run(source).ShouldSucceedPrinting("8 4 -1");
    }

    [Fact]
    public void AC6_lines_after_return_never_run()
    {
        var source = Script.Listing(
            "function f():",
            "    return 1",
            """    print("never")""",
            "print(f())");

        Script.Run(source).ShouldSucceedPrinting("1");
    }

    [Fact]
    public void AC7_definition_order_does_not_matter()
    {
        var source = Script.Listing(
            "print(double(4))",
            "function double(n):",
            "    return twice(n)",
            "function twice(n):",
            "    return n * 2");

        Script.Run(source).ShouldSucceedPrinting("8");
    }

    [Fact]
    public void AC8_no_parameters_a_call_on_its_own_line_and_a_call_in_a_for_header()
    {
        var source = Script.Listing(
            "function answer():",
            "    return 42",
            "function count():",
            "    return 3",
            "answer()",
            "print(answer())",
            "for i in range(count()):",
            "    print(i)");

        Script.Run(source).ShouldSucceedPrinting("42", "0", "1", "2");
    }

    [Fact]
    public void AC9_arguments_are_evaluated_once_left_to_right_before_the_body()
    {
        var source = Script.Listing(
            "function show(label, value):",
            "    print(label)",
            "    return value",
            "function pair(a, b):",
            """    print("body")""",
            "    return a + b",
            """print(pair(show("first", 1), show("second", 2)))""");

        Script.Run(source).ShouldSucceedPrinting("first", "second", "body", "3");
    }
}
