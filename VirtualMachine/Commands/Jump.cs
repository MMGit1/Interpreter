using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public class Jump(string label) : ICommand
{
    public string Label { get; } = label;

    public void Execute(Context context)
    {
        context.ProgramCounter = context.GetLabel(Label);
    }
}
