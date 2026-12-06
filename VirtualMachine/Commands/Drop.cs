using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class Drop : ICommand
{
    public void Execute(Context context)
    {
        context.Pop();
    }
}
