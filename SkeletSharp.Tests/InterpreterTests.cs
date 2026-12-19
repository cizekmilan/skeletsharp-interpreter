using System.Numerics;
using System.Globalization;

namespace SkeletSharp.Tests;

public class InterpreterTests
{
    [Fact]
    public void Execute_RunsAdditionProgram()
    {
        const string source = """
            input x
            input y

            result = x
            auxy = y

            while auxy <> 0 do
              incr result
              decr auxy
            end

            output result
            """;

        string output = ExecuteWithConsole(source, "2", "3");

        Assert.Contains("result: 5", output);
    }

    [Fact]
    public void Execute_RunsClearPreprocessorCommand()
    {
        const string source = "clear x\noutput x";

        string output = ExecuteWithConsole(source);

        Assert.Contains("x: 0", output);
    }

    [Fact]
    public void Execute_AssignmentDoesNotOverwriteUserAuxVariable()
    {
        const string source = "input aux\ninput y\nx = y\noutput aux\noutput x";

        string output = ExecuteWithConsole(source, "7", "3");

        Assert.Contains("aux: 7", output);
        Assert.Contains("x: 3", output);
    }

    [Fact]
    public void Execute_SelfAssignmentPreservesVariableValue()
    {
        const string source = "input x\nx = x\noutput x";

        string output = ExecuteWithConsole(source, "7");

        Assert.Contains("x: 7", output);
    }

    [Fact]
    public void Execute_ListsVariablesSortedByName()
    {
        const string source = "incr b\nincr a";

        Interpreter interpreter = new Interpreter(source, displayComments: false);

        interpreter.Execute();

        string[] lines = interpreter.ListAllVariables()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("a", lines[0].Split(':')[0]);
        Assert.Equal("b", lines[1].Split(':')[0]);
    }

    [Fact]
    public void Execute_ThrowsReadableErrorForEndWithoutWhile()
    {
        Interpreter interpreter = new Interpreter("end", displayComments: false);

        SkeletonSyntaxException exception = Assert.Throws<SkeletonSyntaxException>(() => interpreter.Execute());

        Assert.Contains("Unexpected end without matching while", exception.Message);
        Assert.Contains("column", exception.Message);
        Assert.Equal(1, exception.Line);
        Assert.Equal(1, exception.Column);
    }

    [Fact]
    public void Execute_ThrowsReadableErrorForWhileWithoutEnd()
    {
        const string source = "while x <> 0 do\n  decr x";

        Interpreter interpreter = new Interpreter(source, displayComments: false);

        SkeletonSyntaxException exception = Assert.Throws<SkeletonSyntaxException>(() => interpreter.Execute());

        Assert.Contains("While loop does not have matching end", exception.Message);
    }

    [Fact]
    public void GetVariable_ThrowsRuntimeExceptionForUnknownVariable()
    {
        Interpreter interpreter = new Interpreter(string.Empty, displayComments: false);

        SkeletonRuntimeException exception = Assert.Throws<SkeletonRuntimeException>(() => interpreter.GetVariable("missing"));

        Assert.Contains("missing", exception.Message);
    }

    [Theory]
    [InlineData("addition", "2\n3", 5)]
    [InlineData("monus", "2\n5", 0)]
    [InlineData("multiplication", "3\n4", 12)]
    [InlineData("equality", "5\n5", 1)]
    [InlineData("equality", "1\n4", 0)]
    [InlineData("less_than", "2\n6", 1)]
    [InlineData("less_than", "3\n3", 0)]
    [InlineData("less_than", "5\n2", 0)]
    [InlineData("less_or_equal", "3\n3", 1)]
    [InlineData("is_zero", "0", 1)]
    [InlineData("exponentiation", "2\n3", 8)]
    [InlineData("factorial", "0", 1)]
    [InlineData("factorial", "4", 24)]
    [InlineData("integer_division", "7\n3", 2)]
    [InlineData("modulo", "7\n3", 1)]
    public void Execute_RunsExample(string example, string input, int expected)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "examples", example + ".skl");
        string output = ExecuteWithConsole(File.ReadAllText(path), input);
        Assert.EndsWith($"result: {expected}{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("while x <> 0 do extra\nend", 1, 17)]
    [InlineData("while x <> 0 do\nend extra", 2, 5)]
    [InlineData("while x <> 0 do\n  incr 1\nend", 2, 8)]
    [InlineData("while x <> 0 do\n  while y <> 0\n  end\nend", 2, 15)]
    public void Execute_ValidatesSkippedLoops(string source, int line, int column)
    {
        var interpreter = new Interpreter(source, false);
        interpreter.SetVariable("x", new RuntimeValue(0));
        var error = Assert.Throws<SkeletonSyntaxException>(interpreter.Execute);
        Assert.Equal((line, column), (error.Line, error.Column));
    }

    [Fact]
    public void Execute_IncrementsPastUInt32MaxValueAndKeepsZeroAtLowerBound()
    {
        var interpreter = new Interpreter("incr high\ndecr low", false);
        interpreter.SetVariable("high", new RuntimeValue(uint.MaxValue));
        interpreter.SetVariable("low", new RuntimeValue(0));
        interpreter.Execute();
        Assert.Equal(BigInteger.One << 32, interpreter.GetVariable("high").IntegerValue);
        Assert.Equal(BigInteger.Zero, interpreter.GetVariable("low").IntegerValue);
    }

    [Fact]
    public void Execute_HandlesMultipleOperandsAndUnicodeMacros()
    {
        const string source = "input a b\nCLEAR součet\nsoučet = a\nincr součet b\noutput součet b";
        string output = ExecuteWithConsole(source, "2", "3");
        Assert.Equal("a: b: součet: 3\nb: 4\n", output.ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("4294967296", "4294967297")]
    [InlineData("18446744073709551615", "18446744073709551616")]
    [InlineData("9999999999999999999999999999999999999999", "10000000000000000000000000000000000000000")]
    public void Execute_RoundTripsLargeValues(string input, string incremented)
    {
        string output = ExecuteWithConsole("input x\nincr x\noutput x\ndecr x\noutput x", input);
        Assert.Equal($"x: x: {incremented}\nx: {input}\n", output.ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-18446744073709551616")]
    [InlineData("text")]
    [InlineData("")]
    public void Execute_RejectsInvalidOrMissingInput(string input)
    {
        var error = Assert.Throws<SkeletonRuntimeException>(() => ExecuteWithConsole("input x", input));
        Assert.Contains("'x'", error.Message);
        Assert.Contains("line: 1, column: 7", error.Message);
    }

    [Fact]
    public void Execute_ValidatesBeforeChangingVariables()
    {
        var interpreter = new Interpreter("incr x\nend", false);
        interpreter.SetVariable("x", new RuntimeValue(1));
        Assert.Throws<SkeletonSyntaxException>(interpreter.Execute);
        Assert.Equal(BigInteger.One, interpreter.GetVariable("x").IntegerValue);
    }

    [Fact]
    public void Execute_RejectsOutputOfUnknownVariable()
    {
        var error = Assert.Throws<SkeletonRuntimeException>(() => ExecuteWithConsole("output missing"));
        Assert.Contains("missing", error.Message);
        Assert.Contains("line: 1, column: 8", error.Message);
    }

    private static string ExecuteWithConsole(string source, params string[] inputLines)
    {
        TextReader originalIn = Console.In;
        TextWriter originalOut = Console.Out;

        using StringReader input = new StringReader(string.Join(Environment.NewLine, inputLines));
        using StringWriter output = new StringWriter(CultureInfo.InvariantCulture);

        try
        {
            Console.SetIn(input);
            Console.SetOut(output);

            Interpreter interpreter = new Interpreter(source, displayComments: false);
            interpreter.Execute();

            return output.ToString();
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
        }
    }
}
