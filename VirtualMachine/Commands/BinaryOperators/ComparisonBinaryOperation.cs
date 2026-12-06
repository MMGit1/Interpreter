using VirtualMachine.Values;

namespace VirtualMachine.Commands.BinaryOperators;

public abstract class ComparisonBinaryOperation : IBinaryOperation
{
    public IValue Apply(IValue left, IValue right)
    {
        if (left is IntegerValue leftInteger && right is IntegerValue rightInteger)
        {
            return new IntegerValue(Apply(leftInteger.Value.CompareTo(rightInteger.Value)));
        }

        if (left is StringValue leftString && right is StringValue rightString)
        {
            return new IntegerValue(Apply(string.CompareOrdinal(leftString.Value, rightString.Value)));
        }

        throw new InvalidOperationException("Two integers or strings expected");
    }

    protected abstract int Apply(int comparison);
}
