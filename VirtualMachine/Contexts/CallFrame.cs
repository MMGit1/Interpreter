using VirtualMachine.Values;

namespace VirtualMachine.Contexts;

internal sealed class CallFrame(
    IValue[] arguments,
    int localCount,
    int? returnAddress,
    Stack<IValue> callerStack)
{
    public IValue[] Arguments { get; } = arguments;
    public IValue[] Locals { get; } = Enumerable.Repeat<IValue>(new IntegerValue(0), localCount).ToArray();
    public int? ReturnAddress { get; } = returnAddress;
    public Stack<IValue> CallerStack { get; } = callerStack;
}
