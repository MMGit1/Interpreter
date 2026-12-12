using VirtualMachine.Commands.BinaryOperators;
using VirtualMachine.Contexts;

namespace VirtualMachine.Commands;

public class BinaryOperationCommand(IBinaryOperation operation) : ICommand
{
    public IBinaryOperation Operation { get; } = operation;

    public void Execute(Context context)
    {
        var right = context.Pop();
        var left = context.Pop();
        context.Push(Operation.Apply(left, right));
    }
}
