using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public sealed class MatchFail : ICommand
{
    public void Execute(Context context)
    {
        throw new InvalidOperationException("No matching pattern");
    }
}
