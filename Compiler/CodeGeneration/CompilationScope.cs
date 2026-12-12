namespace Compiler.CodeGeneration;

internal sealed class CompilationScope
{
    public Dictionary<string, VariableLocation> Variables { get; } = new();
    public Dictionary<string, FunctionBinding> Functions { get; } = new();

    public bool Contains(string name) => Variables.ContainsKey(name) || Functions.ContainsKey(name);

    public CompilationScope ForFunction()
    {
        var scope = new CompilationScope();

        foreach (var (name, location) in Variables)
        {
            if (location is VariableLocation.Glob)
            {
                scope.Variables.Add(name, location);
            }
        }

        foreach (var (name, function) in Functions)
        {
            scope.Functions.Add(name, function);
        }

        return scope;
    }
}
