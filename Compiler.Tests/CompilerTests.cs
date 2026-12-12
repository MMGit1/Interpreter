using Compiler.CodeGeneration;
using Compiler.Composition;
using Compiler.Lexing;
using VirtualMachine.Contexts;
using VirtualMachine.Parsers;
using VirtualMachine.Parsers.Results;
using Machine = VirtualMachine.Machines.VirtualMachine;

namespace Compiler.Tests;

public class CompilerTests
{
    [Fact]
    public void CompileProducesProgramThatVirtualMachineExecutes()
    {
        // Arrange
        const string source = """
                              {
                                  read(n);
                                  sum = 0;
                                  while (n > 0) {
                                      sum += n;
                                      n = n - 1;
                                  }
                                  write(sum);
                              }
                              """;

        // Act
        var output = CompileAndExecute(source, "4");

        // Assert
        AssertSingleLine("10", output);
    }

    [Fact]
    public void CompileSupportsIfElifElseAndFor()
    {
        // Arrange
        const string source = """
                              {
                                  read(x);
                                  if (x < 0) write(1);
                                  elif (x == 0) write(2);
                                  else {
                                      for (i = 0; i < x; i += 1) write(i);
                                  }
                              }
                              """;

        // Act
        var output = CompileAndExecute(source, "3");

        // Assert
        Assert.Equal(["0", "1", "2"], ReadLines(output));
    }

    [Fact]
    public void CompileSupportsDoWhileAndCompoundAssignments()
    {
        // Arrange
        const string source = """
                              {
                                  value = 20;
                                  value -= 4;
                                  value /= 2;
                                  value *= 3;
                                  value %= 7;
                                  do {
                                      value += 1;
                                  } while (value < 4);
                                  write(value);
                              }
                              """;

        // Act
        var output = CompileAndExecute(source);

        // Assert
        AssertSingleLine("4", output);
    }

    [Fact]
    public void CompileSupportsCommentsAndLogicalOperators()
    {
        // Arrange
        const string source = """
                              {
                                  read(value);
                                  if ((value >= 0) && (value <= 10)) {
                                      write(1);
                                  }
                                  else {
                                      write(0);
                                  }

                                  if ((value == 0) !! (value > 10)) {
                                      write(2);
                                  }
                                  else {
                                      write(3);
                                  }
                              }
                              """;

        // Act
        var output = CompileAndExecute(source, "0");

        // Assert
        Assert.Equal(["1", "2"], ReadLines(output));
    }

    [Fact]
    public void CompileKeepsNestedExpressionPrecedence()
    {
        // Arrange
        const string source = """
                              {
                                  result = 2 + 3 * (4 + 1);
                                  write(result);
                              }
                              """;

        // Act
        var output = CompileAndExecute(source);

        // Assert
        AssertSingleLine("17", output);
    }

    [Fact]
    public void CompileSupportsArraysAndStrings()
    {
        // Arrange
        const string source = """
                              {
                                  values = [10, 20];
                                  values[1] = 42;
                                  write(values[1]);
                                  write(values.length);
                                  write("hello");
                              }
                              """;

        // Act
        var output = CompileAndExecute(source);

        // Assert
        Assert.Equal(["42", "2", "hello"], ReadLines(output));
    }

    [Fact]
    public void CompileSupportsCompoundArrayAssignment()
    {
        // Arrange
        const string source = """
                              {
                                  values = [10, 20];
                                  values[1] += 22;
                                  write(values[1]);
                              }
                              """;

        // Act
        var output = CompileAndExecute(source);

        // Assert
        AssertSingleLine("42", output);
    }

    [Fact]
    public void CompileSupportsCharactersConstructorsAndCons()
    {
        // Arrange
        const string source = """
                              {
                                  values = 1 : [2, 3];
                                  write(values);
                                  write('x');
                                  write(Node(1, "value"));
                                  write(Nil);
                              }
                              """;

        // Act
        var output = CompileAndExecute(source);

        // Assert
        Assert.Equal(
            ["[1; 2; 3]", "x", "Node(1, value)", "Nil"],
            ReadLines(output)
        );
    }

    [Fact]
    public void CompileReturnsFailureForInvalidSource()
    {
        // Arrange
        const string source = "{ write(1); ";
        var compiler = CreateCompiler();

        // Act
        var result = compiler.Compile(source);

        // Assert
        Assert.IsType<CompilationResult.Failure>(result);
    }

    [Fact]
    public void CompileSupportsOperationsOnExtendedValues()
    {
        const string source = """
                              {
                                  text = "abc";
                                  text[1] = 'x';
                                  write(text + "d");
                                  write(text[1]);
                                  write(text.length);
                                  write("abc" < "abd");
                                  write([1, 2] + [3]);
                                  node = Node(1, 2);
                                  node[0] = 3;
                                  write(node[0]);
                                  write(node.length);
                                  write(node);
                              }
                              """;

        var output = CompileAndExecute(source);

        Assert.Equal(
            ["axcd", "x", "3", "1", "[1; 2; 3]", "3", "2", "Node(3, 2)"],
            ReadLines(output)
        );
    }

    [Fact]
    public void CompileSupportsReadingComplexValues()
    {
        const string source = """
                              {
                                  read(value);
                                  write(value[1][0]);
                                  write(value.length);
                              }
                              """;

        var output = CompileAndExecute(source, "Node(1, [2, 3])");

        Assert.Equal(["2", "2"], ReadLines(output));
    }

    [Fact]
    public void CompileMatchesNestedPatternsInOrder()
    {
        const string source = """
                              {
                                  x = 10;
                                  switch (Node([1, 2], "abc")) {
                                      case Other(x) -> write(0)
                                    | case Node([x], _) -> write(0)
                                    | case Node([x, 3], _) -> write(0)
                                    | case Node([x, y], "abc") -> write(x + y); x = 5; result = x
                                    | case _ -> write(0)
                                  }
                                  write(x);
                                  write(result);
                              }
                              """;

        Assert.Equal(["3", "10", "5"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileMatchesTypesLiteralsAndAliases()
    {
        const string source = """
                              {
                                  switch ("a") {
                                      case #int -> write(0)
                                    | case 'b' -> write(0)
                                    | case s@'a' -> write(s)
                                  }
                                  switch ([1, 2]) {
                                      case a@#array -> write(a.length)
                                  }
                                  switch (Nil) {
                                      case n@#sexp -> write(n)
                                  }
                                  switch (7) {
                                      case x@#int -> write(x)
                                  }
                                  switch ("text") {
                                      case s@#string -> write(s)
                                  }
                                  switch (8) {
                                      case 8 -> write(8)
                                  }
                              }
                              """;

        Assert.Equal(["a", "2", "Nil", "7", "text", "8"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileDoesNotLeakFailedBindingsOrNestedScopes()
    {
        const string source = """
                              {
                                  x = 10;
                                  switch ([2, 3]) {
                                      case [x, 4] -> write(0)
                                    | case _ -> write(x)
                                  }
                                  switch (1) {
                                      case x -> {
                                          switch (2) { case x -> write(x) }
                                          write(x)
                                      }
                                  }
                                  write(x);
                              }
                              """;

        Assert.Equal(["10", "2", "1", "10"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileMatchesListLiteralsAndRightAssociativeCons()
    {
        const string source = """
                              {
                                  list = 1 : 2 : {};
                                  switch (list) {
                                      case {x, y} -> write(x + y)
                                    | case _ -> write(0)
                                  }
                                  write(list);
                                  write(list == {1, 2});
                                  write(list != {1, 3});
                              }
                              """;

        Assert.Equal(["3", "{1, 2}", "1", "1"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileThrowsWhenNoPatternMatches()
    {
        const string source = "{ switch (1) { case #array -> skip } }";

        Assert.Throws<InvalidOperationException>(() => CompileAndExecute(source));
    }

    [Theory]
    [InlineData("{ switch (1) { case #unknown -> skip } }")]
    [InlineData("{ switch (1) { case _ skip } }")]
    [InlineData("{ switch (1) { case [x,] -> skip } }")]
    public void CompileRejectsInvalidPatterns(string source)
    {
        Assert.IsType<CompilationResult.Failure>(CreateCompiler().Compile(source));
    }

    [Fact]
    public void CompileComparesCyclicArraysWithoutRecursionOverflow()
    {
        const string source = """
                              {
                                  a = [0]; b = [0];
                                  a[0] = a; b[0] = b;
                                  write(a == b);
                                  b[0] = 1;
                                  write(a != b);
                              }
                              """;

        Assert.Equal(["1", "1"], ReadLines(CompileAndExecute(source)));
    }

    [Theory]
    [InlineData("{1, 2, 3}", "{3, 2, 1}")]
    [InlineData("{}", "{}")]
    public void CompileReversesList(string input, string expected)
    {
        const string source = """
                              {
                                read (list);

                                cont = 1;
                                rev = {};

                                while (list != {}) {
                                  switch (list) {
                                    case h : tl -> rev = h : rev; list = tl
                                  }
                                }

                                write (rev)
                              }
                              """;

        AssertSingleLine(expected, CompileAndExecute(source, input));
    }

    [Theory]
    [InlineData("Node(1, [\"x\", 2])", "[sexp [1, array [x, 2]]]")]
    [InlineData("42", "[42]")]
    public void CompileFormatsNestedValues(string input, string expected)
    {
        const string source = """
                              {
                                  read(smth);
                                  buf = "[";
                                  stack = {[[smth], 0]};

                                  while (stack != {}) {
                                      switch (stack) {
                                          case [vector, pos]:tl ->
                                              if (pos >= vector.length) {
                                                  buf += "]";
                                                  stack = tl
                                              }
                                              else {
                                                  if (pos < vector.length && pos > 0) {
                                                      buf += ", ";
                                                  }

                                                  current = vector[pos];
                                                  pos += 1;

                                                  switch (current) {
                                                      case x@#int -> buf += x; stack = [vector, pos]:tl
                                                    | case s@#string -> buf += s; stack = [vector, pos]:tl
                                                    | case a@#array ->
                                                          buf += "array [";
                                                          stack = [a, 0]:[vector, pos]:tl
                                                    | case s@#sexp ->
                                                          buf += "sexp [";
                                                          stack = [s, 0]:[vector, pos]:tl
                                                  }
                                              }
                                      }
                                  }

                                  write(buf)
                              }
                              """;

        AssertSingleLine(expected, CompileAndExecute(source, input));
    }

    [Fact]
    public void CompileSupportsRecursiveFunctions()
    {
        const string source = """
                              {
                                  fun factorial(n) {
                                      var next;
                                      if (n <= 1) return 1;
                                      next = n - 1;
                                      return n * factorial(next);
                                  }
                                  write(factorial(5));
                              }
                              """;

        AssertSingleLine("120", CompileAndExecute(source));
    }

    [Fact]
    public void CompileSupportsNestedFunctionsAndLocalScopes()
    {
        const string source = """
                              {
                                  var x = 10;
                                  fun outer(n) {
                                      var x = n;
                                      fun inner(a) { return a + 1; }
                                      {
                                          var x = 2;
                                          write(inner(x));
                                      }
                                      return x;
                                  }
                                  write(outer(7));
                                  write(x);
                              }
                              """;

        Assert.Equal(["3", "7", "10"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileEvaluatesArgumentsInOrder()
    {
        const string source = """
                              {
                                  var counter;
                                  fun next() { counter += 1; return counter; }
                                  fun difference(a, b) { return a - b; }
                                  next();
                                  write(difference(next(), next()));
                                  write(counter);
                              }
                              """;

        Assert.Equal(["-1", "3"], ReadLines(CompileAndExecute(source)));
    }

    [Fact]
    public void CompileReturnsFromSwitchInsideFunction()
    {
        const string source = """
                              {
                                  fun first(value) {
                                      switch (value) {
                                          case [x, _] -> return x
                                        | case _ -> return
                                      }
                                  }
                                  write(first([4, 5]));
                                  write(first(0));
                              }
                              """;

        Assert.Equal(["4", "0"], ReadLines(CompileAndExecute(source)));
    }

    [Theory]
    [InlineData("{ fun outer(n) { fun inner() { return n; } return inner(); } write(outer(1)); }")]
    [InlineData("{ fun f(x) { return x; } write(f()); }")]
    [InlineData("{ return 1; }")]
    public void CompileRejectsInvalidFunctionUsage(string source)
    {
        Assert.IsType<CompilationResult.Failure>(CreateCompiler().Compile(source));
    }

    [Fact]
    public void CompileRejectsMultipleCharactersInLiteral()
    {
        Assert.IsType<CompilationResult.Failure>(CreateCompiler().Compile("{ write('abc'); }"));
    }

    private static global::Compiler.SourceCompiler CreateCompiler()
    {
        return new global::Compiler.SourceCompiler(
            new Tokenizer(),
            new ParserFactory().Create(),
            new CodeGenerator());
    }

    private static string CompileAndExecute(string source, string input = "")
    {
        var compilation = CreateCompiler().Compile(source);
        var compiledProgram = Assert.IsType<CompilationResult.Success>(compilation).Program;
        var vmProgram = new ProgramParser(new CommandChainFactory()).Parse(new StringReader(compiledProgram.ToJson()));
        var commands = Assert.IsType<ProgramParsingResult.Success>(vmProgram).Commands;
        using var output = new StringWriter();

        new Machine().Execute(commands, new Context(new StringReader(input), output));

        return output.ToString();
    }

    private static void AssertSingleLine(string expected, string output)
    {
        var lines = ReadLines(output);
        Assert.Equal([expected], lines);
    }

    private static string[] ReadLines(string output)
    {
        return output.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
    }
}
