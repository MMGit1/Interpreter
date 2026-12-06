namespace VirtualMachine.Commands.BinaryOperators;

using VirtualMachine.Values;

public class Equal : IBinaryOperation
{
    public IValue Apply(IValue left, IValue right)
    {
        return new IntegerValue(ValueEquality.AreEqual(left, right) ? 1 : 0);
    }
}
