using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public class Load(VariableLocation location) : ICommand
{
    public VariableLocation Location { get; } = location;

    public Load(string name) : this(new VariableLocation.Legacy(name))
    {
    }

    public void Execute(Context context)
    {
        var variable = context.GetVariable(Location);

        context.Push(variable);
    }
}
