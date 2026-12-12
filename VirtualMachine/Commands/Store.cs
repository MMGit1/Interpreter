using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public class Store(VariableLocation location) : ICommand
{
    public VariableLocation Location { get; } = location;

    public Store(string name) : this(new VariableLocation.Legacy(name))
    {
    }

    public void Execute(Context context)
    {
        var variable = context.Pop();

        context.SetVariable(Location, variable);
    }
}
