namespace Compiler.CodeGeneration;

internal sealed record PendingFunction(FunctionBinding Function, IReadOnlyList<CompilationScope> Scopes);
