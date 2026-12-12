using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Begin(int argumentCount, int localCount) : ICommand
{
    public int ArgumentCount { get; } = argumentCount;
    public int LocalCount { get; } = localCount;

    public void Execute(Context context)
    {
        context.Begin(ArgumentCount, LocalCount);
    }
}
