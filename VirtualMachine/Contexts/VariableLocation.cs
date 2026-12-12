namespace VirtualMachine.Contexts;

public abstract record VariableLocation
{
    public sealed record Legacy(string Name) : VariableLocation;
    public sealed record Glob(string Name) : VariableLocation;
    public sealed record Loc(int Index) : VariableLocation;
    public sealed record Arg(int Index) : VariableLocation;
}
