namespace AssemblyGenerator.CodeGeneration;

public abstract record AssemblyGenerationResult
{
    private AssemblyGenerationResult()
    {
    }

    public sealed record Success(string Assembly) : AssemblyGenerationResult;

    public sealed record Failure(string ErrorMessage) : AssemblyGenerationResult;
}
