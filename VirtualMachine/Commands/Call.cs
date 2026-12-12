using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Call(string name) : ICommand
{
    public string Name { get; } = name;

    public void Execute(Context context)
    {
        context.Call(Name);
    }
}
