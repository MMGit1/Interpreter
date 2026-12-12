using AssemblyGenerator.CodeGeneration;
using Compiler.CodeGeneration;
using Compiler.Composition;
using Compiler.Lexing;
using VirtualMachine.Parsers;
using VirtualMachine.Parsers.Results;

namespace AssemblyGenerator.Tests;

public class X86GeneratorTests
{
    [Fact]
    public void GenerateAssemblyFromCompiledProgram()
    {
        var compiler = new global::Compiler.SourceCompiler(
            new Tokenizer(), new ParserFactory().Create(), new CodeGenerator());
        var result = compiler.Compile("{ var x, y, z; x = 3; y = 4; z = (x + y) * 6; }");
        var program = Assert.IsType<CompilationResult.Success>(result).Program;
        var assembly = Assert.IsType<AssemblyGenerationResult.Success>(Generate(program.ToJson())).Assembly;

        Assert.Contains(".globl main", assembly);
        Assert.Contains("mov eax, 3", assembly);
        Assert.Contains("add eax, ecx", assembly);
        Assert.Contains("imul eax, ecx", assembly);
        Assert.Contains("mov DWORD PTR [rip + .Lglobal2], eax", assembly);
    }

    [Fact]
    public void GenerateLocalVariablesAndSignedArithmetic()
    {
        var result = Generate("""
                              [{"BEGIN":[0,1]}, {"CONST":-7}, {"CONST":2},
                               {"BINOP":"/"}, {"ST":["Loc",0]}, {"LD":["Loc",0]},
                               {"CONST":2}, {"BINOP":"%"}, {"CONST":1},
                               {"BINOP":"-"}, {"ST":"result"}, "END"]
                              """);
        var assembly = Assert.IsType<AssemblyGenerationResult.Success>(result).Assembly;

        Assert.Contains("sub rsp, 16", assembly);
        Assert.Contains("mov DWORD PTR [rbp - 8], eax", assembly);
        Assert.Contains("cdq", assembly);
        Assert.Contains("idiv ecx", assembly);
        Assert.Contains("mov eax, edx", assembly);
        Assert.Contains("sub eax, ecx", assembly);
    }

    [Fact]
    public void GenerateProgramWithEndWithoutFrame()
    {
        var result = Generate("""
                              [{"CONST":4}, {"ST":"x"}, "END"]
                              """);
        var assembly = Assert.IsType<AssemblyGenerationResult.Success>(result).Assembly;

        Assert.Contains("mov DWORD PTR [rip + .Lglobal0], eax", assembly);
    }

    [Theory]
    [InlineData("[\"READ\"]")]
    [InlineData("[{\"BINOP\":\"+\"}]")]
    [InlineData("[{\"CONST\":1}]")]
    public void RejectUnsupportedOrInvalidPrograms(string source)
    {
        Assert.IsType<AssemblyGenerationResult.Failure>(Generate(source));
    }

    private static AssemblyGenerationResult Generate(string source)
    {
        var result = new ProgramParser(new CommandChainFactory()).Parse(new StringReader(source));
        var commands = Assert.IsType<ProgramParsingResult.Success>(result).Commands;
        return new X86Generator().Generate(commands);
    }
}
